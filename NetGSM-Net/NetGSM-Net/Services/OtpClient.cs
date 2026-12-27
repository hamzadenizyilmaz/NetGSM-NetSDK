using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using NetGSM.Sdk.Auth;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Http;

namespace NetGSM.Sdk.Otp;

public sealed class OtpSendRequest
{
    [JsonPropertyName("sender")]
    public string? Sender { get; set; }

    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;

    [JsonPropertyName("recipient")]
    public string Recipient { get; init; } = string.Empty;

    [JsonPropertyName("appName")]
    public string? AppName { get; set; }
}

public sealed class OtpSendResponse
{
    [JsonPropertyName("jobId")]
    public string JobId { get; init; } = string.Empty;
}

public sealed record OtpChallengeIssued(
    string ChallengeId,
    string MaskedRecipient,
    string Purpose,
    string JobId,
    DateTimeOffset ExpiresAtUtc,
    int MaxAttempts);

public interface IOtpClient
{
    Task<OtpSendResponse> SendOtpAsync(OtpSendRequest request, bool? enterpriseClient = null, CancellationToken cancellationToken = default);

    Task<OtpChallengeIssued> CreateAndSendChallengeAsync(
        string recipient,
        string purpose,
        Func<string, string> messageFormatter,
        string? sender = null,
        int codeLength = 6,
        TimeSpan? ttl = null,
        int maxAttempts = 5,
        TimeSpan? resendCooldown = null,
        CancellationToken cancellationToken = default);

    bool VerifyChallenge(string challengeId, string recipient, string purpose, string submittedCode);
}

public sealed class OtpClient : IOtpClient
{
    private sealed class StoredChallenge
    {
        public required string ChallengeId { get; init; }
        public required string RecipientNormalized { get; init; }
        public required string Purpose { get; init; }
        public required byte[] Salt { get; init; }
        public required byte[] Hash { get; init; }
        public required DateTimeOffset ExpiresAtUtc { get; init; }
        public required int MaxAttempts { get; init; }
        public int Attempts;
        public bool Consumed;
        public readonly object Sync = new();
    }

    private readonly NetGsmHttpExecutor _http;
    private readonly IAuthenticationClient _auth;
    private readonly NetGsmOptions _options;
    private readonly ConcurrentDictionary<string, StoredChallenge> _challenges = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, DateTimeOffset> _cooldowns = new(StringComparer.Ordinal);

