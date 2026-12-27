using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Http;

namespace NetGSM.Sdk.Auth;

public sealed class AuthenticationClient : IAuthenticationClient, IDisposable
{
    private readonly NetGsmHttpExecutor _http;
    private readonly NetGsmOptions _options;
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<AuthenticationClient> _logger;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private long _versionCounter;

    public AuthenticationClient(
        NetGsmHttpExecutor http,
        IOptions<NetGsmOptions> options,
        ITokenStore tokenStore,
        ILogger<AuthenticationClient> logger)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _options = (options ?? throw new ArgumentNullException(nameof(options))).Value;
        _tokenStore = tokenStore ?? throw new ArgumentNullException(nameof(tokenStore));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    private string CacheKey => $"{_options.Environment}:{_options.Scope}:{MaskingHelper.MaskAccountId(_options.Username ?? _options.ApiKey)}";

    public async Task<NetGsmTokenResponse> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new NetGsmException(NetGsmErrorCodes.AuthInvalidApiKey, "API key (refresh_token) cannot be empty.");
        }

        var endpointUri = new Uri(_options.ResolveAuthBaseUri(), "token/refresh");
        var payload = new TokenRefreshRequest { RefreshToken = refreshToken.Trim() };

        var raw = await _http.ExecuteAsync(
            _ =>
            {
                var req = new HttpRequestMessage(HttpMethod.Post, endpointUri)
                {
                    Content = _http.CreateJsonContent(payload)
                };
                return Task.FromResult(req);
            },
            service: "AUTH",
            apiVersion: "V3",
            endpointName: "token/refresh",
            safetyClass: EndpointSafetyClass.IdempotentWrite,
            cancellationToken: cancellationToken);

        var tokenResponse = _http.DeserializeJson<NetGsmTokenResponse>(raw);
        if (string.IsNullOrWhiteSpace(tokenResponse.AccessToken))
        {
            throw new NetGsmException(NetGsmErrorCodes.AuthTokenRefreshFailed, "Authorization API returned empty access_token.");
        }

        NetGsmTelemetry.TokenRefreshCounter.Add(1, new KeyValuePair<string, object?>("mode", "refresh_token"));
        return tokenResponse;
    }

    public async Task<NetGsmTokenResponse> IssueSandboxTokenAsync(
        string username,
        string password,
        string scope = "sms",
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "Sandbox username and password are required.");
        }

        if (_options.Environment != NetGsmEnvironment.Sandbox && string.IsNullOrWhiteSpace(_options.AuthBaseUrl))
        {
            throw new NetGsmException(
                NetGsmErrorCodes.CfgInvalidEnvironment,
                "/auth/v3/token with username/password is only supported in the NetGSM Sandbox environment. Use RefreshTokenAsync with your portal API key in Production.");
        }

        var endpointUri = new Uri(_options.ResolveAuthBaseUri(), "token");
        var payload = new SandboxTokenRequest
        {
            Username = username.Trim(),
            Password = password,
            Scope = string.IsNullOrWhiteSpace(scope) ? "sms" : scope.Trim()
        };

        var raw = await _http.ExecuteAsync(
            _ =>
            {
                var req = new HttpRequestMessage(HttpMethod.Post, endpointUri)
                {
                    Content = _http.CreateJsonContent(payload)
                };
                return Task.FromResult(req);
            },
            service: "AUTH",
            apiVersion: "V3",
            endpointName: "token",
            safetyClass: EndpointSafetyClass.IdempotentWrite,
            cancellationToken: cancellationToken);

        var tokenResponse = _http.DeserializeJson<NetGsmTokenResponse>(raw);
        if (string.IsNullOrWhiteSpace(tokenResponse.AccessToken))
        {
            throw new NetGsmException(NetGsmErrorCodes.AuthTokenRefreshFailed, "Sandbox auth endpoint returned empty access_token.");
        }

        NetGsmTelemetry.TokenRefreshCounter.Add(1, new KeyValuePair<string, object?>("mode", "sandbox_token"));
        return tokenResponse;
    }

    public async Task<string> GetValidAccessTokenAsync(
        bool forceRefresh = false,
        string? failedToken = null,
        CancellationToken cancellationToken = default)
    {
        var existing = await _tokenStore.GetAsync(CacheKey, cancellationToken);
        if (!forceRefresh && existing is not null && !existing.NeedsRefresh(_options.TokenRefreshSkew))
        {
            return existing.AccessToken;
        }

        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            var current = await _tokenStore.GetAsync(CacheKey, cancellationToken);
            if (current is not null && !current.NeedsRefresh(_options.TokenRefreshSkew))
            {
                if (!forceRefresh || (failedToken is not null && !string.Equals(current.AccessToken, failedToken, StringComparison.Ordinal)))
                {
                    return current.AccessToken;
                }
            }

            var refreshKey = current?.RefreshToken ?? _options.ApiKey;
            NetGsmTokenResponse issued;

            if (!string.IsNullOrWhiteSpace(refreshKey))
            {
                issued = await RefreshTokenAsync(refreshKey, cancellationToken);
            }
            else if (_options.Environment == NetGsmEnvironment.Sandbox &&
                     !string.IsNullOrWhiteSpace(_options.Username) &&
                     !string.IsNullOrWhiteSpace(_options.Password))
            {
                issued = await IssueSandboxTokenAsync(_options.Username, _options.Password, _options.Scope, cancellationToken);
            }
            else
            {
                throw new NetGsmException(
                    NetGsmErrorCodes.CfgMissing,
                    "Missing NetGSM credentials. Configure ApiKey (Production/Sandbox) or Sandbox Username+Password.");
            }

            var now = DateTimeOffset.UtcNow;
            var lifetimeSeconds = issued.ExpiresIn > 0 ? issued.ExpiresIn : 3600;
            var newState = new NetGsmTokenState(
                AccessToken: issued.AccessToken,
                RefreshToken: string.IsNullOrWhiteSpace(issued.RefreshToken) ? refreshKey : issued.RefreshToken,
                Scope: issued.Scope ?? _options.Scope,
                IssuedAtUtc: now,
                ExpiresAtUtc: now.AddSeconds(lifetimeSeconds),
                Version: Interlocked.Increment(ref _versionCounter));

            await _tokenStore.SetAsync(CacheKey, newState, cancellationToken);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Coordinated NetGSM access token updated (env={Environment}, version={Version}, expiresIn={ExpiresIn}s).",
                    _options.Environment, newState.Version, lifetimeSeconds);
            }

            return newState.AccessToken;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public Task InvalidateCachedTokenAsync(CancellationToken cancellationToken = default)
        => _tokenStore.ClearAsync(CacheKey, cancellationToken).AsTask();

    public void Dispose() => _refreshLock.Dispose();
}
