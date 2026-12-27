using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using NetGSM.Sdk.Auth;
using NetGSM.Sdk.Balance;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Fax;
using NetGSM.Sdk.Http;
using NetGSM.Sdk.Iys;
using NetGSM.Sdk.Landline;
using NetGSM.Sdk.Netsantral;
using NetGSM.Sdk.Otp;
using NetGSM.Sdk.Sms;
using NetGSM.Sdk.VoiceMessage;
using NetGSM.Sdk.Webhooks;
using NetGSM.Sdk.WhatsApp;

namespace NetGSM.Sdk.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddNetGsmSdk(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = NetGsmOptions.SectionName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<NetGsmOptions>()
            .Bind(configuration.GetSection(sectionName))
            .ValidateOnStart();

        return RegisterCoreServices(services);
    }

    public static IServiceCollection AddNetGsmSdk(
        this IServiceCollection services,
        Action<NetGsmOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.AddOptions<NetGsmOptions>()
            .Configure(configure)
            .ValidateOnStart();

        return RegisterCoreServices(services);
    }

    private static IServiceCollection RegisterCoreServices(IServiceCollection services)
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<NetGsmOptions>, NetGsmOptionsValidator>());

        services.AddHttpClient(NetGsmHttpExecutor.HttpClientName, client =>
        {
            client.Timeout = Timeout.InfiniteTimeSpan;
            client.DefaultRequestHeaders.UserAgent.ParseAdd($"NetGSM-NetSDK/{NetGsmTelemetry.Version} (.NET)");
        })
        .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(1),
            MaxConnectionsPerServer = 64,
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
        });

        services.TryAddSingleton<ITokenStore, InMemoryTokenStore>();
        services.TryAddSingleton<NetGsmHttpExecutor>();
        services.TryAddSingleton<IAuthenticationClient, AuthenticationClient>();
        services.TryAddSingleton<ISmsClient, SmsClient>();
        services.TryAddSingleton<IOtpClient, OtpClient>();
        services.TryAddSingleton<IBalanceClient, BalanceClient>();
        services.TryAddSingleton<IWebhookClient, WebhookClient>();
        services.TryAddSingleton<IIysClient, IysClient>();
        services.TryAddSingleton<IWhatsAppClient, WhatsAppClient>();
        services.TryAddSingleton<IVoiceMessageClient, VoiceMessageClient>();
        services.TryAddSingleton<IFaxClient, FaxClient>();
        services.TryAddSingleton<ILandlineClient, LandlineClient>();
        services.TryAddSingleton<INetsantralClient, NetsantralClient>();
        services.TryAddSingleton<INetGsmClient, NetGsmClient>();

        return services;
    }
}
