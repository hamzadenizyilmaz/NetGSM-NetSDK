using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using NetGSM.Panel.Data;

namespace NetGSM.Panel.Security;

public sealed class JwtTokenService
{
    private readonly PanelSecurityOptions _options;
    private readonly byte[] _signingKeyBytes;

    public JwtTokenService(IOptions<PanelSecurityOptions> options)
    {
        _options = options.Value;
        if (!string.IsNullOrWhiteSpace(_options.JwtSigningKey) && Encoding.UTF8.GetByteCount(_options.JwtSigningKey) >= 32)
        {
            _signingKeyBytes = Encoding.UTF8.GetBytes(_options.JwtSigningKey);
        }
        else
        {
            _signingKeyBytes = RandomNumberGenerator.GetBytes(32);
        }
    }

    public SymmetricSecurityKey SigningKey => new(_signingKeyBytes);

    public (string Token, DateTimeOffset ExpiresAtUtc) IssueToken(PanelUser user)
    {
        var now = DateTimeOffset.UtcNow;
        var expires = now.AddMinutes(Math.Clamp(_options.TokenExpirationMinutes, 5, 480));

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString("D")),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
            new("tv", user.TokenVersion.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        var creds = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256);
        var jwt = new JwtSecurityToken(
            issuer: _options.JwtIssuer,
            audience: _options.JwtAudience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(jwt), expires);
    }
}

public sealed class SecretProtector
{
    private readonly IDataProtector _protector;

    public SecretProtector(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("NetGSM.Panel.AccountSecrets.v1");
    }

    public string? Protect(string? plaintext)
        => string.IsNullOrWhiteSpace(plaintext) ? null : _protector.Protect(plaintext.Trim());

    public string? Unprotect(string? protectedText)
        => string.IsNullOrWhiteSpace(protectedText) ? null : _protector.Unprotect(protectedText);
}
