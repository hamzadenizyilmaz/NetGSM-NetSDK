using NetGSM.Panel.Data;
using NetGSM.Panel.DTOs;

namespace NetGSM.Panel.Monitoring;

public static class PanelHealthMonitor
{
    public static HealthStatusDto Liveness() => new("Live", null, DateTimeOffset.UtcNow);

    public static async Task<(bool Ready, HealthStatusDto Payload)> ReadinessAsync(PanelDatabase db, CancellationToken ct)
    {
        var canConnect = await db.CanConnectAsync(ct);
        return (canConnect, new HealthStatusDto(canConnect ? "Ready" : "Unhealthy", canConnect ? "Connected" : "Disconnected", DateTimeOffset.UtcNow));
    }
}
