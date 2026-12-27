using System.Collections.ObjectModel;

namespace NetGSM.Sdk.Errors;

public static class NetGsmErrorCodes
{
    public const string SysUnexpected = "NGSDK-SYS-0001";
    public const string SysStartupFailed = "NGSDK-SYS-0002";
    public const string SysServiceUnavailable = "NGSDK-SYS-0003";
    public const string SysOperationCancelled = "NGSDK-SYS-0004";

    public const string CfgMissing = "NGSDK-CFG-0001";
    public const string CfgInvalid = "NGSDK-CFG-0002";
    public const string CfgInvalidEnvironment = "NGSDK-CFG-0003";
    public const string CfgProductionBlocked = "NGSDK-CFG-0004";

    public const string AuthFailed = "NGSDK-AUTH-0001";
    public const string AuthInvalidApiKey = "NGSDK-AUTH-0002";
    public const string AuthTokenExpired = "NGSDK-AUTH-0003";
    public const string AuthTokenRefreshFailed = "NGSDK-AUTH-0004";
    public const string AuthInvalidRefreshToken = "NGSDK-AUTH-0005";
    public const string AuthMissingScope = "NGSDK-AUTH-0006";
    public const string AuthInvalidSession = "NGSDK-AUTH-0007";
    public const string AuthAccountLocked = "NGSDK-AUTH-0008";

    public const string PermInsufficient = "NGSDK-PERM-0001";
    public const string PermResourceDenied = "NGSDK-PERM-0002";
    public const string PermAccountIsolationViolation = "NGSDK-PERM-0003";

    public const string ValRequiredFieldMissing = "NGSDK-VAL-0001";
    public const string ValInvalidPhoneNumber = "NGSDK-VAL-0002";
    public const string ValInvalidDate = "NGSDK-VAL-0003";
    public const string ValInvalidDateRange = "NGSDK-VAL-0004";
    public const string ValInvalidParameter = "NGSDK-VAL-0005";
    public const string ValMaxLengthExceeded = "NGSDK-VAL-0006";
    public const string ValInvalidDataFormat = "NGSDK-VAL-0007";
    public const string ValInvalidCountryCode = "NGSDK-VAL-0008";
    public const string ValPayloadTooLarge = "NGSDK-VAL-0009";

    public const string HttpConnectionError = "NGSDK-HTTP-0001";
    public const string HttpTimeout = "NGSDK-HTTP-0002";
    public const string HttpDnsError = "NGSDK-HTTP-0003";
    public const string HttpTlsError = "NGSDK-HTTP-0004";
    public const string HttpInvalidResponse = "NGSDK-HTTP-0005";
    public const string HttpRateLimitExceeded = "NGSDK-HTTP-0006";
    public const string HttpCircuitBreakerOpen = "NGSDK-HTTP-0007";
    public const string HttpUnexpectedContentType = "NGSDK-HTTP-0008";

    public const string ProvUnavailable = "NGSDK-PROV-0001";
    public const string ProvUnknownErrorCode = "NGSDK-PROV-0002";
    public const string ProvUnparseableResponse = "NGSDK-PROV-0003";
    public const string ProvSubscriptionRequired = "NGSDK-PROV-0004";
    public const string ProvUnconfirmedOutcome = "NGSDK-PROV-0005";
    public const string ProvServiceUnauthorized = "NGSDK-PROV-0006";

    public const string SmsInvalidMessage = "NGSDK-SMS-0001";
    public const string SmsInvalidRecipient = "NGSDK-SMS-0002";
    public const string SmsInvalidSenderHeader = "NGSDK-SMS-0003";
    public const string SmsSendRejected = "NGSDK-SMS-0004";
    public const string SmsPartialSuccess = "NGSDK-SMS-0005";
    public const string SmsJobNotFound = "NGSDK-SMS-0006";
    public const string SmsCannotCancel = "NGSDK-SMS-0007";
    public const string SmsSegmentCalculationError = "NGSDK-SMS-0008";
    public const string SmsEmptyRecipientList = "NGSDK-SMS-0009";
    public const string SmsRecipientBlacklisted = "NGSDK-SMS-0010";
    public const string SmsInvalidTemplate = "NGSDK-SMS-0011";
    public const string SmsReportUnavailable = "NGSDK-SMS-0012";
    public const string SmsEncodingError = "NGSDK-SMS-0013";
    public const string SmsSchedulingError = "NGSDK-SMS-0014";
    public const string SmsNoDeliverableMessages = "NGSDK-SMS-0015";

    public const string OtpSendFailed = "NGSDK-OTP-0001";
    public const string OtpInvalidCode = "NGSDK-OTP-0002";
    public const string OtpExpired = "NGSDK-OTP-0003";
    public const string OtpMaxAttemptsExceeded = "NGSDK-OTP-0004";
    public const string OtpAlreadyUsed = "NGSDK-OTP-0005";
    public const string OtpResendCooldown = "NGSDK-OTP-0006";

    public const string WaSendFailed = "NGSDK-WA-0001";
    public const string WaInvalidTemplate = "NGSDK-WA-0002";
    public const string WaUnsupportedMessageType = "NGSDK-WA-0003";
    public const string WaInvalidMediaFile = "NGSDK-WA-0004";
    public const string WaPolicyViolation = "NGSDK-WA-0005";
    public const string WaUnsupportedOperation = "NGSDK-WA-0006";

    public const string IysConsentNotFound = "NGSDK-IYS-0001";
    public const string IysInvalidBrandCode = "NGSDK-IYS-0002";
    public const string IysSaveFailed = "NGSDK-IYS-0003";
    public const string IysSearchFailed = "NGSDK-IYS-0004";
    public const string IysRecipientNotConsented = "NGSDK-IYS-0005";
    public const string IysModuleInactive = "NGSDK-IYS-0006";
    public const string IysDependencyError = "NGSDK-IYS-0007";

    public const string VoiceStartFailed = "NGSDK-VOICE-0001";
    public const string VoiceInvalidAudioFile = "NGSDK-VOICE-0002";
    public const string VoiceAudioUploadFailed = "NGSDK-VOICE-0003";
    public const string VoiceCancelFailed = "NGSDK-VOICE-0004";

    public const string FaxSendFailed = "NGSDK-FAX-0001";
    public const string FaxInvalidFile = "NGSDK-FAX-0002";
    public const string FaxUploadFailed = "NGSDK-FAX-0003";
    public const string FaxReportFailed = "NGSDK-FAX-0004";

    public const string CallOperationFailed = "NGSDK-CALL-0001";
    public const string CallRecordNotFound = "NGSDK-CALL-0002";
    public const string CallInvalidExtension = "NGSDK-CALL-0003";
    public const string CallReportFailed = "NGSDK-CALL-0004";

    public const string WebhookVerificationFailed = "NGSDK-WEBHOOK-0001";
    public const string WebhookInvalidPayload = "NGSDK-WEBHOOK-0002";
    public const string WebhookDuplicate = "NGSDK-WEBHOOK-0003";
    public const string WebhookReplayBlocked = "NGSDK-WEBHOOK-0004";
    public const string WebhookProcessingFailed = "NGSDK-WEBHOOK-0005";
    public const string WebhookUnsafeUrl = "NGSDK-WEBHOOK-0006";
    public const string WebhookAlreadyExists = "NGSDK-WEBHOOK-0007";

    public const string BalInsufficientBalance = "NGSDK-BAL-0001";
    public const string BalQueryFailed = "NGSDK-BAL-0002";
    public const string BalBudgetExceeded = "NGSDK-BAL-0003";
    public const string BalCostCalculationError = "NGSDK-BAL-0004";

    public const string DbConnectionError = "NGSDK-DB-0001";
    public const string DbSaveFailed = "NGSDK-DB-0002";
    public const string DbTransactionFailed = "NGSDK-DB-0003";
    public const string DbConcurrencyConflict = "NGSDK-DB-0004";
    public const string DbIntegrityViolation = "NGSDK-DB-0005";
    public const string DbSchemaFailed = "NGSDK-DB-0006";
    public const string DbBackupFailed = "NGSDK-DB-0007";

    public const string FileNotFound = "NGSDK-FILE-0001";
    public const string FileInvalidType = "NGSDK-FILE-0002";
    public const string FileSizeExceeded = "NGSDK-FILE-0003";
    public const string FileUnsafeBlocked = "NGSDK-FILE-0004";
    public const string FileProcessingFailed = "NGSDK-FILE-0005";

