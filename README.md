<p align="center">
  <a href="https://www.netgsm.com.tr/"><picture><source media="(prefers-color-scheme: dark)" srcset="assets/readme/netgsm-koyu.svg"><img src="assets/readme/netgsm-acik.svg" alt="NetGSM" height="64"></picture></a>
  &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;
  <a href="https://www.bilhost.com/panel/aff.php?aff=37"><picture><source media="(prefers-color-scheme: dark)" srcset="assets/readme/bilhost-koyu.svg"><img src="assets/readme/bilhost-acik.svg" alt="Bilhost" height="64"></picture></a>
</p>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/baslik-koyu.svg">
  <img src="assets/readme/baslik-acik.svg" alt="NetGSM-NetSDK: SMS, OTP, WhatsApp, İYS, sesli mesaj, faks ve santral" width="100%">
</picture>

<p align="center">
  <a href="https://github.com/hamzadenizyilmaz/NetGSM-NetSDK/releases/latest"><img src="https://img.shields.io/github/v/release/hamzadenizyilmaz/NetGSM-NetSDK?label=s%C3%BCr%C3%BCm&color=0052cc" alt="Son sürüm"></a>
  <img src="https://img.shields.io/badge/.NET-10-0052cc" alt=".NET 10">
  <img src="https://img.shields.io/badge/veritaban%C4%B1-SQL%20Server-0052cc" alt="SQL Server">
  <a href="LICENSE"><img src="https://img.shields.io/badge/lisans-GPL--3.0-0052cc" alt="GPL-3.0"></a>
</p>

<p align="center">
  <a href="https://netgsm-sdk.hamzadenizyilmaz.com.tr/"><b>Demo</b></a> |
  <a href="#kurulum">Kurulum</a> |
  <a href="#özellikler">Özellikler</a> |
  <a href="#kod-örneği">Kod örneği</a> |
  <a href="#ekranlar">Ekranlar</a> |
  <a href="#güvenlik">Güvenlik</a> |
  <a href="#sorun-giderme">Sorun giderme</a>
</p>

NetGSM servisleri için C# kütüphanesi ve web paneli. Kütüphaneyi kendi projenize ekleyebilir veya gönderimleri panelden yapabilirsiniz. NetGSM API anahtarı gerekir.

Bağımsız bir projedir, NetGSM'in resmî ürünü değildir.

## Nasıl çalışır

<img src="assets/readme/tanitim.gif" alt="Panelden SMS gönderme, rapora bakma ve hata kodu arama" width="100%">

Kayıttaki hesap, numara ve raporlar örnektir.

## Kurulum

