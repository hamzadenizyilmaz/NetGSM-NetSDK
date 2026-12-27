using NetGSM.Sdk.Http;

namespace NetGSM.Panel.Common;

public static class PanelConstants
{
    public const string ApplicationName = "NetGSM-Net";
    public static string ApplicationVersion => NetGsmTelemetry.Version;
    public const string CsrfHeaderName = "X-Requested-With";
    public const string CsrfHeaderValue = "NetGSM-Panel";
    public const string CorrelationHeaderName = "X-Correlation-Id";
}
