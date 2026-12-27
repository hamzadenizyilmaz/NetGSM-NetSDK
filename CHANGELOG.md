# Değişiklikler

## 1.2.0 (27 Aralık 2026)

- SMS, OTP, WhatsApp, İYS, sesli mesaj, faks, sabit telefon ve santral istemcileri eklendi.
- Web paneli eklendi: hesaplar, gönderim, raporlar, webhook, kullanıcılar ve yedek.
- Panel verisi SQL Server'da duruyor, Entity Framework kullanılmıyor.
- Tek ayar dosyası `appsettings.json`. Gizli değerler ortam değişkeninden okunuyor.
- Parola tanımlanmadan ilk yönetici oluşturulmuyor.
- Gizli değer tanımlı değilse canlı sunucu gelen webhook isteklerini reddediyor.
- `SuperAdmin` hesaplarını yalnızca `SuperAdmin` değiştirebiliyor.
- Rolü değişen kullanıcının açık oturumu kapanıyor.
- Webhook olayı ile işlem durumu aynı anda kaydediliyor.
- Dashboard grafiğinde son günlerin kesilmesi düzeltildi.
- 128 hata kodu Türkçe açıklandı.
