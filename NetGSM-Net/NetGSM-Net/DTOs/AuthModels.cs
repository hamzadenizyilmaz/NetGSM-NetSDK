using System.Text.Json.Serialization;

namespace NetGSM.Sdk.Auth;

public sealed class TokenRefreshRequest
{
    [JsonPropertyName("refresh_token")]
    public string RefreshToken { get; init; } = string.Empty;
}

public sealed class SandboxTokenRequest
{
    [JsonPropertyName("username")]
    public string Username { get; init; } = string.Empty;

    [JsonPropertyName("password")]
    public string Password { get; init; } = string.Empty;

    [JsonPropertyName("scope")]
    public string Scope { get; init; } = "sms";
}

public sealed class NetGsmTokenResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; init; } = string.Empty;

    [JsonPropertyName("token_type")]
    public string TokenType { get; init; } = "Bearer";

    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; init; }

    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; init; }

    [JsonPropertyName("scope")]
    public string? Scope { get; init; }

    [JsonPropertyName("user_id")]
    public long? UserId { get; init; }

    [JsonPropertyName("sub_user_id")]
    public long? SubUserId { get; init; }
}

public sealed record NetGsmTokenState(
    string AccessToken,
    string? RefreshToken,
    string Scope,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    long Version)
{
    public bool NeedsRefresh(TimeSpan skew, DateTimeOffset? nowUtc = null)
    {
        var now = nowUtc ?? DateTimeOffset.UtcNow;
        return now.Add(skew) >= ExpiresAtUtc;
    }
}
