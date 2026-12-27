using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Errors;

namespace NetGSM.Sdk.Http;

public enum EndpointSafetyClass
{
    SafeRead = 0,

    IdempotentWrite = 1,

    NonIdempotentPaid = 2
}

public sealed class NetGsmHttpExecutor : IDisposable
{
    public const string HttpClientName = "NetGSM.Sdk.HttpClient";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly NetGsmOptions _options;
    private readonly ILogger<NetGsmHttpExecutor> _logger;
    private readonly NetGsmCircuitBreaker _circuitBreaker;
    private readonly TokenBucketRateLimiter _rateLimiter;
    private readonly JsonSerializerOptions _jsonOptions;

    public JsonSerializerOptions JsonOptions => _jsonOptions;

    public NetGsmHttpExecutor(
        IHttpClientFactory httpClientFactory,
        IOptions<NetGsmOptions> options,
        ILogger<NetGsmHttpExecutor> logger)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _options = (options ?? throw new ArgumentNullException(nameof(options))).Value;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        var res = _options.Resilience;
        _circuitBreaker = new NetGsmCircuitBreaker(res.CircuitBreakerFailureThreshold, res.CircuitBreakerBreakDuration);
        _rateLimiter = new TokenBucketRateLimiter(new TokenBucketRateLimiterOptions
        {
            TokenLimit = Math.Max(1, res.MaxRequestsPerMinute),
            TokensPerPeriod = Math.Max(1, res.MaxRequestsPerMinute),
            ReplenishmentPeriod = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });

