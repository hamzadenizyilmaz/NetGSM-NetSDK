using System.Net;
using NetGSM.Panel.BackgroundJobs;
using NetGSM.Panel.Common;
using NetGSM.Panel.Data;
using NetGSM.Panel.Security;
using NetGSM.Panel.Services;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Http;

namespace NetGSM.Panel.Extensions;

public static class PanelServiceExtensions
{
    public static IServiceCollection AddPanelCoreServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<PanelSecurityOptions>(configuration.GetSection(PanelSecurityOptions.SectionName));

        services.AddDataProtection();
        services.AddSingleton<SecretProtector>();

        var dbConn = configuration.GetConnectionString("PanelDb");
        if (string.IsNullOrWhiteSpace(dbConn))
        {
            throw new NetGsmException(NetGsmErrorCodes.CfgMissing, "ConnectionStrings:PanelDb must point to a SQL Server database.");
        }

        services.AddSingleton(new PanelDatabase(dbConn));

        services.AddHttpClient(NetGsmHttpExecutor.HttpClientName, client =>
        {
            client.Timeout = Timeout.InfiniteTimeSpan;
            client.DefaultRequestHeaders.UserAgent.ParseAdd($"NetGSM-Net/{PanelConstants.ApplicationVersion} (.NET)");
        })
        .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
        });

        services.AddSingleton<NetGsmAccountClientFactory>();
        services.AddScoped<DbInitializer>();
        services.AddScoped<BackupService>();
        services.AddScoped<AuditService>();
        services.AddScoped<PaidOperationGuardrailService>();
        services.AddScoped<OperationOrchestrator>();
        services.AddScoped<WebhookProcessor>();
        services.AddScoped<DashboardMetricsService>();
        services.AddHostedService<DataRetentionBackgroundService>();

        return services;
    }
}