    public OtpClient(NetGsmHttpExecutor http, IAuthenticationClient auth, IOptions<NetGsmOptions> options)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        _options = (options ?? throw new ArgumentNullException(nameof(options))).Value;
    }

    public static string GenerateSecureNumericCode(int digits = 6)
    {
        if (digits is < 4 or > 10)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, "OTP code length must be between 4 and 10 digits.");
        }

        var chars = new char[digits];
        for (var i = 0; i < digits; i++)
        {
            chars[i] = (char)('0' + RandomNumberGenerator.GetInt32(0, 10));
        }

        return new string(chars);
    }

    public async Task<OtpSendResponse> SendOtpAsync(OtpSendRequest request, bool? enterpriseClient = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var sender = string.IsNullOrWhiteSpace(request.Sender) ? _options.DefaultSender : request.Sender.Trim();
        if (string.IsNullOrWhiteSpace(sender))
        {
            throw new NetGsmException(NetGsmErrorCodes.SmsInvalidSenderHeader, "Sender header is required for OTP SMS.");
        }

        if (string.IsNullOrWhiteSpace(request.Text))
        {
            throw new NetGsmException(NetGsmErrorCodes.SmsInvalidMessage, "OTP text cannot be empty.");
        }

        var normalizedRecipient = PhoneNumberNormalizer.Normalize(request.Recipient, PhoneNumberFormatMode.TurkeyGsmE164Only);

        var payload = new OtpSendRequest
        {
            Sender = sender,
            Text = request.Text.Trim(),
            Recipient = normalizedRecipient,
            AppName = request.AppName
        };

        var useEnterprise = enterpriseClient ?? _options.UseEnterpriseOtpClient;
        var uri = new Uri(_options.ResolveSmsV3BaseUri(), "send/otp");

        var raw = await _http.ExecuteAsync(
            _ =>
            {
                var req = new HttpRequestMessage(HttpMethod.Post, uri)
                {
                    Content = _http.CreateJsonContent(payload)
                };
                if (useEnterprise)
                {
                    req.Headers.TryAddWithoutValidation("x-client", "enterprise");
                }

                return Task.FromResult(req);
            },
            service: "SMS",
            apiVersion: "V3",
            endpointName: "send/otp",
            safetyClass: EndpointSafetyClass.NonIdempotentPaid,
            bearerTokenProvider: ct => _auth.GetValidAccessTokenAsync(false, null, ct),
            refreshBearerTokenOnUnauthorized: (failed, ct) => _auth.GetValidAccessTokenAsync(true, failed, ct),
            cancellationToken: cancellationToken);

        return _http.DeserializeJson<OtpSendResponse>(raw);
    }

    public async Task<OtpChallengeIssued> CreateAndSendChallengeAsync(
        string recipient,
        string purpose,
        Func<string, string> messageFormatter,
        string? sender = null,
        int codeLength = 6,
        TimeSpan? ttl = null,
        int maxAttempts = 5,
        TimeSpan? resendCooldown = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(messageFormatter);
        if (string.IsNullOrWhiteSpace(purpose))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "OTP purpose/context binding is required.");
        }

        if (maxAttempts is < 1 or > 10)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, "MaxAttempts must be between 1 and 10.");
        }

        var normalizedRecipient = PhoneNumberNormalizer.Normalize(recipient, PhoneNumberFormatMode.TurkeyGsmE164Only);
        var effectiveTtl = ttl ?? TimeSpan.FromMinutes(3);
        var effectiveCooldown = resendCooldown ?? TimeSpan.FromSeconds(60);
        var now = DateTimeOffset.UtcNow;

        var cooldownKey = $"{normalizedRecipient}:{purpose.Trim().ToUpperInvariant()}";
        if (_cooldowns.TryGetValue(cooldownKey, out var blockedUntil) && now < blockedUntil)
        {
            throw new NetGsmException(NetGsmErrorCodes.OtpResendCooldown, "OTP resend cooldown is still active for this recipient.");
        }

        var plaintextCode = GenerateSecureNumericCode(codeLength);
        var formattedText = messageFormatter(plaintextCode);
        var sendResp = await SendOtpAsync(new OtpSendRequest
        {
            Sender = sender,
            Recipient = normalizedRecipient,
            Text = formattedText
        }, cancellationToken: cancellationToken);

        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = ComputeOtpHash(salt, normalizedRecipient, purpose.Trim().ToUpperInvariant(), plaintextCode);
        var challengeId = Guid.NewGuid().ToString("N");

        var stored = new StoredChallenge
        {
            ChallengeId = challengeId,
            RecipientNormalized = normalizedRecipient,
            Purpose = purpose.Trim().ToUpperInvariant(),
            Salt = salt,
            Hash = hash,
            ExpiresAtUtc = now.Add(effectiveTtl),
            MaxAttempts = maxAttempts
        };

        _challenges[challengeId] = stored;
        _cooldowns[cooldownKey] = now.Add(effectiveCooldown);

        return new OtpChallengeIssued(
            ChallengeId: challengeId,
            MaskedRecipient: MaskingHelper.MaskPhoneNumber(normalizedRecipient),
            Purpose: stored.Purpose,
            JobId: sendResp.JobId,
            ExpiresAtUtc: stored.ExpiresAtUtc,
            MaxAttempts: maxAttempts);
    }

    public bool VerifyChallenge(string challengeId, string recipient, string purpose, string submittedCode)
    {
        if (string.IsNullOrWhiteSpace(challengeId) || string.IsNullOrWhiteSpace(submittedCode) || string.IsNullOrWhiteSpace(purpose))
        {
            throw new NetGsmException(NetGsmErrorCodes.OtpInvalidCode, "OTP challenge ID, purpose, and code are required.");
        }

        var normalizedRecipient = PhoneNumberNormalizer.Normalize(recipient, PhoneNumberFormatMode.TurkeyGsmE164Only);
        var normalizedPurpose = purpose.Trim().ToUpperInvariant();

        if (!_challenges.TryGetValue(challengeId.Trim(), out var stored))
        {
            throw new NetGsmException(NetGsmErrorCodes.OtpInvalidCode, "OTP challenge not found.");
        }

        lock (stored.Sync)
        {
            if (stored.Consumed)
            {
                throw new NetGsmException(NetGsmErrorCodes.OtpAlreadyUsed, "OTP code has already been used.");
            }

            if (DateTimeOffset.UtcNow > stored.ExpiresAtUtc)
            {
                throw new NetGsmException(NetGsmErrorCodes.OtpExpired, "OTP code has expired.");
            }

            if (stored.Attempts >= stored.MaxAttempts)
            {
                throw new NetGsmException(NetGsmErrorCodes.OtpMaxAttemptsExceeded, "Maximum OTP verification attempts exceeded.");
            }

            if (!string.Equals(stored.RecipientNormalized, normalizedRecipient, StringComparison.Ordinal) ||
                !string.Equals(stored.Purpose, normalizedPurpose, StringComparison.Ordinal))
            {
                stored.Attempts++;
                throw new NetGsmException(NetGsmErrorCodes.OtpInvalidCode, "OTP challenge context mismatch.");
            }

            stored.Attempts++;
            var candidateHash = ComputeOtpHash(stored.Salt, normalizedRecipient, normalizedPurpose, submittedCode.Trim());
            if (!CryptographicOperations.FixedTimeEquals(candidateHash, stored.Hash))
            {
                if (stored.Attempts >= stored.MaxAttempts)
                {
                    throw new NetGsmException(NetGsmErrorCodes.OtpMaxAttemptsExceeded, "Maximum OTP verification attempts exceeded.");
                }

                throw new NetGsmException(NetGsmErrorCodes.OtpInvalidCode, "Invalid OTP verification code.");
            }

            stored.Consumed = true;
            return true;
        }
    }

    private static byte[] ComputeOtpHash(byte[] salt, string recipient, string purpose, string code)
    {
        var input = Encoding.UTF8.GetBytes($"{recipient}|{purpose}|{code}");
        using var hmac = new HMACSHA256(salt);
        return hmac.ComputeHash(input);
    }
}
