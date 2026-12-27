using NetGSM.Panel.Security;
using NetGSM.Sdk.Errors;

namespace NetGSM.Panel.Configuration;

public static class PanelConfigurationValidator
{
    public static void ValidateStartup(IHostEnvironment environment, PanelSecurityOptions options)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(options);

        if (environment.IsProduction())
        {
            if (string.IsNullOrWhiteSpace(options.JwtSigningKey) || options.JwtSigningKey.Length < 32)
            {
                throw new NetGsmException(
                    NetGsmErrorCodes.CfgMissing,
                    "PanelSecurity:JwtSigningKey (>=32 chars) must be explicitly configured in Production.");
            }
        }
    }
}
