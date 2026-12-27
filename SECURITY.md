# Güvenlik Politikası

## Desteklenen sürümler

| Sürüm | Güvenlik güncellemesi |
|---|---|
| 1.2.x | Var |
| 1.2 öncesi | Yok |

## Güvenlik açığı bildirme

Güvenlik açıklarını issue, pull request veya tartışma olarak açmayın. GitHub üzerinden özel olarak bildirin:

1. Depoda **Security** sekmesini açın.
2. **Report a vulnerability** düğmesine basın.
3. Formu doldurup gönderin.

Düğme görünmüyorsa ayrıntı vermeden [proje sahibiyle](https://github.com/hamzadenizyilmaz) iletişime geçin ve özel bir iletişim yolu isteyin.

Bildirimde şunlar bulunsun:

- Etkilenen sürüm ve bileşen (kütüphane veya panel)
- Açığın türü ve olası etkisi
- Hatayı yeniden oluşturma adımları
- Varsa örnek kod, günlük kaydı veya çözüm önerisi

API anahtarı, parola, gerçek telefon numarası veya mesaj içeriği eklemeyin.

## Değerlendirme süreci

1. Bildirim incelenir ve açık doğrulanmaya çalışılır.
2. Doğrulanan açık için düzeltme hazırlanır.
3. Düzeltme yeni bir sürümle yayımlanır ve [CHANGELOG.md](CHANGELOG.md) dosyasına yazılır.
4. İsterseniz sürüm notunda adınıza yer verilir.

Düzeltme yayımlanana kadar açığın ayrıntılarını paylaşmayın.

## Kapsam

Kapsam içinde:

- Bu depodaki kütüphane ve panel kodu
- Kimlik doğrulama, yetkilendirme ve oturum yönetimi
- NetGSM kimlik bilgilerinin saklanması
- Webhook isteklerinin doğrulanması

Kapsam dışında:

- NetGSM'in kendi servisleri ve API'si. Bunları doğrudan NetGSM'e bildirin.
- Hizmet engelleme, sosyal mühendislik ve istenmeyen mesaj denemeleri
- Başkasına ait sunucu veya hesaplarda izinsiz yapılan testler

## Güvenli kurulum

| Konu | Yapılması gereken |
|---|---|
| Oturum anahtarı | `PanelSecurity__JwtSigningKey` için en az 32 karakterlik rastgele değer kullanın |
| Bağlantı | Paneli yalnızca HTTPS üzerinden yayınlayın |
| Webhook | `PanelSecurity__WebhookSharedSecretValue` tanımlayın, boşsa canlı sunucu istekleri reddeder |
| Veritabanı parolası | `appsettings.json` yerine `ConnectionStrings__PanelDb` ortam değişkenini kullanın |
| SQL Server | İnternete açmayın, `sa` yerine yetkisi sınırlı bir kullanıcı tanımlayın |
| Yedekler | Kişisel veri içerir, `.bak` dosyalarına erişimi sınırlayın |

## Sızan kimlik bilgileri

NetGSM API anahtarınız bir commit, ekran görüntüsü veya mesajda göründüyse:

1. Anahtarı NetGSM panelinden iptal edin.
2. Yeni anahtar oluşturup panelde ilgili hesaba kaydedin.
3. NetGSM raporlarında size ait olmayan gönderim olup olmadığını kontrol edin.

Anahtarı depodan silmek yeterli değildir, eski commit'lerde görünmeye devam eder.
