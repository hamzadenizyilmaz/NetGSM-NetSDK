using System.Security.Cryptography;

namespace NetGSM.Panel.Security;

public sealed class PanelSecurityOptions
{
    public const string SectionName = "PanelSecurity";

    public string JwtIssuer { get; set; } = "NetGSM-NetSDK-Panel";
    public string JwtAudience { get; set; } = "NetGSM-NetSDK-Users";
    public string JwtSigningKey { get; set; } = string.Empty;
    public int TokenExpirationMinutes { get; set; } = 60;
    public int MaxFailedLoginAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;
    public string WebhookSharedSecretHeaderName { get; set; } = "X-NetGSM-Webhook-Secret";
    public string WebhookSharedSecretValue { get; set; } = string.Empty;
    public int WebhookReplayToleranceSeconds { get; set; } = 300;
    public string[] AllowedCorsOrigins { get; set; } = [];
    public string BootstrapAdminUsername { get; set; } = "admin";
    public string BootstrapAdminEmail { get; set; } = "admin@netgsm-panel.local";
    public string BootstrapAdminPassword { get; set; } = string.Empty;
}

public static class PasswordHasher
{
    private const int Iterations = 210_000;
    private const int SaltSize = 16;
    private const int KeySize = 32;

    public static string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA512, KeySize);
        return $"PBKDF2-SHA512${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string encodedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(encodedHash))
        {
            return false;
        }

        var parts = encodedHash.Split('$');
        if (parts.Length != 4 || parts[0] != "PBKDF2-SHA512" || !int.TryParse(parts[1], out var iterations))
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA512, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
