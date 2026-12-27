using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using NetGSM.Panel.Data;
using NetGSM.Sdk.Errors;

namespace NetGSM.Panel.Security;

public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
        headers["Content-Security-Policy"] =
            "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com https://cdnjs.cloudflare.com; img-src 'self' data:; font-src 'self' https://fonts.gstatic.com https://cdnjs.cloudflare.com; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
        return next(context);
    }
}

public sealed class CsrfProtectionMiddleware(RequestDelegate next)
{
    private static readonly HashSet<string> SafeMethods = new(StringComparer.OrdinalIgnoreCase) { "GET", "HEAD", "OPTIONS" };

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        if (!SafeMethods.Contains(context.Request.Method) &&
            path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) &&
            !path.StartsWith("/api/webhooks/inbound/", StringComparison.OrdinalIgnoreCase))
        {
            var hasOrigin = context.Request.Headers.ContainsKey("Origin");
            var hasCookie = context.Request.Headers.ContainsKey("Cookie");
            if (hasOrigin || hasCookie)
            {
                var xrw = context.Request.Headers["X-Requested-With"].ToString();
                if (!string.Equals(xrw, "NetGSM-Panel", StringComparison.Ordinal))
                {
                    throw new NetGsmException(NetGsmErrorCodes.SecCsrfFailed, "Missing or invalid anti-CSRF X-Requested-With header.");
                }
            }
        }

        await next(context);
    }
}

public sealed class GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers["X-Correlation-Id"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            correlationId = Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
        }

        context.Items["CorrelationId"] = correlationId;
        context.Response.Headers["X-Correlation-Id"] = correlationId;

        try
        {
            await next(context);
        }
        catch (NetGsmException ex)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning("Handled NetGsmException {Code} (correlationId={CorrelationId}): {Message}", ex.ErrorCode, correlationId, ex.Message);
            }

            await WriteErrorAsync(context, ex.HttpStatusCode, ex.ToErrorResponse());
        }
        catch (DataConflictException ex)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(ex, "Database concurrency conflict (correlationId={CorrelationId})", correlationId);
            }

            var mapped = new NetGsmException(NetGsmErrorCodes.DbConcurrencyConflict, correlationId: correlationId);
            await WriteErrorAsync(context, mapped.HttpStatusCode, mapped.ToErrorResponse());
        }
        catch (DataWriteException ex)
        {
            if (logger.IsEnabled(LogLevel.Error))
            {
                logger.LogError(ex, "Database update failure (correlationId={CorrelationId})", correlationId);
            }

            var code = ex switch
            {
                { IsDuplicate: true } => NetGsmErrorCodes.DbIntegrityViolation,
                { IsTooLong: true } => NetGsmErrorCodes.ValMaxLengthExceeded,
                _ => NetGsmErrorCodes.DbSaveFailed
            };
            var mapped = new NetGsmException(code, correlationId: correlationId);
            await WriteErrorAsync(context, mapped.HttpStatusCode, mapped.ToErrorResponse());
        }
        catch (SqlException ex) when (!context.RequestAborted.IsCancellationRequested)
        {
            if (logger.IsEnabled(LogLevel.Error))
            {
                logger.LogError(ex, "SQL Server request failed (correlationId={CorrelationId})", correlationId);
            }

            var mapped = new NetGsmException(NetGsmErrorCodes.DbConnectionError, correlationId: correlationId);
            await WriteErrorAsync(context, mapped.HttpStatusCode, mapped.ToErrorResponse());
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            var mapped = new NetGsmException(NetGsmErrorCodes.SysOperationCancelled, correlationId: correlationId);
            await WriteErrorAsync(context, (HttpStatusCode)499, mapped.ToErrorResponse());
        }
        catch (Exception ex)
        {
            if (logger.IsEnabled(LogLevel.Error))
            {
                logger.LogError(ex, "Unhandled exception (correlationId={CorrelationId})", correlationId);
            }

            var mapped = new NetGsmException(NetGsmErrorCodes.SysUnexpected, correlationId: correlationId);
            await WriteErrorAsync(context, HttpStatusCode.InternalServerError, mapped.ToErrorResponse());
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, HttpStatusCode statusCode, NetGsmErrorResponse payload)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOpts));
    }
}
