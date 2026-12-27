using System.Net;

namespace NetGSM.Sdk.Errors;

public static class ProviderErrorMapper
{
    public static NetGsmException Map(
        string service,
        string apiVersion,
        string endpoint,
        HttpStatusCode httpStatusCode,
        string? providerCode,
        string? providerMessage = null,
        string? providerRequestId = null,
        string? correlationId = null)
    {
        var svc = service.Trim().ToUpperInvariant();
        var ver = apiVersion.Trim().ToUpperInvariant();
        var code = providerCode?.Trim() ?? string.Empty;
        var msg = providerMessage?.Trim();

        if (svc == "AUTH" && ver == "V3")
        {
            if (code.Equals("invalid_refresh_token", StringComparison.OrdinalIgnoreCase))
            {
                return Create(NetGsmErrorCodes.AuthInvalidRefreshToken, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false);
            }

            return httpStatusCode switch
            {
                HttpStatusCode.Unauthorized => Create(NetGsmErrorCodes.AuthFailed, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false),
                HttpStatusCode.Forbidden => Create(NetGsmErrorCodes.AuthMissingScope, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false),
                HttpStatusCode.TooManyRequests => Create(NetGsmErrorCodes.HttpRateLimitExceeded, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: true),
                HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable => Create(NetGsmErrorCodes.AuthTokenRefreshFailed, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: true),
                HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity => Create(NetGsmErrorCodes.ValInvalidParameter, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false),
                _ => Create(NetGsmErrorCodes.AuthTokenRefreshFailed, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false)
            };
        }

        if (svc == "SMS" && ver == "V3")
        {
            if (code.Equals("REJECTED_HEADER", StringComparison.OrdinalIgnoreCase))
            {
                return Create(NetGsmErrorCodes.SmsInvalidSenderHeader, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false);
            }

            if (code.Equals("NO_DELIVERABLE_MESSAGES", StringComparison.OrdinalIgnoreCase))
            {
                return Create(NetGsmErrorCodes.SmsNoDeliverableMessages, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false);
            }

            if (code.Equals("INVALID_MESSAGE", StringComparison.OrdinalIgnoreCase) || code.Equals("MESSAGE_TOO_LONG", StringComparison.OrdinalIgnoreCase))
            {
                return Create(NetGsmErrorCodes.SmsInvalidMessage, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false);
            }

            if (code.Equals("INVALID_RECIPIENT", StringComparison.OrdinalIgnoreCase))
            {
                return Create(NetGsmErrorCodes.SmsInvalidRecipient, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false);
            }

            if (code.Equals("INSUFFICIENT_CREDIT", StringComparison.OrdinalIgnoreCase))
            {
                return Create(NetGsmErrorCodes.BalInsufficientBalance, HttpStatusCode.PaymentRequired, code, msg, providerRequestId, correlationId, retryable: false);
            }

            if (endpoint.Contains("webhooks/", StringComparison.OrdinalIgnoreCase) && httpStatusCode == HttpStatusCode.Conflict)
            {
                return Create(NetGsmErrorCodes.WebhookAlreadyExists, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false);
            }

            if (endpoint.Contains("cancel", StringComparison.OrdinalIgnoreCase) && httpStatusCode is HttpStatusCode.Conflict or HttpStatusCode.UnprocessableEntity)
            {
                return Create(NetGsmErrorCodes.SmsCannotCancel, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false);
            }

            return httpStatusCode switch
            {
                HttpStatusCode.Unauthorized => Create(NetGsmErrorCodes.AuthTokenExpired, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false),
                HttpStatusCode.Forbidden => Create(NetGsmErrorCodes.ProvServiceUnauthorized, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false),
                HttpStatusCode.NotFound => Create(NetGsmErrorCodes.SmsJobNotFound, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false),
                HttpStatusCode.TooManyRequests => Create(NetGsmErrorCodes.HttpRateLimitExceeded, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: true),
                HttpStatusCode.ServiceUnavailable => Create(NetGsmErrorCodes.ProvUnavailable, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: true),
                HttpStatusCode.BadRequest => Create(NetGsmErrorCodes.ValInvalidParameter, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false),
                HttpStatusCode.UnprocessableEntity => Create(NetGsmErrorCodes.SmsSendRejected, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false),
                _ => Create(NetGsmErrorCodes.ProvUnknownErrorCode, httpStatusCode, code, msg, providerRequestId, correlationId, retryable: false)
            };
        }

        if (svc == "SMS" && ver == "V2")
        {
            return code switch
            {
                "20" => Create(NetGsmErrorCodes.SmsInvalidMessage, HttpStatusCode.BadRequest, code, msg, providerRequestId, correlationId, false),
                "30" or "331" => Create(NetGsmErrorCodes.AuthFailed, HttpStatusCode.Unauthorized, code, msg, providerRequestId, correlationId, false),
                "40" => Create(NetGsmErrorCodes.SmsInvalidSenderHeader, HttpStatusCode.UnprocessableEntity, code, msg, providerRequestId, correlationId, false),
                "50" or "51" => Create(NetGsmErrorCodes.IysRecipientNotConsented, HttpStatusCode.UnprocessableEntity, code, msg, providerRequestId, correlationId, false),
                "60" => Create(NetGsmErrorCodes.SmsJobNotFound, HttpStatusCode.NotFound, code, msg, providerRequestId, correlationId, false),
                "70" => Create(NetGsmErrorCodes.ValInvalidParameter, HttpStatusCode.BadRequest, code, msg, providerRequestId, correlationId, false),
                "80" or "85" => Create(NetGsmErrorCodes.HttpRateLimitExceeded, HttpStatusCode.TooManyRequests, code, msg, providerRequestId, correlationId, false),
                _ => Create(NetGsmErrorCodes.ProvUnknownErrorCode, httpStatusCode, code, msg, providerRequestId, correlationId, false)
            };
        }

        if (svc == "IYS" && ver == "V1")
        {
            return code switch
            {
                "50" or "51" or "52" => Create(NetGsmErrorCodes.AuthFailed, HttpStatusCode.Unauthorized, code, msg, providerRequestId, correlationId, false),
                "53" => Create(NetGsmErrorCodes.AuthTokenExpired, HttpStatusCode.Unauthorized, code, msg, providerRequestId, correlationId, false),
                "60" or "61" => Create(NetGsmErrorCodes.ProvServiceUnauthorized, HttpStatusCode.Forbidden, code, msg, providerRequestId, correlationId, false),
                "63" => Create(NetGsmErrorCodes.IysModuleInactive, HttpStatusCode.Forbidden, code, msg, providerRequestId, correlationId, false),
                "70" => Create(NetGsmErrorCodes.IysSaveFailed, HttpStatusCode.UnprocessableEntity, code, msg, providerRequestId, correlationId, false),
                "81" => Create(NetGsmErrorCodes.IysConsentNotFound, HttpStatusCode.NotFound, code, msg, providerRequestId, correlationId, false),
                "112" => Create(NetGsmErrorCodes.IysDependencyError, (HttpStatusCode)424, code, msg, providerRequestId, correlationId, true),
                "120" => Create(NetGsmErrorCodes.ValInvalidParameter, HttpStatusCode.BadRequest, code, msg, providerRequestId, correlationId, false),
                "130" => Create(NetGsmErrorCodes.IysSaveFailed, HttpStatusCode.Conflict, code, msg, providerRequestId, correlationId, false),
                "141" => Create(NetGsmErrorCodes.IysDependencyError, HttpStatusCode.ServiceUnavailable, code, msg, providerRequestId, correlationId, true),
                _ => MapByHttpStatus(httpStatusCode, code, msg, providerRequestId, correlationId)
            };
        }

        if (svc == "WHATSAPP" && ver == "V1")
        {
            if (code.Equals("INSUFFICIENT_FUNDS", StringComparison.OrdinalIgnoreCase) || httpStatusCode == HttpStatusCode.PaymentRequired)
            {
                return msg is not null && msg.Contains("OTP Whatsapp Paketi", StringComparison.OrdinalIgnoreCase)
                    ? Create(NetGsmErrorCodes.ProvSubscriptionRequired, HttpStatusCode.PaymentRequired, code, msg, providerRequestId, correlationId, false)
                    : Create(NetGsmErrorCodes.BalInsufficientBalance, HttpStatusCode.PaymentRequired, code, msg, providerRequestId, correlationId, false);
            }

            if (code.Equals("BILLING_UNAVAILABLE", StringComparison.OrdinalIgnoreCase))
            {
                return Create(NetGsmErrorCodes.ProvUnavailable, HttpStatusCode.ServiceUnavailable, code, msg, providerRequestId, correlationId, true);
            }

            if (code.Equals("BILLING_NO_ACCOUNT", StringComparison.OrdinalIgnoreCase) || code.Equals("BILLING_REJECTED", StringComparison.OrdinalIgnoreCase))
            {
                return Create(NetGsmErrorCodes.BalInsufficientBalance, HttpStatusCode.UnprocessableEntity, code, msg, providerRequestId, correlationId, false);
            }

            return httpStatusCode switch
            {
                HttpStatusCode.RequestEntityTooLarge => Create(NetGsmErrorCodes.WaInvalidMediaFile, httpStatusCode, code, msg, providerRequestId, correlationId, false),
                HttpStatusCode.NotImplemented => Create(NetGsmErrorCodes.WaUnsupportedOperation, httpStatusCode, code, msg, providerRequestId, correlationId, false),
                HttpStatusCode.BadRequest when msg is not null && msg.Contains("Template", StringComparison.OrdinalIgnoreCase) =>
                    Create(NetGsmErrorCodes.WaInvalidTemplate, httpStatusCode, code, msg, providerRequestId, correlationId, false),
                HttpStatusCode.BadRequest => Create(NetGsmErrorCodes.WaPolicyViolation, httpStatusCode, code, msg, providerRequestId, correlationId, false),
                HttpStatusCode.Unauthorized => Create(NetGsmErrorCodes.AuthFailed, httpStatusCode, code, msg, providerRequestId, correlationId, false),
                HttpStatusCode.ServiceUnavailable => Create(NetGsmErrorCodes.ProvUnavailable, httpStatusCode, code, msg, providerRequestId, correlationId, true),
                _ => Create(NetGsmErrorCodes.WaSendFailed, httpStatusCode, code, msg, providerRequestId, correlationId, false)
            };
        }

        if (svc == "FAX" && ver == "V1")
        {
            return code switch
            {
                "10" => Create(NetGsmErrorCodes.FaxUploadFailed, HttpStatusCode.BadGateway, code, msg, providerRequestId, correlationId, true),
                "20" or "90" => Create(NetGsmErrorCodes.FaxInvalidFile, HttpStatusCode.BadRequest, code, msg, providerRequestId, correlationId, false),
                "30" => Create(NetGsmErrorCodes.AuthFailed, HttpStatusCode.Unauthorized, code, msg, providerRequestId, correlationId, false),
                "40" => Create(NetGsmErrorCodes.FileSizeExceeded, HttpStatusCode.RequestEntityTooLarge, code, msg, providerRequestId, correlationId, false),
                "50" or "100" => Create(NetGsmErrorCodes.ValInvalidParameter, HttpStatusCode.BadRequest, code, msg, providerRequestId, correlationId, false),
                "60" => Create(NetGsmErrorCodes.ValInvalidDate, HttpStatusCode.BadRequest, code, msg, providerRequestId, correlationId, false),
                "70" => Create(NetGsmErrorCodes.ValInvalidPhoneNumber, HttpStatusCode.BadRequest, code, msg, providerRequestId, correlationId, false),
                "80" => Create(NetGsmErrorCodes.BalInsufficientBalance, HttpStatusCode.PaymentRequired, code, msg, providerRequestId, correlationId, false),
                _ => Create(NetGsmErrorCodes.FaxSendFailed, httpStatusCode, code, msg, providerRequestId, correlationId, false)
            };
        }

        if (svc == "VOICE" && ver == "V1")
        {
            return code switch
            {
                "10" => Create(NetGsmErrorCodes.VoiceAudioUploadFailed, HttpStatusCode.BadGateway, code, msg, providerRequestId, correlationId, true),
                "20" or "40" => Create(NetGsmErrorCodes.VoiceInvalidAudioFile, HttpStatusCode.BadRequest, code, msg, providerRequestId, correlationId, false),
                "30" => Create(NetGsmErrorCodes.AuthFailed, HttpStatusCode.Unauthorized, code, msg, providerRequestId, correlationId, false),
                "60" => Create(NetGsmErrorCodes.CallRecordNotFound, HttpStatusCode.NotFound, code, msg, providerRequestId, correlationId, false),
                "70" => Create(NetGsmErrorCodes.ValInvalidParameter, HttpStatusCode.BadRequest, code, msg, providerRequestId, correlationId, false),
                _ => Create(NetGsmErrorCodes.VoiceStartFailed, httpStatusCode, code, msg, providerRequestId, correlationId, false)
            };
        }

        if (svc is "LANDLINE" or "NETSANTRAL" or "NETSIPP")
        {
            return code switch
            {
                "30" => Create(NetGsmErrorCodes.AuthFailed, HttpStatusCode.Unauthorized, code, msg, providerRequestId, correlationId, false),
                "60" => Create(NetGsmErrorCodes.CallRecordNotFound, HttpStatusCode.NotFound, code, msg, providerRequestId, correlationId, false),
                "70" => Create(NetGsmErrorCodes.CallInvalidExtension, HttpStatusCode.BadRequest, code, msg, providerRequestId, correlationId, false),
                _ => MapByHttpStatus(httpStatusCode, code, msg, providerRequestId, correlationId, fallbackCode: NetGsmErrorCodes.CallOperationFailed)
            };
        }

        return MapByHttpStatus(httpStatusCode, code, msg, providerRequestId, correlationId);
    }