Panel için iki şey gerekir:

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0)
- SQL Server 2016 veya üzeri. Kendi bilgisayarınızda [LocalDB](https://learn.microsoft.com/tr-tr/sql/database-engine/configure-windows/sql-server-express-localdb) yeterlidir.

Yalnızca kütüphaneyi kullanacaksanız SQL Server gerekmez.

```powershell
git clone https://github.com/hamzadenizyilmaz/NetGSM-NetSDK.git
cd NetGSM-NetSDK
$env:PanelSecurity__BootstrapAdminPassword = "kendi-parolaniz"
dotnet run --project NetGSM-Net/NetGSM-Net
```

1. Tarayıcıda `http://127.0.0.1:5181` adresini açın.
2. `admin` kullanıcı adı ve belirlediğiniz parola ile girin.
3. **Hesaplar & Entegrasyon** ekranından NetGSM hesabınızı ekleyip **Bağlantı Testi** düğmesine basın.

Panel, `appsettings.json` içindeki adrese bağlanır ve LocalDB üzerinde `NetGsmPanel` veritabanını kendisi oluşturur. Başka bir SQL Server için `ConnectionStrings__PanelDb` değişkenini tanımlayın.

Parola değişkeni yalnızca ilk açılışta, veritabanında kullanıcı yokken kullanılır.

Visual Studio için `NetGSM-Net/NetGSM-Net.sln` dosyasını açın.

### Ayarlar

Tek ayar dosyası `appsettings.json`. Gizli değerleri bu dosyaya yazmayın, ortam değişkeni olarak verin.

| Ortam değişkeni | Ne işe yarar | Zorunlu |
|---|---|---|
| `PanelSecurity__BootstrapAdminPassword` | İlk yöneticinin parolası | İlk açılışta |
| `PanelSecurity__JwtSigningKey` | Oturum imza anahtarı, en az 32 karakter | Canlı sunucuda |
| `PanelSecurity__WebhookSharedSecretValue` | Gelen webhook isteklerini doğrular. Boşsa canlı sunucu bu istekleri reddeder | Webhook alırken |
| `ConnectionStrings__PanelDb` | SQL Server bağlantısı | LocalDB dışında |

<details>
<summary><b>Sunucuya kurma</b></summary>

<br>

```powershell
dotnet publish NetGSM-Net/NetGSM-Net -c Release -o yayin
```

- IIS kullanıyorsanız sunucuya .NET 10 Hosting Bundle kurun.
- `PanelSecurity__JwtSigningKey` tanımlı değilse uygulama canlı ortamda açılmaz.
- Siteyi yalnızca HTTPS ile yayınlayın.
- `/health/live` ve `/health/ready` adresleriyle durumu izleyin.

**SQL Server bağlantısı**

```powershell
$env:ConnectionStrings__PanelDb = "Server=sunucu;Database=NetGsmPanel;User ID=kullanici;Password=parola"
```

- IIS altında LocalDB yerine SQL Server veya SQL Server Express kullanın.
- Veritabanı yoksa panel oluşturur. Bunun için kullanıcıda `dbcreator` rolü olmalıdır. Veritabanını kendiniz açarsanız ilk açılışta `db_owner` rolü yeterlidir.
- Tablolar `netgsm` şemasında durur. Oluştuktan sonra `db_datareader` ve `db_datawriter` rolleri yeter, yedek almak için `db_backupoperator` de gerekir.
- Bağlantı şifrelidir ve sunucunun sertifikası doğrulanır. SQL Server aynı makinedeyse ve geçerli sertifikası yoksa bağlantıya `TrustServerCertificate=True` ekleyin.
- Paneldeki yedek, SQL Server'ın varsayılan yedek klasörüne `.bak` olarak yazılır.

Kayıtlı NetGSM anahtarları, uygulamayı çalıştıran Windows hesabına ve kurulum klasörüne bağlı şifrelenir. Sunucuyu veya klasörü değiştirirseniz anahtarları panelden yeniden girin.

</details>

## Özellikler

| Bölüm | Yapabildikleriniz |
|---|---|
| **Dashboard** | Son 30 günün işlem sayısı, başarı oranı, hizmet dağılımı |
| **Hesaplar** | Birden fazla NetGSM hesabı, bağlantı testi, günlük ve aylık sınır |
| **SMS** | Tekil ve toplu gönderim, segment hesabı, teslim raporu, iptal, gelen kutusu, kara liste, şablon |
| **OTP** | Tek kullanımlık kod üretme ve gönderme |
| **WhatsApp** | Metin ve onaylı şablon gönderme, işletme profili |
| **İYS** | İzin kaydetme ve sorgulama |
| **Sesli mesaj** | Metin okutma veya `.wav` dosyasıyla arama, tuşlama kaydı |
| **Faks** | Belge yükleme, gönderme, gelen fakslar |
| **Santral** | Çağrı başlatma, görüşme kayıtları, telesekreter |
| **Raporlar** | Arama, hizmet filtresi, CSV dışa aktarma |
| **Webhook** | Kayıt ekleme, gelen olaylar, işlenemeyen olayı yeniden deneme |
| **Sistem** | Kullanıcı ve roller, denetim kaydı, acil durdurma, veritabanı yedeği |

### Aynı mesaj iki kez gitmez

Ücretli bir istekten sonra bağlantı koparsa NetGSM'in isteği alıp almadığı belli olmaz. Kütüphane bu isteği kendiliğinden tekrarlamaz.

```mermaid
flowchart LR
    A[SMS Gönder] --> B{Aynı istek daha önce geldi mi?}
    B -- Evet --> C[İkinci istek durdurulur]
    B -- Hayır --> D[İşlem kaydı açılır]
    D --> E{NetGSM yanıt verdi mi?}
    E -- Evet --> F[Job ID kaydedilir]
    E -- Hayır --> G[Sonuç belirsiz olarak işaretlenir]
    G --> H[NetGSM raporu kontrol edilir]
```

## Kod örneği

Depoyu indirip projeyi kendi çözümünüze başvuru olarak ekleyin:

```powershell
dotnet add reference ..\NetGSM-NetSDK\NetGSM-Net\NetGSM-Net\NetGSM-Net.csproj
```

```csharp
using Microsoft.Extensions.DependencyInjection;
using NetGSM.Sdk;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.DependencyInjection;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Sms;

var services = new ServiceCollection();
services.AddLogging();
services.AddNetGsmSdk(options =>
{
    options.Environment = NetGsmEnvironment.Sandbox;
    options.ApiKey = Environment.GetEnvironmentVariable("NETGSM_API_KEY");
    options.DefaultSender = "BASLIGINIZ";
});

await using var provider = services.BuildServiceProvider();
var netgsm = provider.GetRequiredService<INetGsmClient>();

try
{
    var result = await netgsm.Sms.SendAsync(new SmsSendRequest
    {
        Messages = [new SmsMessageItem { Recipient = "+905XXXXXXXXX", Text = "Siparişiniz hazır." }]
    });

    Console.WriteLine($"Görev: {result.JobId}, kabul: {result.Accepted}");
}
catch (NetGsmException ex)
{
    Console.WriteLine($"{ex.ErrorCode}: {ex.Message}");
}
```

Canlı gönderim için `Environment` değerini `Production`, `AllowProductionOperations` değerini `true` yapın.

<details>
<summary><b>OTP gönderme ve doğrulama</b></summary>

<br>

```csharp
var otp = await netgsm.Otp.CreateAndSendChallengeAsync(
    "+905XXXXXXXXX", "giris", kod => $"Dogrulama kodunuz: {kod}");

netgsm.Otp.VerifyChallenge(otp.ChallengeId, "+905XXXXXXXXX", "giris", girilenKod);
```

Kod 3 dakika geçerlidir ve bir kez kullanılır. Yanlış kodda `NGSDK-OTP-0002` hatası döner.

</details>

<details>
<summary><b>İstemciler</b></summary>

<br>

| Özellik | Hizmet |
|---|---|
| `Sms` | SMS v3 ve v2 |
| `Otp` | OTP |
| `Balance` | Bakiye |
| `Iys` | İYS v1 |
| `WhatsApp` | WhatsApp Business v1 |
| `VoiceMessage` | Sesli mesaj |
| `Fax` | Faks |
| `Landline` | Sabit telefon |
| `Netsantral` | Netsantral ve Netsipp |
| `Webhooks` | SMS webhook kaydı |

[NetGSM API belgeleri](https://api-docs.netgsm.com.tr/)

</details>

<details>
<summary><b>Varsayılan değerler</b></summary>

<br>

| Ayar | Değer |
|---|---|
| Ortam | Sandbox |
| Canlı işlem izni | Kapalı |
| Zaman aşımı | 30 saniye |
| Yeniden deneme | En fazla 3 |
| Devre kesici | 5 hatada 30 saniye bekler |
| İstek sınırı | Dakikada 600 |

</details>

## Ekranlar

<table>
  <tr>
    <td width="50%"><img src="assets/readme/dashboard.png" alt="Dashboard"><br><b>Dashboard</b></td>
    <td width="50%"><img src="assets/readme/sms.png" alt="SMS gönderimi"><br><b>SMS gönderimi</b></td>
  </tr>
  <tr>
    <td><img src="assets/readme/hesaplar.png" alt="Hesaplar"><br><b>Hesaplar</b></td>
    <td><img src="assets/readme/raporlar.png" alt="Raporlar"><br><b>Raporlar</b></td>
  </tr>
  <tr>
    <td><img src="assets/readme/webhook.png" alt="Webhook"><br><b>Webhook</b></td>
    <td><img src="assets/readme/hatalar.png" alt="Hata kodları"><br><b>Hata kodları</b></td>
  </tr>
</table>

Ekranlardaki veriler örnektir.

## Güvenlik

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/anahtar-koyu.svg">
  <img src="assets/readme/anahtar-acik.svg" alt="NetGSM anahtarı sunucuda şifreli durur, tarayıcıya gönderilmez" width="100%">
</picture>

- NetGSM anahtarı veritabanında şifreli durur ve tarayıcıya gönderilmez.
- Yeni hesap Sandbox ortamında açılır. Canlı gönderim için ayrıca izin verilir.
- 50'den fazla alıcı için ek onay istenir.
- 5 yanlış parola hesabı 15 dakika kilitler.
- Rolü değişen veya kapatılan kullanıcının oturumu hemen kapanır.
- `SuperAdmin` dışındaki kullanıcılar yalnızca izin verilen NetGSM hesaplarını görür.
- Acil durdurma bütün gönderimleri keser.

Açık bildirmek için [SECURITY.md](SECURITY.md) dosyasına bakın.

<details>
<summary><b>Roller</b></summary>

<br>

| Rol | Yetki |
|---|---|
| `SuperAdmin` | Bütün işlemler |
| `Administrator` | Bütün işlemler, `SuperAdmin` hesapları dışında |
| `Operator` | Gönderim yapma, rapor görme |
| `ReportingUser` | Rapor görme ve CSV indirme |
| `ReadOnlyUser` | Yalnızca görüntüleme |

</details>

## Sorun giderme

Hatalar `NGSDK-` ile başlayan bir kodla gelir. En sık karşılaşılanlar:

| Kod | Anlamı | Çözüm |
|---|---|---|
| `NGSDK-CFG-0001` | Zorunlu ayar eksik | Canlı sunucuda `PanelSecurity__JwtSigningKey` değerini tanımlayın |
| `NGSDK-DB-0001` | SQL Server bağlantısı yok | SQL Server'ın çalıştığını ve `ConnectionStrings__PanelDb` değerini kontrol edin |
| `NGSDK-CFG-0004` | Canlı işlem izni kapalı | Hesapta canlı işlem iznini açın |
| `NGSDK-AUTH-0005` | API anahtarı iptal edilmiş | NetGSM panelinden yeni anahtar alın |
| `NGSDK-SMS-0003` | Gönderici başlığı tanımlı değil | Hesabınızdaki onaylı başlığı seçin |
| `NGSDK-PROV-0005` | Gönderimin sonucu belirsiz | Yeniden göndermeyin, önce NetGSM raporuna bakın |
| `NGSDK-PROV-0006` | Hesabın API yetkisi yok | NetGSM panelinde API yetkisini ve IP kısıtını kontrol edin |
| `NGSDK-BAL-0003` | Günlük veya aylık sınır doldu | Hesabın sınırını yükseltin |

128 kodun tamamı [Erorr_Code.md](Erorr_Code.md) dosyasında ve paneldeki **Hata Kodu Merkezi** ekranında.

Giriş yapamıyorsanız konsola bakın. İlk açılışta parola tanımlanmadıysa yönetici oluşturulmaz: `PanelSecurity__BootstrapAdminPassword` değerini verip yeniden başlatın.

Hata bildirmek için [yeni kayıt açın](https://github.com/hamzadenizyilmaz/NetGSM-NetSDK/issues/new). API anahtarı veya gerçek telefon numarası yazmayın.

<details>
<summary><b>Klasörler</b></summary>

<br>

Hepsi `NetGSM-Net/NetGSM-Net` içindedir.

| Klasör | İçerik |
|---|---|
| `Services` | NetGSM istemcileri ve panel servisleri |
| `Controllers`, `DTOs` | Panel API'si ve veri modelleri |
| `Database` | SQL Server tabloları, sorgular, yedekleme |
| `Models` | Tablolar ve hata kataloğu |
| `Security`, `Middlewares` | Oturum, yetki, istek sınırı |
| `Configuration`, `Extensions` | Ayarlar ve servis kaydı |
| `BackgroundJobs`, `Monitoring` | Temizlik görevi ve sağlık kontrolü |
| `wwwroot` | Panel arayüzü |

</details>

## Geliştiriciler

[Hamza Deniz Yılmaz](https://github.com/hamzadenizyilmaz). [Bilhost](https://www.bilhost.com/panel/aff.php?aff=37) destekler.

[Değişiklikler](CHANGELOG.md) | [Davranış kuralları](CODE_OF_CONDUCT.md) | [GPL-3.0 lisansı](LICENSE)
