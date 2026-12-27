namespace NetGSM.Sdk.Auth;

public interface ITokenStore
{
    ValueTask<NetGsmTokenState?> GetAsync(string cacheKey, CancellationToken cancellationToken = default);

    ValueTask SetAsync(string cacheKey, NetGsmTokenState state, CancellationToken cancellationToken = default);

    ValueTask ClearAsync(string cacheKey, CancellationToken cancellationToken = default);
}

public sealed class InMemoryTokenStore : ITokenStore
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, NetGsmTokenState> _tokens = new(StringComparer.Ordinal);

    public ValueTask<NetGsmTokenState?> GetAsync(string cacheKey, CancellationToken cancellationToken = default)
    {
        _tokens.TryGetValue(cacheKey, out var state);
        return ValueTask.FromResult(state);
    }

    public ValueTask SetAsync(string cacheKey, NetGsmTokenState state, CancellationToken cancellationToken = default)
    {
        _tokens[cacheKey] = state;
        return ValueTask.CompletedTask;
    }

    public ValueTask ClearAsync(string cacheKey, CancellationToken cancellationToken = default)
    {
        _tokens.TryRemove(cacheKey, out _);
        return ValueTask.CompletedTask;
    }
}

public interface IAuthenticationClient
{
    Task<NetGsmTokenResponse> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default);

    Task<NetGsmTokenResponse> IssueSandboxTokenAsync(string username, string password, string scope = "sms", CancellationToken cancellationToken = default);

    Task<string> GetValidAccessTokenAsync(bool forceRefresh = false, string? failedToken = null, CancellationToken cancellationToken = default);

    Task InvalidateCachedTokenAsync(CancellationToken cancellationToken = default);
}