        _jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };
        _jsonOptions.Converters.Add(new FlexibleDecimalJsonConverter());
    }

    public void EnsureProductionOperationAllowed(EndpointSafetyClass safetyClass)
    {
        if (safetyClass == EndpointSafetyClass.NonIdempotentPaid &&
            _options.Environment == NetGsmEnvironment.Production &&
            !_options.AllowProductionOperations)
        {
            throw new NetGsmException(
                NetGsmErrorCodes.CfgProductionBlocked,
                "Production paid operations are blocked because NetGsmOptions.AllowProductionOperations is false.");
        }
    }

    public async Task<NetGsmRawResponse> ExecuteAsync(
        Func<CancellationToken, Task<HttpRequestMessage>> requestFactory,
        string service,
        string apiVersion,
        string endpointName,
        EndpointSafetyClass safetyClass,
        Func<CancellationToken, Task<string>>? bearerTokenProvider = null,
        Func<string, CancellationToken, Task<string>>? refreshBearerTokenOnUnauthorized = null,
        CancellationToken cancellationToken = default)
    {
        EnsureProductionOperationAllowed(safetyClass);

        var correlationId = Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
        var maxAttempts = safetyClass == EndpointSafetyClass.NonIdempotentPaid
            ? Math.Min(2, _options.Resilience.MaxRetries + 1)
            : _options.Resilience.MaxRetries + 1;

        var tokenRefreshAttempted = false;
        var sw = Stopwatch.StartNew();

        using var activity = NetGsmTelemetry.ActivitySource.StartActivity($"NetGSM.{service}.{endpointName}", ActivityKind.Client);
        activity?.SetTag("netgsm.service", service);
        activity?.SetTag("netgsm.api_version", apiVersion);
        activity?.SetTag("netgsm.endpoint", endpointName);
        activity?.SetTag("netgsm.environment", _options.Environment.ToString());
        activity?.SetTag("netgsm.correlation_id", correlationId);

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            if (_circuitBreaker.IsOpen)
            {
                NetGsmTelemetry.ErrorCounter.Add(1, new KeyValuePair<string, object?>("code", NetGsmErrorCodes.HttpCircuitBreakerOpen));
                throw new NetGsmException(NetGsmErrorCodes.HttpCircuitBreakerOpen, correlationId: correlationId);
            }

            using var lease = _rateLimiter.AttemptAcquire(1);
            if (!lease.IsAcquired)
            {
                NetGsmTelemetry.RateLimitCounter.Add(1, new KeyValuePair<string, object?>("source", "local"));
                throw new NetGsmException(NetGsmErrorCodes.HttpRateLimitExceeded, "Local SDK rate limiter rejected request.", correlationId: correlationId);
            }

            string? usedBearerToken = null;
            using var request = await requestFactory(cancellationToken);
            if (bearerTokenProvider is not null)
            {
                usedBearerToken = await bearerTokenProvider(cancellationToken);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", usedBearerToken);
            }

            request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(_options.Resilience.RequestTimeout);

            var client = _httpClientFactory.CreateClient(HttpClientName);
            NetGsmTelemetry.RequestCounter.Add(1,
                new KeyValuePair<string, object?>("service", service),
                new KeyValuePair<string, object?>("endpoint", endpointName));

            HttpResponseMessage? response = null;
            try
            {
                response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token);

                if (response.StatusCode == HttpStatusCode.Unauthorized &&
                    !tokenRefreshAttempted &&
                    refreshBearerTokenOnUnauthorized is not null &&
                    usedBearerToken is not null)
                {
                    tokenRefreshAttempted = true;
                    response.Dispose();
                    response = null;
                    await refreshBearerTokenOnUnauthorized(usedBearerToken, cancellationToken);
                    attempt--;
                    continue;
                }

                var rawBody = await ReadBoundedBodyAsync(response, correlationId, timeoutCts.Token);
                var providerRequestId = ExtractHeader(response, "X-Thread-Id") ?? ExtractHeader(response, "X-Request-Id");
                var contentType = response.Content.Headers.ContentType?.MediaType;

                if (response.IsSuccessStatusCode)
                {
                    _circuitBreaker.RecordSuccess();
                    NetGsmTelemetry.RequestDurationMs.Record(sw.Elapsed.TotalMilliseconds,
                        new KeyValuePair<string, object?>("service", service),
                        new KeyValuePair<string, object?>("status", (int)response.StatusCode));

                    return new NetGsmRawResponse(
                        response.StatusCode,
                        rawBody,
                        contentType,
                        providerRequestId,
                        correlationId);
                }

                var isRetryableStatus = response.StatusCode switch
                {
                    HttpStatusCode.TooManyRequests => true,
                    HttpStatusCode.ServiceUnavailable => true,
                    HttpStatusCode.BadGateway or HttpStatusCode.GatewayTimeout => safetyClass != EndpointSafetyClass.NonIdempotentPaid,
                    HttpStatusCode.InternalServerError => safetyClass == EndpointSafetyClass.SafeRead,
                    _ => false
                };

                if (response.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    NetGsmTelemetry.RateLimitCounter.Add(1, new KeyValuePair<string, object?>("source", "upstream"));
                }

                if ((int)response.StatusCode >= 500)
                {
                    _circuitBreaker.RecordFailure();
                }

                if (isRetryableStatus && attempt < maxAttempts)
                {
                    var delay = ComputeRetryDelay(attempt, response.Headers.RetryAfter);
                    NetGsmTelemetry.RetryCounter.Add(1, new KeyValuePair<string, object?>("service", service));
                    if (_logger.IsEnabled(LogLevel.Warning))
                    {
                        _logger.LogWarning(
                            "NetGSM transient status {StatusCode} on {Service}/{Endpoint} (attempt {Attempt}/{MaxAttempts}, correlationId={CorrelationId}). Waiting {DelayMs}ms.",
                            (int)response.StatusCode, service, endpointName, attempt, maxAttempts, correlationId, (int)delay.TotalMilliseconds);
                    }
                    response.Dispose();
                    response = null;
                    await Task.Delay(delay, cancellationToken);
                    continue;
                }

                if (contentType is not null && contentType.Contains("text/html", StringComparison.OrdinalIgnoreCase))
                {
                    throw new NetGsmException(
                        NetGsmErrorCodes.HttpUnexpectedContentType,
                        $"Upstream returned unexpected HTML response with HTTP {(int)response.StatusCode}.",
                        providerRequestId: providerRequestId,
                        correlationId: correlationId,
                        httpStatusOverride: response.StatusCode);
                }

                var (provCode, provMsg) = TryExtractProviderError(rawBody);
                var mapped = ProviderErrorMapper.Map(
                    service, apiVersion, endpointName, response.StatusCode, provCode, provMsg, providerRequestId, correlationId);
                NetGsmTelemetry.ErrorCounter.Add(1, new KeyValuePair<string, object?>("code", mapped.ErrorCode));
                throw mapped;
            }
            catch (NetGsmException)
            {
                throw;
            }
            catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
            {
                throw new NetGsmException(NetGsmErrorCodes.SysOperationCancelled, "Request was cancelled by caller.", correlationId: correlationId, innerException: ex);
            }
            catch (OperationCanceledException ex)
            {
                _circuitBreaker.RecordFailure();
                if (safetyClass == EndpointSafetyClass.NonIdempotentPaid)
                {
                    NetGsmTelemetry.ErrorCounter.Add(1, new KeyValuePair<string, object?>("code", NetGsmErrorCodes.ProvUnconfirmedOutcome));
                    throw new NetGsmException(
                        NetGsmErrorCodes.ProvUnconfirmedOutcome,
                        $"Paid operation {service}/{endpointName} timed out after request dispatch. Outcome is unknown; reconcile before retrying.",
                        correlationId: correlationId,
                        innerException: ex);
                }

                if (attempt < maxAttempts)
                {
                    var delay = ComputeRetryDelay(attempt, null);
                    NetGsmTelemetry.RetryCounter.Add(1, new KeyValuePair<string, object?>("service", service));
                    await Task.Delay(delay, cancellationToken);
                    continue;
                }

                throw new NetGsmException(NetGsmErrorCodes.HttpTimeout, $"Request to {service}/{endpointName} timed out.", correlationId: correlationId, innerException: ex);
            }
            catch (HttpRequestException ex)
            {
                _circuitBreaker.RecordFailure();

                if (IsTlsFailure(ex))
                {
                    throw new NetGsmException(NetGsmErrorCodes.HttpTlsError, "TLS certificate validation failed.", correlationId: correlationId, innerException: ex);
                }

                var isDns = IsDnsFailure(ex);
                if (isDns && attempt < maxAttempts)
                {
                    var delay = ComputeRetryDelay(attempt, null);
                    NetGsmTelemetry.RetryCounter.Add(1, new KeyValuePair<string, object?>("service", service));
                    await Task.Delay(delay, cancellationToken);
                    continue;
                }

                if (isDns)
                {
                    throw new NetGsmException(NetGsmErrorCodes.HttpDnsError, "DNS resolution failed for NetGSM host.", correlationId: correlationId, innerException: ex);
                }

                if (safetyClass == EndpointSafetyClass.NonIdempotentPaid)
                {
                    throw new NetGsmException(
                        NetGsmErrorCodes.ProvUnconfirmedOutcome,
                        $"Connection interrupted during paid operation {service}/{endpointName}. Outcome is unknown; reconcile before retrying.",
                        correlationId: correlationId,
                        innerException: ex);
                }

                if (attempt < maxAttempts)
                {
                    var delay = ComputeRetryDelay(attempt, null);
                    NetGsmTelemetry.RetryCounter.Add(1, new KeyValuePair<string, object?>("service", service));
                    await Task.Delay(delay, cancellationToken);
                    continue;
                }

                throw new NetGsmException(NetGsmErrorCodes.HttpConnectionError, $"HTTP connection failed for {service}/{endpointName}.", correlationId: correlationId, innerException: ex);
            }
            finally
            {
                response?.Dispose();
            }
        }

        throw new NetGsmException(NetGsmErrorCodes.JobRetryLimitExceeded, $"Retry limit exceeded for {service}/{endpointName}.", correlationId: correlationId);
    }

    public T DeserializeJson<T>(NetGsmRawResponse rawResponse)
    {
        if (string.IsNullOrWhiteSpace(rawResponse.Body))
        {
            throw new NetGsmException(
                NetGsmErrorCodes.HttpInvalidResponse,
                "Received empty response body where JSON was expected.",
                providerRequestId: rawResponse.ProviderRequestId,
                correlationId: rawResponse.CorrelationId);
        }

        try
        {
            var result = JsonSerializer.Deserialize<T>(rawResponse.Body, _jsonOptions);
            if (result is null)
            {
                throw new NetGsmException(
                    NetGsmErrorCodes.SerJsonDeserializeError,
                    "Deserialized JSON payload was null.",
                    providerRequestId: rawResponse.ProviderRequestId,
                    correlationId: rawResponse.CorrelationId);
            }

            return result;
        }
        catch (JsonException ex)
        {
            throw new NetGsmException(
                NetGsmErrorCodes.SerJsonDeserializeError,
                "Failed to deserialize JSON response from NetGSM.",
                providerRequestId: rawResponse.ProviderRequestId,
                correlationId: rawResponse.CorrelationId,
                innerException: ex);
        }
    }

    public StringContent CreateJsonContent<T>(T payload)
    {
        try
        {
            var json = JsonSerializer.Serialize(payload, _jsonOptions);
            return new StringContent(json, Encoding.UTF8, "application/json");
        }
        catch (Exception ex) when (ex is not NetGsmException)
        {
            throw new NetGsmException(NetGsmErrorCodes.SerJsonSerializeError, "Failed to serialize request payload to JSON.", innerException: ex);
        }
    }

    private async Task<string> ReadBoundedBodyAsync(HttpResponseMessage response, string correlationId, CancellationToken cancellationToken)
    {
        var maxBytes = _options.Resilience.MaxResponseBodyBytes;
        if (response.Content.Headers.ContentLength.HasValue && response.Content.Headers.ContentLength.Value > maxBytes)
        {
            throw new NetGsmException(NetGsmErrorCodes.HttpInvalidResponse, $"Response body exceeds maximum allowed size ({maxBytes} bytes).", correlationId: correlationId);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var ms = new MemoryStream();
        var buffer = new byte[8192];
        long totalRead = 0;
        int bytesRead;
        while ((bytesRead = await stream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            totalRead += bytesRead;
            if (totalRead > maxBytes)
            {
                throw new NetGsmException(NetGsmErrorCodes.HttpInvalidResponse, $"Streamed response exceeded maximum allowed size ({maxBytes} bytes).", correlationId: correlationId);
            }

            ms.Write(buffer, 0, bytesRead);
        }

        return Encoding.UTF8.GetString(ms.ToArray());
    }

    private TimeSpan ComputeRetryDelay(int attempt, RetryConditionHeaderValue? retryAfter)
    {
        if (retryAfter is not null)
        {
            if (retryAfter.Delta.HasValue && retryAfter.Delta.Value > TimeSpan.Zero)
            {
                return retryAfter.Delta.Value > _options.Resilience.MaxRetryDelay
                    ? _options.Resilience.MaxRetryDelay
                    : retryAfter.Delta.Value;
            }

            if (retryAfter.Date.HasValue)
            {
                var delta = retryAfter.Date.Value - DateTimeOffset.UtcNow;
                if (delta > TimeSpan.Zero)
                {
                    return delta > _options.Resilience.MaxRetryDelay ? _options.Resilience.MaxRetryDelay : delta;
                }
            }
        }

        var expMs = _options.Resilience.BaseRetryDelay.TotalMilliseconds * Math.Pow(2, attempt - 1);
        var jitter = Random.Shared.NextDouble() * 0.25 * expMs;
        var totalMs = Math.Min(_options.Resilience.MaxRetryDelay.TotalMilliseconds, expMs + jitter);
        return TimeSpan.FromMilliseconds(totalMs);
    }

    private static (string? Code, string? Message) TryExtractProviderError(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return (null, null);
        }

        var trimmed = body.Trim();
        if (trimmed.StartsWith('{'))
        {
            try
            {
                using var doc = JsonDocument.Parse(trimmed);
                var root = doc.RootElement;
                string? code = null;
                string? message = null;

                if (root.TryGetProperty("error", out var errEl))
                {
                    if (errEl.ValueKind == JsonValueKind.String)
                    {
                        code = errEl.GetString();
                    }
                    else if (errEl.ValueKind == JsonValueKind.Object)
                    {
                        if (errEl.TryGetProperty("code", out var ec))
                        {
                            code = ec.ToString();
                        }

                        if (errEl.TryGetProperty("message", out var em))
                        {
                            message = em.GetString();
                        }
                    }
                }

                if (code is null && root.TryGetProperty("code", out var cEl))
                {
                    code = cEl.ToString();
                }

                if (code is null && root.TryGetProperty("errorCode", out var ecEl))
                {
                    code = ecEl.ToString();
                }

                if (message is null && root.TryGetProperty("message", out var mEl))
                {
                    message = mEl.GetString();
                }

                if (message is null && root.TryGetProperty("error_description", out var edEl))
                {
                    message = edEl.GetString();
                }

                if (message is null && root.TryGetProperty("description", out var dEl))
                {
                    message = dEl.GetString();
                }

                return (code, message);
            }
            catch (JsonException)
            {
                return (null, MaskingHelper.SanitizeForLog(trimmed, 120));
            }
        }

        var firstToken = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return (firstToken, MaskingHelper.SanitizeForLog(trimmed, 120));
    }

    private static string? ExtractHeader(HttpResponseMessage response, string headerName)
        => response.Headers.TryGetValues(headerName, out var values) ? values.FirstOrDefault() : null;

    private static bool IsDnsFailure(HttpRequestException ex)
        => ex.InnerException is SocketException se &&
           se.SocketErrorCode is SocketError.HostNotFound or SocketError.NoData or SocketError.TryAgain;

    private static bool IsTlsFailure(HttpRequestException ex)
        => ex.InnerException is System.Security.Authentication.AuthenticationException ||
           ex.Message.Contains("SSL", StringComparison.OrdinalIgnoreCase) ||
           ex.Message.Contains("TLS", StringComparison.OrdinalIgnoreCase);

    public void Dispose() => _rateLimiter.Dispose();
}

public sealed record NetGsmRawResponse(
    HttpStatusCode StatusCode,
    string Body,
    string? ContentType,
    string? ProviderRequestId,
    string CorrelationId);