    private static NetGsmException MapByHttpStatus(
        HttpStatusCode status,
        string code,
        string? message,
        string? providerRequestId,
        string? correlationId,
        string fallbackCode = NetGsmErrorCodes.ProvUnknownErrorCode)
        => status switch
        {
            HttpStatusCode.Unauthorized => Create(NetGsmErrorCodes.AuthFailed, status, code, message, providerRequestId, correlationId, false),
            HttpStatusCode.Forbidden => Create(NetGsmErrorCodes.ProvServiceUnauthorized, status, code, message, providerRequestId, correlationId, false),
            HttpStatusCode.NotFound => Create(NetGsmErrorCodes.CallRecordNotFound, status, code, message, providerRequestId, correlationId, false),
            HttpStatusCode.TooManyRequests => Create(NetGsmErrorCodes.HttpRateLimitExceeded, status, code, message, providerRequestId, correlationId, true),
            HttpStatusCode.ServiceUnavailable => Create(NetGsmErrorCodes.ProvUnavailable, status, code, message, providerRequestId, correlationId, true),
            HttpStatusCode.BadRequest => Create(NetGsmErrorCodes.ValInvalidParameter, status, code, message, providerRequestId, correlationId, false),
            _ => Create(fallbackCode, status, code, message, providerRequestId, correlationId, false)
        };

    private static NetGsmException Create(
        string ngsdkCode,
        HttpStatusCode httpStatus,
        string? providerCode,
        string? providerMessage,
        string? providerRequestId,
        string? correlationId,
        bool retryable)
        => new(
            errorCode: ngsdkCode,
            detailMessage: string.IsNullOrWhiteSpace(providerMessage) ? null : providerMessage,
            providerCode: string.IsNullOrWhiteSpace(providerCode) ? null : providerCode,
            providerRequestId: providerRequestId,
            correlationId: correlationId,
            httpStatusOverride: httpStatus,
            retryableOverride: retryable);
}
