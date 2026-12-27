using NetGSM.Panel.Data;

namespace NetGSM.Panel.BackgroundJobs;

public sealed class DataRetentionBackgroundService : BackgroundService
{
    private readonly PanelDatabase _database;
    private readonly ILogger<DataRetentionBackgroundService> _logger;

    public DataRetentionBackgroundService(
        PanelDatabase database,
        ILogger<DataRetentionBackgroundService> logger)
    {
        _database = database;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(6));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunCleanupCycleAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Veri saklama temizlik döngüsü başarısız oldu.");
            }

            if (!await timer.WaitForNextTickAsync(stoppingToken))
            {
                break;
            }
        }
    }

    internal async Task RunCleanupCycleAsync(CancellationToken ct)
    {
        var setting = await _database.SystemSettings.FindAsync("DataRetentionDays", ct);
        var retentionDays = int.TryParse(setting?.Value, out var parsed) && parsed >= 30
            ? parsed
            : 180;

        var cutoff = DateTimeOffset.UtcNow.AddDays(-retentionDays);

        var removed = await _database.WebhookEvents.DeleteAsync(
            SqlFilter.Where("ReceivedAtUtc < @cutoff AND Status = 'Processed'", ("@cutoff", cutoff)), ct);
        if (removed > 0)
        {
            _logger.LogInformation("Saklama politikası gereği {Count} işlenmiş webhook kaydı temizlendi (>{Days} gün).", removed, retentionDays);
        }
    }
}
