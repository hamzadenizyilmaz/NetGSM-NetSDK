using Microsoft.Data.SqlClient;

namespace NetGSM.Panel.Data;

public sealed record PanelColumn<T>(string Name, Func<T, object?> Get, Action<T, SqlDataReader, int> Set, bool Generated = false);

public sealed record PanelRowStamp<T>(Func<T, Guid> Get, Action<T, Guid> Set);

public sealed class DataConflictException() : Exception("The row was changed or removed by another request.");

public sealed class DataWriteException(SqlException inner) : Exception("The database rejected the write.", inner)
{
    private const int UniqueConstraintViolation = 2627;
    private const int UniqueIndexViolation = 2601;
    private const int TextTooLong = 2628;
    private const int TextTooLongLegacy = 8152;

    public bool IsDuplicate { get; } = inner.Number is UniqueConstraintViolation or UniqueIndexViolation;

    public bool IsTooLong { get; } = inner.Number is TextTooLong or TextTooLongLegacy;
}

public sealed class SqlFilter
{
    private readonly List<string> _conditions = [];
    private readonly List<(string Name, object? Value)> _parameters = [];

    public static SqlFilter Where(string condition, params (string Name, object? Value)[] parameters)
        => new SqlFilter().And(condition, parameters);

    public SqlFilter And(string condition, params (string Name, object? Value)[] parameters)
    {
        _conditions.Add($"({condition})");
        _parameters.AddRange(parameters);
        return this;
    }

    internal string Apply(SqlCommand command)
    {
        foreach (var (name, value) in _parameters)
        {
            command.Parameters.AddWithValue(name, SqlValue.ToParameter(value));
        }

        return _conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", _conditions);
    }
}

public sealed class PanelTable<T> where T : class, new()
{
    private readonly PanelDatabase _database;
    private readonly PanelColumn<T>[] _columns;
    private readonly PanelRowStamp<T>? _stamp;
    private readonly string _name;
    private readonly string _keyName;
    private readonly string _selectSql;
    private readonly string _insertSql;
    private readonly string _updateSql;

    internal PanelTable(PanelDatabase database, string name, PanelColumn<T>[] columns, PanelRowStamp<T>? stamp = null)
    {
        _database = database;
        _columns = columns;
        _stamp = stamp;
        _name = $"{PanelSchema.Name}.[{name}]";
        _keyName = columns[0].Name;

        var written = columns.Where(c => !c.Generated).ToArray();
        _selectSql = $"SELECT {string.Join(", ", columns.Select(c => $"[{c.Name}]"))} FROM {_name}";
        _insertSql = $"INSERT INTO {_name} ({string.Join(", ", written.Select(c => $"[{c.Name}]"))}) VALUES ({string.Join(", ", written.Select(c => "@" + c.Name))})";
        _updateSql = $"UPDATE {_name} SET {string.Join(", ", columns.Skip(1).Select(c => $"[{c.Name}] = @{c.Name}"))} WHERE [{_keyName}] = @{_keyName}"
            + (stamp is null ? string.Empty : " AND [ConcurrencyStamp] = @previousStamp");
    }

    public Task<T?> FindAsync(object key, CancellationToken ct = default)
        => FirstAsync(SqlFilter.Where($"[{_keyName}] = @key", ("@key", key)), null, ct);

    public async Task<T?> FirstAsync(SqlFilter filter, string? orderBy = null, CancellationToken ct = default)
        => (await ListAsync(filter, orderBy, 1, 0, ct)).FirstOrDefault();

    public async Task<List<T>> ListAsync(SqlFilter? filter = null, string? orderBy = null, int? limit = null, int offset = 0, CancellationToken ct = default)
    {
        await using var connection = await _database.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        var sql = _selectSql + (filter?.Apply(command) ?? string.Empty);
        if (orderBy is not null || limit is not null)
        {
            sql += " ORDER BY " + (orderBy ?? "(SELECT NULL)");
        }

        if (limit is not null)
        {
            sql += " OFFSET @offset ROWS FETCH NEXT @limit ROWS ONLY";
            command.Parameters.AddWithValue("@limit", limit.Value);
            command.Parameters.AddWithValue("@offset", offset);
        }

        command.CommandText = sql;
        var rows = new List<T>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var row = new T();
            for (var i = 0; i < _columns.Length; i++)
            {
                if (!reader.IsDBNull(i))
                {
                    _columns[i].Set(row, reader, i);
                }
            }

            rows.Add(row);
        }

        return rows;
    }

    public async Task<int> CountAsync(SqlFilter? filter = null, CancellationToken ct = default)
    {
        await using var connection = await _database.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT_BIG(*) FROM {_name}" + (filter?.Apply(command) ?? string.Empty);
        return checked((int)(long)(await command.ExecuteScalarAsync(ct) ?? 0L));
    }

    public async Task InsertAsync(T row, CancellationToken ct = default)
    {
        await using var connection = await _database.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = _insertSql;
        BindColumns(command, row);
        await WriteAsync(command, ct);
    }

    public async Task UpdateAsync(T row, CancellationToken ct = default)
    {
        await using var connection = await _database.OpenAsync(ct);
        await UpdateAsync(row, connection, null, ct);
    }

    public Task UpdateAsync(T row, SqlTransaction transaction, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        return UpdateAsync(row, transaction.Connection ?? throw new InvalidOperationException("The transaction is already closed."), transaction, ct);
    }

    public async Task<int> DeleteAsync(SqlFilter filter, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        await using var connection = await _database.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = $"DELETE FROM {_name}" + filter.Apply(command);
        return await WriteAsync(command, ct);
    }

    private async Task UpdateAsync(T row, SqlConnection connection, SqlTransaction? transaction, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = _updateSql;

        var previousStamp = _stamp?.Get(row);
        _stamp?.Set(row, Guid.NewGuid());
        var saved = false;
        try
        {
            BindColumns(command, row);
            if (previousStamp is not null)
            {
                command.Parameters.AddWithValue("@previousStamp", previousStamp.Value);
            }

            if (await WriteAsync(command, ct) == 0)
            {
                throw new DataConflictException();
            }

            saved = true;
        }
        finally
        {
            if (!saved && previousStamp is not null)
            {
                _stamp?.Set(row, previousStamp.Value);
            }
        }
    }

    private void BindColumns(SqlCommand command, T row)
    {
        foreach (var column in _columns)
        {
            command.Parameters.AddWithValue("@" + column.Name, SqlValue.ToParameter(column.Get(row)));
        }
    }

    private static async Task<int> WriteAsync(SqlCommand command, CancellationToken ct)
    {
        try
        {
            return await command.ExecuteNonQueryAsync(ct);
        }
        catch (SqlException ex)
        {
            throw new DataWriteException(ex);
        }
    }
}
