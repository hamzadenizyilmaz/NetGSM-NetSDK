using NetGSM.Sdk.Auth;
using NetGSM.Sdk.Balance;
using NetGSM.Sdk.Fax;
using NetGSM.Sdk.Iys;
using NetGSM.Sdk.Landline;
using NetGSM.Sdk.Netsantral;
using NetGSM.Sdk.Otp;
using NetGSM.Sdk.Sms;
using NetGSM.Sdk.VoiceMessage;
using NetGSM.Sdk.Webhooks;
using NetGSM.Sdk.WhatsApp;

namespace NetGSM.Sdk;

public interface INetGsmClient
{
    IAuthenticationClient Auth { get; }

    ISmsClient Sms { get; }

    IOtpClient Otp { get; }

    IBalanceClient Balance { get; }

    IWebhookClient Webhooks { get; }

    IIysClient Iys { get; }

    IWhatsAppClient WhatsApp { get; }

    IVoiceMessageClient VoiceMessage { get; }

    IFaxClient Fax { get; }

    ILandlineClient Landline { get; }

    INetsantralClient Netsantral { get; }
}

public sealed class NetGsmClient : INetGsmClient
{
    public NetGsmClient(
        IAuthenticationClient auth,
        ISmsClient sms,
        IOtpClient otp,
        IBalanceClient balance,
        IWebhookClient webhooks,
        IIysClient iys,
        IWhatsAppClient whatsApp,
        IVoiceMessageClient voiceMessage,
        IFaxClient fax,
        ILandlineClient landline,
        INetsantralClient netsantral)
    {
        Auth = auth ?? throw new ArgumentNullException(nameof(auth));
        Sms = sms ?? throw new ArgumentNullException(nameof(sms));
        Otp = otp ?? throw new ArgumentNullException(nameof(otp));
        Balance = balance ?? throw new ArgumentNullException(nameof(balance));
        Webhooks = webhooks ?? throw new ArgumentNullException(nameof(webhooks));
        Iys = iys ?? throw new ArgumentNullException(nameof(iys));
        WhatsApp = whatsApp ?? throw new ArgumentNullException(nameof(whatsApp));
        VoiceMessage = voiceMessage ?? throw new ArgumentNullException(nameof(voiceMessage));
        Fax = fax ?? throw new ArgumentNullException(nameof(fax));
        Landline = landline ?? throw new ArgumentNullException(nameof(landline));
        Netsantral = netsantral ?? throw new ArgumentNullException(nameof(netsantral));
    }

    public IAuthenticationClient Auth { get; }
    public ISmsClient Sms { get; }
    public IOtpClient Otp { get; }
    public IBalanceClient Balance { get; }
    public IWebhookClient Webhooks { get; }
    public IIysClient Iys { get; }
    public IWhatsAppClient WhatsApp { get; }
    public IVoiceMessageClient VoiceMessage { get; }
    public IFaxClient Fax { get; }
    public ILandlineClient Landline { get; }
    public INetsantralClient Netsantral { get; }
}