    public const string JobCreateFailed = "NGSDK-JOB-0001";
    public const string JobDuplicateBlocked = "NGSDK-JOB-0002";
    public const string JobWorkerFailed = "NGSDK-JOB-0003";
    public const string JobUnknownOutcome = "NGSDK-JOB-0004";
    public const string JobRetryLimitExceeded = "NGSDK-JOB-0005";
    public const string JobInvalidStateTransition = "NGSDK-JOB-0006";

    public const string SecSuspiciousBlocked = "NGSDK-SEC-0001";
    public const string SecUnsafeUrlBlocked = "NGSDK-SEC-0002";
    public const string SecLimitExceeded = "NGSDK-SEC-0003";
    public const string SecCsrfFailed = "NGSDK-SEC-0004";
    public const string SecEmergencyStopActive = "NGSDK-SEC-0005";

    public const string UiLoadFailed = "NGSDK-UI-0001";
    public const string UiFormFailed = "NGSDK-UI-0002";
    public const string UiExportFailed = "NGSDK-UI-0003";

    public const string SerJsonSerializeError = "NGSDK-SER-0001";
    public const string SerJsonDeserializeError = "NGSDK-SER-0002";
    public const string SerXmlParseError = "NGSDK-SER-0003";
}

public static class NetGsmErrorCatalog
{
    private static readonly ReadOnlyDictionary<string, NetGsmErrorDefinition> Registry = BuildRegistry();

    public static IReadOnlyCollection<NetGsmErrorDefinition> All => Registry.Values;

    public static bool TryGet(string code, out NetGsmErrorDefinition definition)
        => Registry.TryGetValue(code, out definition!);

    public static NetGsmErrorDefinition GetOrFallback(string code)
        => Registry.TryGetValue(code, out var def) ? def : Registry[NetGsmErrorCodes.SysUnexpected];

