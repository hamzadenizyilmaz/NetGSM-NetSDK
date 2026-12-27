using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace NetGSM.Sdk.Http;

public static class NetGsmTelemetry
{
    public const string SourceName = "NetGSM.NetSDK";

    public static readonly string Version = typeof(NetGsmTelemetry).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    public static readonly ActivitySource ActivitySource = new(SourceName, Version);

    public static readonly Meter Meter = new(SourceName, Version);

    public static readonly Counter<long> RequestCounter = Meter.CreateCounter<long>(
        "netgsm.sdk.requests.total",
        unit: "{request}",
        description: "Total number of HTTP requests sent to NetGSM APIs.");

    public static readonly Counter<long> ErrorCounter = Meter.CreateCounter<long>(
        "netgsm.sdk.errors.total",
        unit: "{error}",
        description: "Total number of failed NetGSM SDK operations.");

    public static readonly Counter<long> RetryCounter = Meter.CreateCounter<long>(
        "netgsm.sdk.retries.total",
        unit: "{retry}",
        description: "Total number of safe HTTP retries executed.");

    public static readonly Counter<long> TokenRefreshCounter = Meter.CreateCounter<long>(
        "netgsm.sdk.token_refreshes.total",
        unit: "{refresh}",
        description: "Total number of coordinated NetGSM Auth v3 token refreshes.");

    public static readonly Counter<long> RateLimitCounter = Meter.CreateCounter<long>(
        "netgsm.sdk.rate_limits.total",
        unit: "{event}",
        description: "Total number of local or upstream rate-limit rejections.");

    public static readonly Histogram<double> RequestDurationMs = Meter.CreateHistogram<double>(
        "netgsm.sdk.request.duration",
        unit: "ms",
        description: "Upstream NetGSM API request duration in milliseconds.");
}

public sealed class NetGsmCircuitBreaker
{
    private readonly int _failureThreshold;
    private readonly TimeSpan _breakDuration;
    private readonly object _sync = new();
    private int _consecutiveFailures;
    private DateTimeOffset? _openedUntilUtc;

    public NetGsmCircuitBreaker(int failureThreshold, TimeSpan breakDuration)
    {
        _failureThreshold = Math.Max(1, failureThreshold);
        _breakDuration = breakDuration > TimeSpan.Zero ? breakDuration : TimeSpan.FromSeconds(30);
    }

    public bool IsOpen
    {
        get
        {
            lock (_sync)
            {
                if (_openedUntilUtc is null)
                {
                    return false;
                }

                if (DateTimeOffset.UtcNow >= _openedUntilUtc.Value)
                {
                    _openedUntilUtc = null;
                    return false;
                }

                return true;
            }
        }
    }

    public void RecordSuccess()
    {
        lock (_sync)
        {
            _consecutiveFailures = 0;
            _openedUntilUtc = null;
        }
    }

    public void RecordFailure()
    {
        lock (_sync)
        {
            _consecutiveFailures++;
            if (_consecutiveFailures >= _failureThreshold)
            {
                _openedUntilUtc = DateTimeOffset.UtcNow.Add(_breakDuration);
            }
        }
    }
}
