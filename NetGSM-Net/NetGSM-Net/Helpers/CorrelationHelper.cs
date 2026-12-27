using System.Diagnostics;
using NetGSM.Panel.Common;

namespace NetGSM.Panel.Helpers;

public static class CorrelationHelper
{
    public static string Resolve(HttpContext context)
    {
        if (context.Items.TryGetValue("CorrelationId", out var existing) && existing is string s && !string.IsNullOrWhiteSpace(s))
        {
            return s;
        }

        var fromHeader = context.Request.Headers[PanelConstants.CorrelationHeaderName].FirstOrDefault();
        return !string.IsNullOrWhiteSpace(fromHeader)
            ? fromHeader
            : Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
    }
}