    private static ReadOnlyDictionary<string, NetGsmErrorDefinition> BuildRegistry()
    {
        var list = new List<NetGsmErrorDefinition>
        {
            Def(NetGsmErrorCodes.SysUnexpected, "UnexpectedSystemError", "SYS", NetGsmErrorSeverity.Critical, 500,
                "Beklenmeyen bir sistem hatası oluştu.", "An unexpected system error occurred.",
                "Unhandled exception captured at system boundary.", false, "Do not retry blindly; inspect logs by correlationId.", "Possible if thrown mid-send", "Critical"),
            Def(NetGsmErrorCodes.SysStartupFailed, "ApplicationStartupFailed", "SYS", NetGsmErrorSeverity.Critical, 500,
                "Uygulama başlatılamadı.", "Application startup failed.",
                "Critical dependency, database schema, or configuration validation failed during host boot.", false, "Fix configuration or dependency before restart.", "None", "Critical"),
            Def(NetGsmErrorCodes.SysServiceUnavailable, "CriticalServiceUnavailable", "SYS", NetGsmErrorSeverity.Critical, 503,
                "Kritik servis şu anda kullanılamıyor.", "A critical service is temporarily unavailable.",
                "Required internal or external dependency is unavailable or degraded.", true, "Retry read-only operations with exponential backoff.", "None on read; verify before retry on write", "Error"),
            Def(NetGsmErrorCodes.SysOperationCancelled, "OperationCancelled", "SYS", NetGsmErrorSeverity.Warning, 499,
                "İşlem iptal edildi.", "The operation was cancelled.",
                "CancellationToken was triggered by client disconnect, user cancel, or graceful shutdown.", false, "Only retry if caller initiates a new request after verifying provider status.", "Possible if cancelled after request transmitted", "Warning"),

            Def(NetGsmErrorCodes.CfgMissing, "MissingConfiguration", "CFG", NetGsmErrorSeverity.Critical, 500,
                "Zorunlu sistem yapılandırması eksik.", "Required system configuration is missing.",
                "A required option, credential, or service setting is absent.", false, "Provide missing configuration and restart.", "None", "Critical"),
            Def(NetGsmErrorCodes.CfgInvalid, "InvalidConfiguration", "CFG", NetGsmErrorSeverity.Error, 500,
                "Geçersiz yapılandırma değeri tespit edildi.", "Invalid configuration value detected.",
                "Configuration value failed startup or runtime validation.", false, "Correct configuration value.", "None", "Error"),
            Def(NetGsmErrorCodes.CfgInvalidEnvironment, "InvalidEnvironmentConfiguration", "CFG", NetGsmErrorSeverity.Error, 500,
                "Geçersiz çalışma ortamı yapılandırması.", "Invalid runtime environment configuration.",
                "Environment selection or endpoint mapping is invalid.", false, "Set Environment to Sandbox or Production.", "None", "Error"),
            Def(NetGsmErrorCodes.CfgProductionBlocked, "ProductionOperationBlocked", "CFG", NetGsmErrorSeverity.Warning, 403,
                "Canlı ortam işlemi güvenlik kilidi nedeniyle engellendi.", "Production operation blocked by safety guardrail.",
                "AllowProductionOperations is false while attempting a paid live NetGSM request.", false, "Enable AllowProductionOperations explicitly after verification.", "None", "Warning"),

            Def(NetGsmErrorCodes.AuthFailed, "AuthenticationFailed", "AUTH", NetGsmErrorSeverity.Error, 401,
                "Kimlik doğrulama başarısız oldu.", "Authentication failed.",
                "Credentials or authorization header rejected by panel or NetGSM API.", false, "Verify credentials before retrying.", "None", "Warning", "v3/v2/v1", "401 / 30 / 331 / 50", "/auth/v3/token/refresh"),
            Def(NetGsmErrorCodes.AuthInvalidApiKey, "InvalidApiKey", "AUTH", NetGsmErrorSeverity.Error, 401,
                "Geçersiz API anahtarı.", "Invalid API key.",
                "Provided NetGSM API key is malformed or not recognized.", false, "Generate a valid API key from NetGSM portal.", "None", "Error", "v3", "invalid_refresh_token", "/auth/v3/token/refresh"),
            Def(NetGsmErrorCodes.AuthTokenExpired, "TokenExpired", "AUTH", NetGsmErrorSeverity.Warning, 401,
                "Erişim jetonunun süresi doldu.", "Access token has expired.",
                "JWT access token expired or was invalidated by a newer refresh.", true, "Refresh token once via coordinated TokenRefreshCoordinator and replay idempotent request.", "None on read", "Warning", "v3/v1", "53 / 401", "/sms/v3/*, /iys/v1/*"),
            Def(NetGsmErrorCodes.AuthTokenRefreshFailed, "TokenRefreshFailed", "AUTH", NetGsmErrorSeverity.Error, 502,
                "Erişim jetonu yenilenemedi.", "Failed to refresh access token.",
                "Upstream Authorization API returned an error during coordinated token refresh.", true, "Retry on 502/503/429 only; never retry on 401.", "None", "Error", "v3", "502/503", "/auth/v3/token/refresh"),
            Def(NetGsmErrorCodes.AuthInvalidRefreshToken, "InvalidRefreshToken", "AUTH", NetGsmErrorSeverity.Critical, 401,
                "API anahtarı (refresh token) geçersiz veya iptal edilmiş.", "Refresh token (API key) is invalid or revoked.",
                "NetGSM returned 401 invalid_refresh_token; key rotated or sub-user password changed.", false, "Do NOT retry automatically; issue new API key in NetGSM portal.", "None", "Error", "v3", "invalid_refresh_token", "/auth/v3/token/refresh"),
            Def(NetGsmErrorCodes.AuthMissingScope, "MissingRequiredScope", "AUTH", NetGsmErrorSeverity.Error, 403,
                "Bu işlem için gerekli API kapsamı (scope) bulunamadı.", "Required authorization scope is missing.",
                "Access token does not include required scope for target NetGSM service.", false, "Re-issue API key with required service scope.", "None", "Warning", "v3", "403", "/sms/v3/*"),
            Def(NetGsmErrorCodes.AuthInvalidSession, "InvalidSession", "AUTH", NetGsmErrorSeverity.Warning, 401,
                "Oturumunuz geçersiz veya sonlandırılmış.", "Session is invalid or revoked.",
                "Panel session JWT was revoked, malformed, or expired.", false, "Sign in again.", "None", "Warning"),
            Def(NetGsmErrorCodes.AuthAccountLocked, "AccountLocked", "AUTH", NetGsmErrorSeverity.Warning, 423,
                "Çok fazla başarısız giriş nedeniyle hesap geçici olarak kilitlendi.", "Account temporarily locked due to repeated failed login attempts.",
                "Brute-force lockout policy triggered on panel user account.", false, "Wait for lockout expiry or ask administrator to unlock.", "None", "Warning"),

            Def(NetGsmErrorCodes.PermInsufficient, "InsufficientPermission", "PERM", NetGsmErrorSeverity.Warning, 403,
                "Bu işlemi gerçekleştirmek için yetkiniz bulunmuyor.", "You do not have permission to perform this action.",
                "Backend RBAC/permission policy rejected the authenticated user.", false, "Request role/permission elevation from administrator.", "None", "Warning"),
            Def(NetGsmErrorCodes.PermResourceDenied, "ResourceAccessDenied", "PERM", NetGsmErrorSeverity.Warning, 403,
                "İstenen kaynağa erişim yetkiniz yok.", "Access to the requested resource is denied.",
                "Object-level authorization check (BOLA/IDOR protection) blocked access.", false, "None.", "None", "Warning"),
            Def(NetGsmErrorCodes.PermAccountIsolationViolation, "AccountIsolationViolation", "PERM", NetGsmErrorSeverity.Critical, 403,
                "Farklı bir hesaba ait veriye erişim engellendi.", "Cross-account data access was blocked.",
                "User attempted to access or act upon a NetGSM account outside their assigned scope.", false, "None; logged as security audit event.", "None", "Critical"),

            Def(NetGsmErrorCodes.ValRequiredFieldMissing, "RequiredFieldMissing", "VAL", NetGsmErrorSeverity.Warning, 400,
                "Zorunlu bir alan eksik.", "A required field is missing.",
                "Input payload lacked one or more mandatory fields.", false, "Populate all required fields and resubmit.", "None", "Warning"),
            Def(NetGsmErrorCodes.ValInvalidPhoneNumber, "InvalidPhoneNumber", "VAL", NetGsmErrorSeverity.Warning, 400,
                "Geçersiz telefon numarası biçimi.", "Invalid phone number format.",
                "Phone number failed strict service-specific normalization/validation.", false, "Provide valid E.164 or service-compliant phone number.", "None", "Warning"),
            Def(NetGsmErrorCodes.ValInvalidDate, "InvalidDate", "VAL", NetGsmErrorSeverity.Warning, 400,
                "Geçersiz tarih veya saat değeri.", "Invalid date or time value.",
                "Date parameter is malformed, out of range, or in the past where future date is required.", false, "Supply valid ISO-8601 / service-specific date.", "None", "Warning"),
            Def(NetGsmErrorCodes.ValInvalidDateRange, "InvalidDateRange", "VAL", NetGsmErrorSeverity.Warning, 400,
                "Başlangıç tarihi bitiş tarihinden sonra olamaz veya aralık sınırını aşıyor.", "Invalid date range.",
                "Start date exceeds stop date or spans more than provider's maximum allowed window (e.g. 1 month).", false, "Adjust date range within allowed bounds.", "None", "Warning"),
            Def(NetGsmErrorCodes.ValInvalidParameter, "InvalidParameter", "VAL", NetGsmErrorSeverity.Warning, 400,
                "Geçersiz istek parametresi.", "Invalid request parameter.",
                "One or more query, route, or body parameters violated domain constraints.", false, "Fix invalid parameter and retry.", "None", "Warning"),
            Def(NetGsmErrorCodes.ValMaxLengthExceeded, "MaxLengthExceeded", "VAL", NetGsmErrorSeverity.Warning, 400,
                "İzin verilen maksimum karakter veya liste uzunluğu aşıldı.", "Maximum allowed length or item count exceeded.",
                "Field or collection exceeded SDK/NetGSM limits.", false, "Shorten content or split batch.", "None", "Warning"),
            Def(NetGsmErrorCodes.ValInvalidDataFormat, "InvalidDataFormat", "VAL", NetGsmErrorSeverity.Warning, 400,
                "Veri biçimi geçersiz.", "Invalid data format.",
                "Input did not conform to expected syntax (email, UUID, enum, encoding, etc.).", false, "Correct format.", "None", "Warning"),
            Def(NetGsmErrorCodes.ValInvalidCountryCode, "InvalidCountryCode", "VAL", NetGsmErrorSeverity.Warning, 400,
                "Geçersiz veya bu hizmette desteklenmeyen ülke kodu.", "Invalid or unsupported country code for this service.",
                "Endpoint only permits +90 (TR) numbers (e.g. OTP/Blacklist) or country code is invalid.", false, "Use a valid supported country code.", "None", "Warning"),
            Def(NetGsmErrorCodes.ValPayloadTooLarge, "PayloadTooLarge", "VAL", NetGsmErrorSeverity.Warning, 413,
                "İstek boyutu izin verilen sınırı aşıyor.", "Request payload exceeds maximum permitted size.",
                "HTTP body or uploaded file surpassed limit.", false, "Reduce request/file size.", "None", "Warning"),

            Def(NetGsmErrorCodes.HttpConnectionError, "HttpConnectionError", "HTTP", NetGsmErrorSeverity.Error, 502,
                "NetGSM sunucusuna bağlantı kurulamadı.", "Could not connect to NetGSM server.",
                "TCP connection failure or reset while communicating with upstream API.", true, "Retry read/idempotent endpoints only; mark paid sends UnknownOutcome if bytes were transmitted.", "High if after send", "Error"),
            Def(NetGsmErrorCodes.HttpTimeout, "HttpRequestTimeout", "HTTP", NetGsmErrorSeverity.Error, 504,
                "İstek zaman aşımına uğradı.", "The upstream request timed out.",
                "NetGSM API did not respond before configured timeout elapsed.", false, "Retry safe read endpoints; NEVER blindly retry paid send endpoints (mark UnknownOutcome).", "High on paid sends", "Error"),
            Def(NetGsmErrorCodes.HttpDnsError, "DnsResolutionError", "HTTP", NetGsmErrorSeverity.Error, 502,
                "Sunucu alan adı çözümlenemedi.", "DNS resolution failed for upstream host.",
                "SocketException / HostNotFound when resolving NetGSM host.", true, "Safe to retry because request never left client.", "None", "Error"),
            Def(NetGsmErrorCodes.HttpTlsError, "TlsValidationError", "HTTP", NetGsmErrorSeverity.Critical, 502,
                "Güvenli TLS/SSL sertifika doğrulaması başarısız oldu.", "TLS/SSL certificate validation failed.",
                "Remote certificate failed chain or hostname validation; SDK strictly refuses insecure certificates.", false, "Investigate network/MITM/trust store immediately.", "None", "Critical"),
            Def(NetGsmErrorCodes.HttpInvalidResponse, "InvalidHttpResponse", "HTTP", NetGsmErrorSeverity.Error, 502,
                "Sağlayıcıdan geçersiz HTTP yanıtı alındı.", "Received an invalid or unexpected HTTP response.",
                "Empty, truncated, or oversized HTTP response body from upstream.", false, "Verify status via report endpoint before any resend.", "Possible", "Error"),
            Def(NetGsmErrorCodes.HttpRateLimitExceeded, "RateLimitExceeded", "HTTP", NetGsmErrorSeverity.Warning, 429,
                "İstek hız sınırı aşıldı. Lütfen kısa süre sonra tekrar deneyin.", "Rate limit exceeded. Please retry later.",
                "HTTP 429 from NetGSM or local SDK/Panel rate limiter triggered.", true, "Honor Retry-After header with jitter on idempotent calls.", "None (429 means rejected)", "Warning", "v3/v1", "429", "All"),
            Def(NetGsmErrorCodes.HttpCircuitBreakerOpen, "CircuitBreakerOpen", "HTTP", NetGsmErrorSeverity.Error, 503,
                "Sağlayıcı koruma devresi geçici olarak açık.", "Upstream circuit breaker is temporarily open.",
                "Repeated upstream 5xx/network failures opened the local circuit breaker to prevent cascading failure.", true, "Wait for break duration before next attempt.", "None", "Warning"),
            Def(NetGsmErrorCodes.HttpUnexpectedContentType, "UnexpectedContentType", "HTTP", NetGsmErrorSeverity.Error, 502,
                "Sağlayıcı beklenmeyen içerik türü döndürdü.", "Upstream returned an unexpected Content-Type.",
                "Received HTML error page or unsupported media type instead of JSON/XML.", false, "Inspect upstream health; do not blindly retry paid operations.", "Possible", "Error"),

            Def(NetGsmErrorCodes.ProvUnavailable, "ProviderServiceUnavailable", "PROV", NetGsmErrorSeverity.Error, 503,
                "NetGSM servisi geçici olarak kullanılamıyor.", "NetGSM service is temporarily unavailable.",
                "Upstream returned HTTP 503 Service Unavailable.", true, "Safe to retry after backoff (NetGSM v3 503 indicates nothing was queued).", "Low (documented safe on v3 503)", "Error", "v3/v2/v1", "503", "All"),
            Def(NetGsmErrorCodes.ProvUnknownErrorCode, "UnknownProviderErrorCode", "PROV", NetGsmErrorSeverity.Error, 502,
                "Sağlayıcıdan tanımlanamayan bir hata kodu alındı.", "An unrecognized error code was returned by NetGSM.",
                "Provider returned a code not present in the mapped catalog for this service/version.", false, "Check raw providerCode and correlationId; do not blindly resend.", "Possible", "Error"),
            Def(NetGsmErrorCodes.ProvUnparseableResponse, "UnparseableProviderResponse", "PROV", NetGsmErrorSeverity.Error, 502,
                "Sağlayıcı yanıtı ayrıştırılamadı.", "Failed to parse response from NetGSM.",
                "Malformed JSON/XML or unexpected schema returned by provider.", false, "Check provider status/report before retrying.", "Possible", "Error"),
            Def(NetGsmErrorCodes.ProvSubscriptionRequired, "ServiceSubscriptionRequired", "PROV", NetGsmErrorSeverity.Warning, 403,
                "Bu hizmet için NetGSM hesabınızda aktif abonelik gerekiyor.", "An active NetGSM subscription is required for this service.",
                "NetGSM indicated the service/package (e.g. OTP WhatsApp, IYS, Voice) is not active on the account.", false, "Activate subscription in NetGSM web portal.", "None", "Warning"),
            Def(NetGsmErrorCodes.ProvUnconfirmedOutcome, "ProviderOutcomeUnconfirmed", "PROV", NetGsmErrorSeverity.Critical, 504,
                "İşlemin sağlayıcı tarafından kabul edilip edilmediği doğrulanamadı.", "Could not confirm whether NetGSM accepted the paid operation.",
                "Connection lost or timed out after sending paid request; status recorded as UnknownOutcome.", false, "DO NOT retry automatically. Reconcile via report endpoint first.", "CRITICAL - duplicate billing risk", "Critical"),
            Def(NetGsmErrorCodes.ProvServiceUnauthorized, "AccountServiceUnauthorized", "PROV", NetGsmErrorSeverity.Error, 403,
                "Hesabınızda bu hizmet veya API erişimi yetkili değil.", "Account lacks API authorization or IP whitelist permission for this service.",
                "NetGSM code 30 / HTTP 403 / IP restriction prevented API access.", false, "Check NetGSM Web Portal -> Subscription -> API Operations.", "None", "Error"),

            Def(NetGsmErrorCodes.SmsInvalidMessage, "SmsInvalidMessage", "SMS", NetGsmErrorSeverity.Warning, 400,
                "SMS mesaj içeriği geçersiz veya izin verilen sınırı aşıyor.", "SMS message text is invalid or exceeds maximum length.",
                "Empty text, unsupported characters, or length above encoding limit (v3 INVALID_MESSAGE / MESSAGE_TOO_LONG, v2 code 20).", false, "Adjust message text or encoding.", "None", "Warning", "v3/v2", "INVALID_MESSAGE / 20", "/sms/v3/send"),
            Def(NetGsmErrorCodes.SmsInvalidRecipient, "SmsInvalidRecipient", "SMS", NetGsmErrorSeverity.Warning, 400,
                "SMS alıcı telefon numarası geçersiz.", "SMS recipient phone number is invalid.",
                "Recipient failed E.164/TR format check or rejected with INVALID_RECIPIENT.", false, "Correct phone number.", "None", "Warning", "v3/v2", "INVALID_RECIPIENT", "/sms/v3/send"),
            Def(NetGsmErrorCodes.SmsInvalidSenderHeader, "SmsInvalidSenderHeader", "SMS", NetGsmErrorSeverity.Warning, 422,
                "Gönderici başlığı hesabınızda tanımlı veya kullanılabilir değil.", "Sender header is not registered or usable on this account.",
                "NetGSM returned 422 REJECTED_HEADER or v2 code 40.", false, "Select an active header from GET /sms/v3/senders.", "None", "Warning", "v3/v2", "REJECTED_HEADER / 40", "/sms/v3/send"),
            Def(NetGsmErrorCodes.SmsSendRejected, "SmsSendRejected", "SMS", NetGsmErrorSeverity.Error, 422,
                "SMS gönderimi sağlayıcı tarafından reddedildi.", "SMS submission was rejected by provider.",
                "NetGSM rejected SMS send request due to business or account rule.", false, "Inspect providerCode and fix request.", "None", "Error", "v3/v2", "422 / 70", "/sms/v3/send"),
            Def(NetGsmErrorCodes.SmsPartialSuccess, "SmsPartialSuccess", "SMS", NetGsmErrorSeverity.Warning, 202,
                "SMS gönderimi kısmen kabul edildi; bazı alıcılar reddedildi.", "SMS batch partially accepted; some recipients were rejected.",
                "NetGSM v3 accepted > 0 and rejected > 0 with rejectedItems details.", false, "Inspect rejectedItems; do not resend accepted recipients.", "High if full batch resent", "Warning", "v3", "PARTIAL", "/sms/v3/send"),
            Def(NetGsmErrorCodes.SmsJobNotFound, "SmsJobNotFound", "SMS", NetGsmErrorSeverity.Warning, 404,
                "Belirtilen SMS görevi bulunamadı.", "Specified SMS job was not found.",
                "Job ID does not exist or has expired from query window.", false, "Verify jobId and month.", "None", "Warning", "v3", "404", "/sms/v3/stats, /cancel"),
            Def(NetGsmErrorCodes.SmsCannotCancel, "SmsCannotCancel", "SMS", NetGsmErrorSeverity.Warning, 409,
                "SMS görevi iptal edilemiyor (gönderim başlamış veya tamamlanmış).", "SMS job cannot be cancelled because delivery has started or completed.",
                "Only SCHEDULED jobs prior to startAt can be cancelled via POST /sms/v3/cancel.", false, "None.", "None", "Warning", "v3", "409 / 422", "/sms/v3/cancel"),
            Def(NetGsmErrorCodes.SmsSegmentCalculationError, "SmsSegmentCalculationError", "SMS", NetGsmErrorSeverity.Warning, 400,
                "SMS uzunluk ve segment hesaplaması yapılamadı.", "SMS length and segment calculation failed.",
                "Invalid encoding or null message passed to segment calculator.", false, "Check encoding and message text.", "None", "Warning", "v3", "400", "/sms/v3/length"),
            Def(NetGsmErrorCodes.SmsEmptyRecipientList, "SmsEmptyRecipientList", "SMS", NetGsmErrorSeverity.Warning, 400,
                "En az bir SMS alıcısı belirtilmelidir.", "At least one SMS recipient is required.",
                "Messages or recipients list was empty.", false, "Add at least one valid recipient.", "None", "Warning"),
            Def(NetGsmErrorCodes.SmsRecipientBlacklisted, "SmsRecipientBlacklisted", "SMS", NetGsmErrorSeverity.Warning, 422,
                "Alıcı numara kara listede olduğu için gönderim engellendi.", "Recipient is blacklisted and cannot receive SMS.",
                "Number exists in local or NetGSM account blacklist.", false, "Remove from blacklist only with recipient consent.", "None", "Warning"),
            Def(NetGsmErrorCodes.SmsInvalidTemplate, "SmsInvalidTemplate", "SMS", NetGsmErrorSeverity.Warning, 400,
                "SMS şablonu geçersiz veya parametreleri uyuşmuyor.", "SMS template is invalid or parameters do not match.",
                "Template ID missing, inaccessible, or parameter length/type invalid.", false, "Check GET /sms/v3/templates schema.", "None", "Warning", "v3", "400", "/sms/v3/send/template"),
            Def(NetGsmErrorCodes.SmsReportUnavailable, "SmsReportUnavailable", "SMS", NetGsmErrorSeverity.Error, 502,
                "SMS teslimat raporu alınamadı.", "Could not retrieve SMS delivery report.",
                "Report endpoint returned an error or invalid payload.", true, "Retry after 60 seconds (recommended polling interval).", "None", "Error", "v3", "5xx", "/sms/v3/report"),
            Def(NetGsmErrorCodes.SmsEncodingError, "SmsEncodingError", "SMS", NetGsmErrorSeverity.Warning, 400,
                "SMS karakter kodlaması geçersiz.", "Invalid SMS character encoding.",
                "Unsupported encoding value specified (allowed: DEFAULT, TURKISH, UNICODE).", false, "Use DEFAULT, TURKISH, or UNICODE.", "None", "Warning"),
            Def(NetGsmErrorCodes.SmsSchedulingError, "SmsSchedulingError", "SMS", NetGsmErrorSeverity.Warning, 400,
                "SMS zamanlama tarihleri geçersiz.", "SMS scheduling dates are invalid.",
                "startAt is in the past or stopAt precedes startAt.", false, "Provide valid future scheduling timestamps.", "None", "Warning"),
            Def(NetGsmErrorCodes.SmsNoDeliverableMessages, "SmsNoDeliverableMessages", "SMS", NetGsmErrorSeverity.Warning, 422,
                "Listedeki hiçbir SMS kaydı gönderilebilir durumda değil.", "No deliverable messages in batch; job was not created.",
                "NetGSM v3 returned 422 NO_DELIVERABLE_MESSAGES because every item failed validation.", false, "Fix rejectedItems before resubmitting.", "None", "Warning", "v3", "NO_DELIVERABLE_MESSAGES", "/sms/v3/send"),

            Def(NetGsmErrorCodes.OtpSendFailed, "OtpSendFailed", "OTP", NetGsmErrorSeverity.Error, 502,
                "Doğrulama kodu (OTP) gönderilemedi.", "Failed to send OTP SMS.",
                "Upstream /sms/v3/send/otp or /sms/rest/v2/otp failed.", false, "Retry only on confirmed 503; never retry on timeout.", "Possible if timeout", "Error", "v3/v2", "4xx/5xx", "/sms/v3/send/otp"),
            Def(NetGsmErrorCodes.OtpInvalidCode, "OtpInvalidCode", "OTP", NetGsmErrorSeverity.Warning, 400,
                "Girilen doğrulama kodu hatalı.", "The verification code is invalid.",
                "Submitted OTP code did not match constant-time hashed challenge.", false, "Prompt user to re-enter code (bounded by max attempts).", "None", "Warning"),
            Def(NetGsmErrorCodes.OtpExpired, "OtpExpired", "OTP", NetGsmErrorSeverity.Warning, 410,
                "Doğrulama kodunun süresi doldu.", "The verification code has expired.",
                "OTP challenge TTL elapsed prior to verification.", false, "Request a new OTP challenge.", "None", "Warning"),
            Def(NetGsmErrorCodes.OtpMaxAttemptsExceeded, "OtpMaxAttemptsExceeded", "OTP", NetGsmErrorSeverity.Warning, 429,
                "Maksimum doğrulama deneme sayısı aşıldı.", "Maximum OTP verification attempts exceeded.",
                "Brute-force protection invalidated the OTP challenge.", false, "Request a new OTP after cooldown.", "None", "Warning"),
            Def(NetGsmErrorCodes.OtpAlreadyUsed, "OtpAlreadyUsed", "OTP", NetGsmErrorSeverity.Warning, 409,
                "Bu doğrulama kodu daha önce kullanıldı.", "This verification code has already been used.",
                "Single-use OTP replay attempt rejected atomically.", false, "Request a new OTP if needed.", "None", "Warning"),
            Def(NetGsmErrorCodes.OtpResendCooldown, "OtpResendCooldown", "OTP", NetGsmErrorSeverity.Warning, 429,
                "Yeni doğrulama kodu göndermek için lütfen bekleme süresinin dolmasını bekleyin.", "Please wait before requesting another OTP code.",
                "Anti-spam resend cooldown or hourly OTP quota active for recipient.", false, "Wait until cooldown expires.", "None", "Warning"),

            Def(NetGsmErrorCodes.WaSendFailed, "WhatsAppSendFailed", "WA", NetGsmErrorSeverity.Error, 502,
                "WhatsApp mesajı gönderilemedi.", "Failed to send WhatsApp message.",
                "WhatsApp Business API rejected or failed to process request.", false, "Inspect providerCode; do not resend paid message on unknown outcome.", "Possible", "Error", "v1", "400/500", "/messages/*"),
            Def(NetGsmErrorCodes.WaInvalidTemplate, "WhatsAppInvalidTemplate", "WA", NetGsmErrorSeverity.Warning, 400,
                "WhatsApp şablonu onaylı değil veya parametreleri hatalı.", "WhatsApp template is pending/unapproved or parameters are invalid.",
                "Meta/NetGSM rejected template (e.g. Template PENDING or mismatched components).", false, "Verify approved template via GET /template/list.", "None", "Warning", "v1", "400", "/messages/template"),
            Def(NetGsmErrorCodes.WaUnsupportedMessageType, "WhatsAppUnsupportedMessageType", "WA", NetGsmErrorSeverity.Warning, 400,
                "Desteklenmeyen WhatsApp mesaj türü.", "Unsupported WhatsApp message type.",
                "Message type is not supported by NetGSM WhatsApp v1 API.", false, "Use a supported message endpoint.", "None", "Warning"),
            Def(NetGsmErrorCodes.WaInvalidMediaFile, "WhatsAppInvalidMediaFile", "WA", NetGsmErrorSeverity.Warning, 400,
                "WhatsApp medya dosyası geçersiz veya boyut sınırını aşıyor.", "WhatsApp media file is invalid or exceeds size limit.",
                "Media URL/file type unsupported or HTTP 413 returned.", false, "Supply a valid media file within WhatsApp limits.", "None", "Warning", "v1", "413", "/messages/image|video|document|audio"),
            Def(NetGsmErrorCodes.WaPolicyViolation, "WhatsAppPolicyViolation", "WA", NetGsmErrorSeverity.Warning, 400,
                "WhatsApp 24 saatlik iletişim penceresi veya politika kuralı ihlal edildi.", "WhatsApp 24-hour session window or messaging policy violated.",
                "Free-form message sent outside 24h customer-care window; approved template required.", false, "Use an approved WhatsApp template message.", "None", "Warning", "v1", "400", "/messages/text"),
            Def(NetGsmErrorCodes.WaUnsupportedOperation, "WhatsAppUnsupportedOperation", "WA", NetGsmErrorSeverity.Warning, 501,
                "Bu işlem ilgili WhatsApp numarasında desteklenmiyor.", "This WhatsApp operation is not supported for this number.",
                "Provider returned HTTP 501 (e.g. two-step verification PIN not supported) or operation requires NetGSM portal.", false, "Perform configuration in NetGSM portal if applicable.", "None", "Warning", "v1", "501", "/twoStepVerification"),

            Def(NetGsmErrorCodes.IysConsentNotFound, "IysConsentNotFound", "IYS", NetGsmErrorSeverity.Info, 404,
                "İYS izin kaydı bulunamadı.", "IYS consent record was not found.",
                "NetGSM IYS API returned errorCode 81 / HTTP 404.", false, "Register consent before sending commercial messages.", "None", "Information", "v1", "81", "/iys/v1/consents"),
            Def(NetGsmErrorCodes.IysInvalidBrandCode, "IysInvalidBrandCode", "IYS", NetGsmErrorSeverity.Warning, 400,
                "Geçersiz İYS marka kodu.", "Invalid IYS brand code.",
                "brandCode missing, <= 0, or unauthorized for account.", false, "Provide valid registered IYS brandCode.", "None", "Warning", "v1", "70 / 120", "/iys/v1/*"),
            Def(NetGsmErrorCodes.IysSaveFailed, "IysConsentSaveFailed", "IYS", NetGsmErrorSeverity.Error, 422,
                "İYS izin kaydı başarısız oldu.", "Failed to save IYS consent.",
                "POST /iys/v1/consents rejected payload or returned errorCode != 0.", false, "Inspect validation details.", "None", "Error", "v1", "70 / 120 / 130", "/iys/v1/consents"),
            Def(NetGsmErrorCodes.IysSearchFailed, "IysConsentSearchFailed", "IYS", NetGsmErrorSeverity.Error, 502,
                "İYS izin sorgulaması başarısız oldu.", "Failed to query IYS consent.",
                "GET /iys/v1/consents failed.", true, "Retry on 5xx/141.", "None", "Error", "v1", "112 / 141", "/iys/v1/consents"),
            Def(NetGsmErrorCodes.IysRecipientNotConsented, "IysRecipientNotConsented", "IYS", NetGsmErrorSeverity.Warning, 422,
                "Alıcının ticari elektronik ileti onayı bulunmamaktadır.", "Recipient has not consented to commercial messages under IYS.",
                "Commercial transmission blocked due to IYS rejection (code 50/51 or local IYS check).", false, "Do NOT bypass IYS control.", "None", "Warning", "v1/v2", "50 / 51", "/sms/*"),
            Def(NetGsmErrorCodes.IysModuleInactive, "IysModuleInactive", "IYS", NetGsmErrorSeverity.Warning, 403,
                "Hesabınızda NetİYS modülü aktif değil.", "NetIYS module is not active on this NetGSM account.",
                "NetGSM IYS API returned errorCode 63 (IYS_MODULE_INACTIVE).", false, "Activate NetIYS module in NetGSM web portal.", "None", "Warning", "v1", "63", "/iys/v1/*"),
            Def(NetGsmErrorCodes.IysDependencyError, "IysUpstreamDependencyError", "IYS", NetGsmErrorSeverity.Error, 424,
                "Merkezi İYS sisteminden geçerli yanıt alınamadı.", "Central IYS upstream system failed to return a valid response.",
                "NetGSM IYS API returned errorCode 112 (HTTP 424) or 141 (HTTP 503).", true, "Retry after short exponential backoff.", "None", "Error", "v1", "112 / 141", "/iys/v1/*"),

            Def(NetGsmErrorCodes.VoiceStartFailed, "VoiceMessageStartFailed", "VOICE", NetGsmErrorSeverity.Error, 502,
                "Sesli mesaj başlatılamadı.", "Failed to start voice message campaign.",
                "POST /voicesms/send returned error code.", false, "Check parameters, audioId, and balance.", "Possible if timeout", "Error", "v1", "20/30/40/70", "/voicesms/send"),
            Def(NetGsmErrorCodes.VoiceInvalidAudioFile, "VoiceInvalidAudioFile", "VOICE", NetGsmErrorSeverity.Warning, 400,
                "Geçersiz ses dosyası (yalnızca .wav ve en fazla 4 MB desteklenir).", "Invalid audio file (only .wav up to 4 MB is supported).",
                "Audio upload failed extension, magic-byte, or 4 MB size check.", false, "Convert audio to valid .wav under 4 MB.", "None", "Warning", "v1", "20 / 40", "/voicesms/upload"),
            Def(NetGsmErrorCodes.VoiceAudioUploadFailed, "VoiceAudioUploadFailed", "VOICE", NetGsmErrorSeverity.Error, 502,
                "Ses dosyası NetGSM sunucusuna yüklenemedi.", "Failed to upload audio file to NetGSM.",
                "POST /voicesms/upload returned provider failure.", true, "Retry upload if transient 5xx.", "None", "Error", "v1", "10 / 5xx", "/voicesms/upload"),
            Def(NetGsmErrorCodes.VoiceCancelFailed, "VoiceMessageCancelFailed", "VOICE", NetGsmErrorSeverity.Warning, 409,
                "Sesli mesaj görevi iptal edilemedi.", "Could not cancel voice message job.",
                "POST /voicesms/edit failed because job already started or invalid bulkid.", false, "Verify bulkid and schedule status.", "None", "Warning", "v1", "60 / 70", "/voicesms/edit"),

            Def(NetGsmErrorCodes.FaxSendFailed, "FaxSendFailed", "FAX", NetGsmErrorSeverity.Error, 502,
                "Faks gönderimi başarısız oldu.", "Fax transmission failed.",
                "POST /fax/send (parametre=2) returned error code (50/60/70/80/90/100).", false, "Verify refid, recipient numbers, and balance.", "Possible if timeout", "Error", "v1", "50/60/70/80/90/100", "/fax/send"),
            Def(NetGsmErrorCodes.FaxInvalidFile, "FaxInvalidFile", "FAX", NetGsmErrorSeverity.Warning, 400,
                "Geçersiz faks dosyası veya boyut aşımı (maks 8 MB).", "Invalid fax file format or size exceeds 8 MB.",
                "Allowed extensions: .jpeg,.jpg,.png,.gif,.pdf,.doc,.docx,.xls,.xlsx up to 8 MB (provider codes 20/40/90).", false, "Provide supported file <= 8 MB.", "None", "Warning", "v1", "20 / 40 / 90", "/fax/send"),
            Def(NetGsmErrorCodes.FaxUploadFailed, "FaxFileUploadFailed", "FAX", NetGsmErrorSeverity.Error, 502,
                "Faks dosyası yüklenemedi.", "Failed to upload fax document.",
                "POST /fax/send (parametre=1) returned code 10 or 5xx.", true, "Retry file upload.", "None", "Error", "v1", "10", "/fax/send"),
            Def(NetGsmErrorCodes.FaxReportFailed, "FaxReportFailed", "FAX", NetGsmErrorSeverity.Error, 502,
                "Faks raporu alınamadı.", "Could not retrieve fax report.",
                "POST /fax/report or /fax/receive failed.", true, "Retry read operation.", "None", "Error", "v1", "30/60/70", "/fax/report"),

            Def(NetGsmErrorCodes.CallOperationFailed, "CallOperationFailed", "CALL", NetGsmErrorSeverity.Error, 502,
                "Santral / çağrı işlemi gerçekleştirilemedi.", "PBX / call operation failed.",
                "Netsipp or legacy Netsantral CRM command returned error.", false, "Verify tenant/service number, queue, and extension.", "Possible on originate", "Error", "v1", "70 / 4xx / 5xx", "/v1/crm/*"),
            Def(NetGsmErrorCodes.CallRecordNotFound, "CallRecordNotFound", "CALL", NetGsmErrorSeverity.Info, 404,
                "Çağrı kaydı bulunamadı.", "Call record not found.",
                "No CDR or voicemail entries matched filter criteria (code 60 / 404).", false, "Adjust date range or filter.", "None", "Information", "v1", "60 / 404", "/voice/report, /v1/reports/calls"),
            Def(NetGsmErrorCodes.CallInvalidExtension, "CallInvalidExtension", "CALL", NetGsmErrorSeverity.Warning, 400,
                "Geçersiz dahili numara veya kuyruk adı.", "Invalid extension or queue name.",
                "Extension/queue does not exist or failed validation.", false, "Provide valid extension or queue.", "None", "Warning", "v1", "70", "/v1/crm/*"),
            Def(NetGsmErrorCodes.CallReportFailed, "CallReportFailed", "CALL", NetGsmErrorSeverity.Error, 502,
                "Çağrı veya telesekreter raporu alınamadı.", "Failed to retrieve call or voicemail report.",
                "Landline / Netsipp report query failed.", true, "Retry safe read query.", "None", "Error", "v1", "30/70/5xx", "/voice/report"),

            Def(NetGsmErrorCodes.WebhookVerificationFailed, "WebhookVerificationFailed", "WEBHOOK", NetGsmErrorSeverity.Warning, 401,
                "Webhook kimlik doğrulaması başarısız.", "Webhook authentication/verification failed.",
                "Inbound webhook lacked expected secret header or verification token.", false, "Verify configured webhook header in NetGSM and panel.", "None", "Warning"),
            Def(NetGsmErrorCodes.WebhookInvalidPayload, "WebhookInvalidPayload", "WEBHOOK", NetGsmErrorSeverity.Warning, 400,
                "Geçersiz webhook veri yapısı.", "Invalid webhook payload.",
                "Inbound webhook JSON failed schema validation or exceeded body limit.", false, "Inspect payload schema.", "None", "Warning"),
            Def(NetGsmErrorCodes.WebhookDuplicate, "WebhookDuplicateDetected", "WEBHOOK", NetGsmErrorSeverity.Info, 200,
                "Mükerrer webhook olayı güvenli şekilde yok sayıldı.", "Duplicate webhook event safely acknowledged as idempotent no-op.",
                "Event ID was already processed in inbox store.", false, "None (already processed).", "None", "Information"),
            Def(NetGsmErrorCodes.WebhookReplayBlocked, "WebhookReplayBlocked", "WEBHOOK", NetGsmErrorSeverity.Warning, 409,
                "Eski veya tekrar oynatılan webhook isteği engellendi.", "Stale or replayed webhook request blocked.",
                "Webhook timestamp exceeded replay tolerance window or nonce reused.", false, "None.", "None", "Warning"),
            Def(NetGsmErrorCodes.WebhookProcessingFailed, "WebhookProcessingFailed", "WEBHOOK", NetGsmErrorSeverity.Error, 500,
                "Webhook olayı işlenemedi ve dead-letter kuyruğuna alındı.", "Webhook processing failed and was moved to dead-letter queue.",
                "Downstream reconciliation failed while updating local operation state.", true, "Replay from DLQ after resolving root cause.", "None (idempotent state guard)", "Error"),
            Def(NetGsmErrorCodes.WebhookUnsafeUrl, "WebhookUnsafeUrl", "WEBHOOK", NetGsmErrorSeverity.Warning, 400,
                "Güvensiz webhook adresi (yerel/özel ağ veya geçersiz şema) engellendi.", "Unsafe webhook URL blocked (SSRF protection).",
                "Target webhook URL resolved to loopback, private RFC1918, link-local, or cloud metadata address.", false, "Use a public HTTPS URL.", "None", "Warning", "v3/v1", "400", "/sms/v3/webhooks/*, /iys/v1/webhooks"),
            Def(NetGsmErrorCodes.WebhookAlreadyExists, "WebhookAlreadyExists", "WEBHOOK", NetGsmErrorSeverity.Warning, 409,
                "Bu hesap için zaten kayıtlı bir webhook bulunuyor; önce mevcut kaydı silin.", "A webhook is already registered for this account; delete it first.",
                "NetGSM SMS v3 returns HTTP 409 when registering a webhook over an existing one.", false, "Call DELETE webhook before POST.", "None", "Warning", "v3", "409", "/sms/v3/webhooks/*"),

            Def(NetGsmErrorCodes.BalInsufficientBalance, "InsufficientBalance", "BAL", NetGsmErrorSeverity.Error, 402,
                "NetGSM hesap bakiyeniz veya paketiniz yetersiz.", "Insufficient NetGSM account balance or package.",
                "Provider returned 402 INSUFFICIENT_FUNDS, Fax code 80, or SMS INSUFFICIENT_CREDIT.", false, "Top up NetGSM credit or package before retrying.", "None", "Error", "v3/v1", "402 / 80 / INSUFFICIENT_FUNDS", "All paid"),
            Def(NetGsmErrorCodes.BalQueryFailed, "BalanceQueryFailed", "BAL", NetGsmErrorSeverity.Error, 502,
                "Bakiye bilgisi sorgulanamadı.", "Failed to query balance.",
                "GET /sms/v3/balance failed.", true, "Retry read operation.", "None", "Error", "v3", "5xx", "/sms/v3/balance"),
            Def(NetGsmErrorCodes.BalBudgetExceeded, "SendingBudgetExceeded", "BAL", NetGsmErrorSeverity.Warning, 403,
                "Tanımlı gönderim bütçesi veya günlük/aylık limit aşıldı.", "Configured sending budget or daily/monthly quota exceeded.",
                "Local paid-operation guardrail blocked transmission to protect against runaway billing.", false, "Increase quota via administrator if legitimate.", "None", "Warning"),
            Def(NetGsmErrorCodes.BalCostCalculationError, "CostCalculationError", "BAL", NetGsmErrorSeverity.Error, 400,
                "Maliyet veya bakiye hesaplaması yapılamadı.", "Failed to calculate estimated cost or parse balance.",
                "Invalid decimal/culture format or negative/overflowing numeric input.", false, "Check numeric inputs.", "None", "Error"),

            Def(NetGsmErrorCodes.DbConnectionError, "DatabaseConnectionError", "DB", NetGsmErrorSeverity.Critical, 503,
                "Veritabanı bağlantısı kurulamadı.", "Could not connect to database.",
                "Database engine unreachable or connection pool exhausted.", true, "Verify DB availability and connection configuration.", "None", "Critical"),
            Def(NetGsmErrorCodes.DbSaveFailed, "DatabaseSaveFailed", "DB", NetGsmErrorSeverity.Error, 500,
                "Veri kaydı tamamlanamadı.", "Failed to persist data to database.",
                "SQL Server rejected the write.", false, "Check constraint violations or retry after reconciliation.", "Possible if after external call", "Error"),
            Def(NetGsmErrorCodes.DbTransactionFailed, "DatabaseTransactionFailed", "DB", NetGsmErrorSeverity.Error, 500,
                "Veritabanı işlemi (transaction) geri alındı.", "Database transaction failed and was rolled back.",
                "Transactional unit of work failed to commit.", false, "Inspect error logs.", "None if rolled back pre-send", "Error"),
            Def(NetGsmErrorCodes.DbConcurrencyConflict, "DatabaseConcurrencyConflict", "DB", NetGsmErrorSeverity.Warning, 409,
                "Kayıt başka bir kullanıcı veya işlem tarafından değiştirildi.", "Record was concurrently modified by another operation.",
                "Optimistic concurrency token mismatch.", true, "Reload latest state and re-apply if still valid.", "None", "Warning"),
            Def(NetGsmErrorCodes.DbIntegrityViolation, "DatabaseIntegrityViolation", "DB", NetGsmErrorSeverity.Error, 409,
                "Veri bütünlüğü veya benzersizlik kısıtı ihlal edildi.", "Database integrity or unique constraint violation.",
                "Duplicate unique key or invalid foreign key reference.", false, "Check duplicate key or parent reference.", "None", "Error"),
            Def(NetGsmErrorCodes.DbSchemaFailed, "DatabaseSchemaFailed", "DB", NetGsmErrorSeverity.Critical, 500,
                "Veritabanı şeması hazırlanamadı.", "Database schema could not be prepared.",
                "Creating the netgsm schema in SQL Server failed.", false, "Check that the login may create a schema and tables.", "None", "Critical"),

            Def(NetGsmErrorCodes.DbBackupFailed, "DatabaseBackupFailed", "DB", NetGsmErrorSeverity.Error, 500,
                "Veritabanı yedeği alınamadı.", "Database backup failed.",
                "SQL Server could not write the backup file.", false, "Check the BACKUP DATABASE permission and the default backup folder.", "None", "Error"),

            Def(NetGsmErrorCodes.FileNotFound, "FileNotFound", "FILE", NetGsmErrorSeverity.Warning, 404,
                "İstenen dosya bulunamadı.", "Requested file was not found.",
                "File path or attachment record does not exist.", false, "Verify file identifier.", "None", "Warning"),
            Def(NetGsmErrorCodes.FileInvalidType, "InvalidFileType", "FILE", NetGsmErrorSeverity.Warning, 400,
                "Desteklenmeyen dosya türü veya MIME biçimi.", "Unsupported file extension or MIME type.",
                "File extension/magic bytes did not match allowlist.", false, "Upload an allowed file format.", "None", "Warning"),
            Def(NetGsmErrorCodes.FileSizeExceeded, "FileSizeExceeded", "FILE", NetGsmErrorSeverity.Warning, 413,
                "Dosya boyutu izin verilen sınırı aşıyor.", "File size exceeds maximum limit.",
                "Uploaded file surpassed service limit (4 MB voice / 8 MB fax / 5 MB import).", false, "Upload a smaller file.", "None", "Warning"),
            Def(NetGsmErrorCodes.FileUnsafeBlocked, "UnsafeFileBlocked", "FILE", NetGsmErrorSeverity.Critical, 400,
                "Güvenlik kontrolünden geçemeyen dosya engellendi.", "Potentially unsafe file or path traversal attempt was blocked.",
                "Path traversal sequence, double extension, or disallowed executable signature detected.", false, "Upload a clean, authorized document.", "None", "Critical"),
            Def(NetGsmErrorCodes.FileProcessingFailed, "FileProcessingFailed", "FILE", NetGsmErrorSeverity.Error, 422,
                "Dosya içeriği işlenemedi.", "Failed to process uploaded file content.",
                "CSV/file parsing error or corrupted file.", false, "Verify file encoding (UTF-8) and format.", "None", "Error"),

            Def(NetGsmErrorCodes.JobCreateFailed, "JobCreationFailed", "JOB", NetGsmErrorSeverity.Error, 500,
                "Gönderim görevi oluşturulamadı.", "Failed to create operation job.",
                "Unable to initialize tracked operation state record.", false, "Inspect database health.", "None", "Error"),
            Def(NetGsmErrorCodes.JobDuplicateBlocked, "DuplicateJobBlocked", "JOB", NetGsmErrorSeverity.Warning, 409,
                "Aynı idempotency anahtarıyla mükerrer işlem engellendi.", "Duplicate paid operation blocked by idempotency guard.",
                "An active or completed operation already exists for the supplied Idempotency-Key.", false, "Query existing operation status instead of resending.", "Prevented", "Warning"),
            Def(NetGsmErrorCodes.JobWorkerFailed, "WorkerExecutionFailed", "JOB", NetGsmErrorSeverity.Error, 500,
                "Arka plan görev işçisi işlem sırasında hata aldı.", "Background worker failed while executing job.",
                "Unhandled error during leased worker execution.", false, "Inspect job status before manual reconciliation.", "Guarded by state machine", "Error"),
            Def(NetGsmErrorCodes.JobUnknownOutcome, "OperationUnknownOutcome", "JOB", NetGsmErrorSeverity.Critical, 504,
                "İşlem sonucu belirsiz; mükerrer gönderimi önlemek için manuel doğrulama gerekiyor.", "Operation outcome is unknown; manual reconciliation required to prevent duplicate billing.",
                "Paid request failed ambiguously after network transmission.", false, "NEVER auto-retry. Reconcile via NetGSM report API.", "CRITICAL - guarded", "Critical"),
            Def(NetGsmErrorCodes.JobRetryLimitExceeded, "RetryLimitExceeded", "JOB", NetGsmErrorSeverity.Error, 503,
                "Maksimum yeniden deneme sayısı aşıldı.", "Maximum retry attempts exceeded.",
                "All bounded retry attempts for an idempotent operation failed.", false, "Investigate upstream health.", "None", "Error"),
            Def(NetGsmErrorCodes.JobInvalidStateTransition, "InvalidJobStateTransition", "JOB", NetGsmErrorSeverity.Warning, 409,
                "Geçersiz işlem durum geçişi engellendi.", "Invalid operation state transition rejected.",
                "Attempted illegal or backwards state transition (e.g. Delivered -> Pending).", false, "None.", "None", "Warning"),

            Def(NetGsmErrorCodes.SecSuspiciousBlocked, "SuspiciousActivityBlocked", "SEC", NetGsmErrorSeverity.Critical, 403,
                "Şüpheli işlem güvenlik politikası tarafından engellendi.", "Suspicious activity blocked by security policy.",
                "Anomalous traffic, abuse pattern, or injection payload detected.", false, "Review security audit log.", "None", "Critical"),
            Def(NetGsmErrorCodes.SecUnsafeUrlBlocked, "UnsafeUrlBlocked", "SEC", NetGsmErrorSeverity.Critical, 400,
                "Güvensiz URL veya iç ağ adresi engellendi.", "Unsafe URL or private/internal network address blocked.",
                "SSRF validator rejected loopback, private IP, link-local, or cloud metadata host.", false, "Provide a verified public HTTPS URL.", "None", "Critical"),
            Def(NetGsmErrorCodes.SecLimitExceeded, "SecurityRateLimitExceeded", "SEC", NetGsmErrorSeverity.Warning, 429,
                "Güvenlik istek sınırı aşıldı.", "Security rate limit exceeded.",
                "Login, OTP, or API abuse threshold reached.", false, "Wait for rate limit window reset.", "None", "Warning"),
            Def(NetGsmErrorCodes.SecCsrfFailed, "CsrfValidationFailed", "SEC", NetGsmErrorSeverity.Warning, 403,
                "Güvenlik doğrulaması (CSRF) başarısız oldu.", "CSRF validation failed.",
                "State-changing browser request lacked valid anti-CSRF header/origin check.", false, "Refresh the page and retry.", "None", "Warning"),
            Def(NetGsmErrorCodes.SecEmergencyStopActive, "EmergencySendingStopActive", "SEC", NetGsmErrorSeverity.Critical, 503,
                "Acil gönderim durdurma kilidi aktif; tüm giden iletişim durduruldu.", "Emergency kill switch is active; all outbound transmissions are halted.",
                "Administrator enabled global emergency stop switch.", false, "Disable emergency stop in System Settings once incident is resolved.", "None", "Critical"),

            Def(NetGsmErrorCodes.UiLoadFailed, "UiDataLoadFailed", "UI", NetGsmErrorSeverity.Warning, 500,
                "Sayfa verileri yüklenemedi.", "Failed to load page data.",
                "Panel UI could not fetch required view data from backend.", true, "Retry loading view.", "None", "Warning"),
            Def(NetGsmErrorCodes.UiFormFailed, "UiFormSubmissionFailed", "UI", NetGsmErrorSeverity.Warning, 400,
                "Form işlemi tamamlanamadı.", "Form submission could not be completed.",
                "Client or server rejected form submission.", false, "Review highlighted validation errors.", "None", "Warning"),
            Def(NetGsmErrorCodes.UiExportFailed, "UiReportExportFailed", "UI", NetGsmErrorSeverity.Error, 500,
                "Rapor dışa aktarılamadı.", "Failed to export report.",
                "CSV/report export generation failed or permission denied.", true, "Retry export.", "None", "Error"),

            Def(NetGsmErrorCodes.SerJsonSerializeError, "JsonSerializationError", "SER", NetGsmErrorSeverity.Error, 500,
                "JSON veri dönüştürme hatası.", "JSON serialization failed.",
                "Failed to serialize request DTO to JSON.", false, "Inspect DTO structure.", "None", "Error"),
            Def(NetGsmErrorCodes.SerJsonDeserializeError, "JsonDeserializationError", "SER", NetGsmErrorSeverity.Error, 502,
                "JSON yanıt ayrıştırma hatası.", "JSON deserialization failed.",
                "Response body was not valid JSON or did not match expected contract.", false, "Inspect raw response structure.", "Possible", "Error"),
            Def(NetGsmErrorCodes.SerXmlParseError, "XmlParsingError", "SER", NetGsmErrorSeverity.Error, 502,
                "XML yanıt ayrıştırma hatası.", "XML parsing failed.",
                "Legacy XML response from NetGSM was malformed or contained unsafe DTD/XXE construct (DTD processing strictly forbidden).", false, "Verify legacy API response format.", "Possible", "Error")
        };

        var dict = new Dictionary<string, NetGsmErrorDefinition>(list.Count, StringComparer.Ordinal);
        foreach (var item in list)
        {
            dict.Add(item.Code, item);
        }

        return new ReadOnlyDictionary<string, NetGsmErrorDefinition>(dict);
    }

    private static NetGsmErrorDefinition Def(
        string code,
        string name,
        string category,
        NetGsmErrorSeverity severity,
        int httpStatus,
        string msgTr,
        string msgEn,
        string tech,
        bool retryable,
        string retryCond,
        string dupRisk,
        string logLevel,
        string apiVersion = "N/A",
        string providerCode = "N/A",
        string endpoint = "N/A")
        => new(code, name, category, severity, httpStatus, msgTr, msgEn, tech, retryable, retryCond, dupRisk, logLevel, apiVersion, providerCode, endpoint);
}
