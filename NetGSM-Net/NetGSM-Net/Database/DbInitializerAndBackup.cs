using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using NetGSM.Panel.Security;
using NetGSM.Sdk.Errors;

namespace NetGSM.Panel.Data;

public sealed class DbInitializer(
    PanelDatabase db,
    IOptions<PanelSecurityOptions> securityOptions,
    ILogger<DbInitializer> logger)
{
    private const int DatabaseNotFound = 4060;
    private const int PrepareAttempts = 4;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await PrepareDatabaseAsync(cancellationToken);

            await EnsureSettingAsync("EmergencySendingStop", "false", cancellationToken);
            await EnsureSettingAsync("DataRetentionDays", "180", cancellationToken);
            await EnsureSettingAsync("RequireBulkConfirmationAbove", "50", cancellationToken);

            if (await db.Users.CountAsync(ct: cancellationToken) == 0)
            {
                await CreateFirstAdminAsync(cancellationToken);
            }
        }
        catch (Exception ex) when (ex is not NetGsmException)
        {
            throw new NetGsmException(NetGsmErrorCodes.DbSchemaFailed, "Failed to initialize panel database.", innerException: ex);
        }
    }

    private async Task PrepareDatabaseAsync(CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await EnsureDatabaseAsync(ct);
                await CreateSchemaAsync(ct);
                return;
            }
            catch (Exception ex) when (attempt < PrepareAttempts && ex is (SqlException or NetGsmException { InnerException: SqlException }))
            {
                logger.LogInformation("Veritabanı hazırlanamadı, yeniden denenecek.");
                await Task.Delay(TimeSpan.FromSeconds(attempt), ct);
            }
        }
    }

    private async Task EnsureDatabaseAsync(CancellationToken ct)
    {
        var target = new SqlConnectionStringBuilder(db.ConnectionString) { Pooling = false };
        try
        {
            await using var connection = new SqlConnection(target.ConnectionString);
            await connection.OpenAsync(ct);
            return;
        }
        catch (SqlException ex) when (ex.Number == DatabaseNotFound && !string.IsNullOrWhiteSpace(target.InitialCatalog))
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("{Database} veritabanı bulunamadı, oluşturuluyor.", target.InitialCatalog);
            }
        }
        catch (SqlException ex)
        {
            throw new NetGsmException(NetGsmErrorCodes.DbConnectionError, "Could not connect to SQL Server. Check ConnectionStrings:PanelDb.", innerException: ex);
        }

        var name = target.InitialCatalog;
        target.InitialCatalog = "master";
        try
        {
            await using var master = new SqlConnection(target.ConnectionString);
            await master.OpenAsync(ct);
            await using var command = master.CreateCommand();
            command.CommandText = """
                EXEC sp_getapplock @Resource = N'NetGsmPanelCreate', @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 60000;
                DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@name) + N';';
                IF DB_ID(@name) IS NULL
                BEGIN
                    EXEC(@sql);
                    SET @sql = N'ALTER DATABASE ' + QUOTENAME(@name) + N' SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE;';
                    EXEC(@sql);
                END;
                """;
            command.CommandTimeout = 120;
            command.Parameters.AddWithValue("@name", name);
            await command.ExecuteNonQueryAsync(ct);
        }
        catch (SqlException ex)
        {
            throw new NetGsmException(NetGsmErrorCodes.DbConnectionError, $"Database '{name}' is not accessible and could not be created. Create it first or check the login permissions.", innerException: ex);
        }
    }

    private async Task CreateSchemaAsync(CancellationToken ct)
    {
        await using var connection = await db.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = PanelSchema.Sql;
        command.CommandTimeout = 120;
        await command.ExecuteNonQueryAsync(ct);
    }

    private async Task CreateFirstAdminAsync(CancellationToken ct)
    {
        var opts = securityOptions.Value;
        if (string.IsNullOrWhiteSpace(opts.BootstrapAdminPassword))
        {
            logger.LogWarning("İlk yönetici oluşturulmadı. PanelSecurity__BootstrapAdminPassword değerini tanımlayıp paneli yeniden başlatın.");
            return;
        }

        await InsertOnceAsync(db.Users, new PanelUser
        {
            Username = opts.BootstrapAdminUsername.Trim(),
            Email = opts.BootstrapAdminEmail.Trim(),
            PasswordHash = PasswordHasher.Hash(opts.BootstrapAdminPassword),
            Role = PanelRoles.SuperAdmin,
            IsActive = true
        }, ct);
    }

    private async Task EnsureSettingAsync(string key, string defaultValue, CancellationToken ct)
    {
        if (await db.SystemSettings.FindAsync(key, ct) is null)
        {
            await InsertOnceAsync(db.SystemSettings, new SystemSetting { Key = key, Value = defaultValue, UpdatedBy = "system" }, ct);
        }
    }

    private async Task InsertOnceAsync<T>(PanelTable<T> table, T row, CancellationToken ct) where T : class, new()
    {
        try
        {
            await table.InsertAsync(row, ct);
        }
        catch (DataWriteException ex) when (ex.IsDuplicate)
        {
            logger.LogInformation("Kayıt aynı anda açılan başka bir panel tarafından eklenmiş.");
        }
    }
}

public sealed record BackupResult(string FileName, long? SizeBytes, bool Verified);

public sealed class BackupService(PanelDatabase db, ILogger<BackupService> logger)
{
    private const int CommandTimeoutSeconds = 1800;

    public async Task<BackupResult> CreateBackupAsync(string fileName, CancellationToken cancellationToken = default)
    {
        await using var connection = await db.OpenAsync(cancellationToken);
        await using (var backup = connection.CreateCommand())
        {
            backup.CommandText = "DECLARE @name sysname = DB_NAME(); BACKUP DATABASE @name TO DISK = @file WITH COPY_ONLY, CHECKSUM, INIT;";
            backup.CommandTimeout = CommandTimeoutSeconds;
            backup.Parameters.AddWithValue("@file", fileName);
            try
            {
                await backup.ExecuteNonQueryAsync(cancellationToken);
            }
            catch (SqlException ex)
            {
                throw new NetGsmException(NetGsmErrorCodes.DbBackupFailed, "SQL Server could not write the backup.", innerException: ex);
            }
        }

        try
        {
            await using var verify = connection.CreateCommand();
            verify.CommandText = "RESTORE VERIFYONLY FROM DISK = @file WITH CHECKSUM;";
            verify.CommandTimeout = CommandTimeoutSeconds;
            verify.Parameters.AddWithValue("@file", fileName);
            await verify.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (SqlException ex)
        {
            logger.LogWarning(ex, "Yedek alındı ama doğrulanamadı.");
            return new BackupResult(fileName, await ReadSizeAsync(connection, cancellationToken), Verified: false);
        }

        return new BackupResult(fileName, await ReadSizeAsync(connection, cancellationToken), Verified: true);
    }

    private async Task<long?> ReadSizeAsync(SqlConnection connection, CancellationToken ct)
    {
        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT TOP (1) CAST(backup_size AS bigint) FROM msdb.dbo.backupset WHERE database_name = DB_NAME() ORDER BY backup_set_id DESC;";
            return await command.ExecuteScalarAsync(ct) as long?;
        }
        catch (SqlException ex)
        {
            logger.LogInformation(ex, "Yedek boyutu okunamadı.");
            return null;
        }
    }
}
