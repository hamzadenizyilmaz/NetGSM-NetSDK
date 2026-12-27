# Hata kodları

Panel ve kütüphane aynı kodları kullanır. **Tekrar** sütunu, isteğin kütüphane tarafından yeniden denenebilir sayılıp sayılmadığını gösterir.

## Sistem

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-SYS-0001 | Beklenmeyen bir sistem hatası oluştu. | Kodda beklenmeyen bir hata çıktı. | 500 | Hayır | Günlükte aynı correlationId değerini arayın. |
| NGSDK-SYS-0002 | Uygulama başlatılamadı. | Ayar veya veritabanı açılışta doğrulanamadı. | 500 | Hayır | Konsol çıktısındaki ilk hatayı giderip yeniden başlatın. |
| NGSDK-SYS-0003 | Kritik servis şu anda kullanılamıyor. | Panelin kullandığı bir servis yanıt vermiyor. | 503 | Evet | `/health/ready` adresine bakın, sonra tekrar deneyin. |
| NGSDK-SYS-0004 | İşlem iptal edildi. | İstemci bağlantıyı kapattı veya uygulama kapanıyor. | 499 | Hayır | Gönderim yapıldıysa raporlardan durumunu kontrol edin. |

## Ayarlar

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-CFG-0001 | Zorunlu sistem yapılandırması eksik. | Zorunlu ayar veya kimlik bilgisi yok. | 500 | Hayır | Mesajda adı geçen ayarı ortam değişkeni olarak tanımlayın. |
| NGSDK-CFG-0002 | Geçersiz yapılandırma değeri tespit edildi. | Bir ayarın değeri kabul edilmiyor. | 500 | Hayır | Mesajda adı geçen ayarı düzeltin. |
| NGSDK-CFG-0003 | Geçersiz çalışma ortamı yapılandırması. | Ortam seçimi veya adres hatalı. | 500 | Hayır | Ortamı Sandbox ya da Production yapın, özel adresleri kontrol edin. |
| NGSDK-CFG-0004 | Canlı ortam işlemi güvenlik kilidi nedeniyle engellendi. | Hesapta canlı işlem izni kapalı. | 403 | Hayır | Canlı gönderim istiyorsanız hesapta bu izni açın. |

## Kimlik doğrulama

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-AUTH-0001 | Kimlik doğrulama başarısız oldu. | Kullanıcı adı, parola veya yetki başlığı reddedildi. | 401 | Hayır | Giriş bilgilerini kontrol edin. |
| NGSDK-AUTH-0002 | Geçersiz API anahtarı. | API anahtarı hatalı. | 401 | Hayır | NetGSM panelinden aldığınız anahtarı yeniden girin. |
| NGSDK-AUTH-0003 | Erişim jetonunun süresi doldu. | Jetonun süresi doldu. | 401 | Evet | Yeniden giriş yapın. Kütüphane NetGSM jetonunu kendisi yeniler. |
| NGSDK-AUTH-0004 | Erişim jetonu yenilenemedi. | NetGSM jeton yenileme isteğine hata döndü. | 502 | Evet | Kısa süre sonra tekrar deneyin. |
| NGSDK-AUTH-0005 | API anahtarı (refresh token) geçersiz veya iptal edilmiş. | Anahtar iptal edildi veya alt kullanıcı parolası değişti. | 401 | Hayır | NetGSM panelinden yeni anahtar alın. |
| NGSDK-AUTH-0006 | Bu işlem için gerekli API kapsamı (scope) bulunamadı. | Jetonda bu hizmetin kapsamı yok. | 403 | Hayır | Anahtarın yetkilerini NetGSM panelinden açın. |
| NGSDK-AUTH-0007 | Oturumunuz geçersiz veya sonlandırılmış. | Oturum kapatıldı veya süresi doldu. | 401 | Hayır | Yeniden giriş yapın. |
| NGSDK-AUTH-0008 | Çok fazla başarısız giriş nedeniyle hesap geçici olarak kilitlendi. | Parola üst üste 5 kez yanlış girildi. | 423 | Hayır | 15 dakika bekleyin. |

## Yetki

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-PERM-0001 | Bu işlemi gerçekleştirmek için yetkiniz bulunmuyor. | Rolünüz bu işleme izin vermiyor. | 403 | Hayır | Yöneticinizden rolünüzü değiştirmesini isteyin. |
| NGSDK-PERM-0002 | İstenen kaynağa erişim yetkiniz yok. | Kayıt size açık değil. | 403 | Hayır | Yöneticinizden erişim isteyin. |
| NGSDK-PERM-0003 | Farklı bir hesaba ait veriye erişim engellendi. | Kullanıcı bu NetGSM hesabına bağlı değil. | 403 | Hayır | Kullanıcıya hesap erişimi verin. |

## Doğrulama

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-VAL-0001 | Zorunlu bir alan eksik. | Zorunlu alan boş. | 400 | Hayır | Eksik alanı doldurun. |
| NGSDK-VAL-0002 | Geçersiz telefon numarası biçimi. | Numara biçimi tanınmadı. | 400 | Hayır | Numarayı `+905XXXXXXXXX` biçiminde yazın. |
| NGSDK-VAL-0003 | Geçersiz tarih veya saat değeri. | Tarih hatalı veya geçmişte kalmış. | 400 | Hayır | Geçerli ve ileri bir tarih girin. |
| NGSDK-VAL-0004 | Başlangıç tarihi bitiş tarihinden sonra olamaz veya aralık sınırını aşıyor. | Aralık ters veya çok uzun. | 400 | Hayır | Aralığı bir ay içinde tutun. |
| NGSDK-VAL-0005 | Geçersiz istek parametresi. | Bir parametre izin verilen değerlerin dışında. | 400 | Hayır | Mesajda adı geçen parametreyi düzeltin. |
| NGSDK-VAL-0006 | İzin verilen maksimum karakter veya liste uzunluğu aşıldı. | Metin veya liste çok uzun. | 400 | Hayır | İçeriği kısaltın ya da birkaç isteğe bölün. |
| NGSDK-VAL-0007 | Veri biçimi geçersiz. | E-posta, kimlik veya seçenek biçimi yanlış. | 400 | Hayır | Alanın biçimini düzeltin. |
| NGSDK-VAL-0008 | Geçersiz veya bu hizmette desteklenmeyen ülke kodu. | Hizmet yalnızca `+90` numaralarını kabul ediyor. | 400 | Hayır | Türkiye numarası kullanın. |
| NGSDK-VAL-0009 | İstek boyutu izin verilen sınırı aşıyor. | İstek gövdesi veya dosya çok büyük. | 413 | Hayır | Dosyayı küçültün. |

## Bağlantı

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-HTTP-0001 | NetGSM sunucusuna bağlantı kurulamadı. | Bağlantı kurulamadı veya koptu. | 502 | Evet | İnternet bağlantısını ve güvenlik duvarını kontrol edin. |
| NGSDK-HTTP-0002 | İstek zaman aşımına uğradı. | NetGSM süresi içinde yanıt vermedi. | 504 | Hayır | Ücretli işlemde önce raporlara bakın, sonra tekrar deneyin. |
| NGSDK-HTTP-0003 | Sunucu alan adı çözümlenemedi. | DNS yanıt vermedi. | 502 | Evet | Sunucunun DNS ayarını kontrol edin. |
| NGSDK-HTTP-0004 | Güvenli TLS/SSL sertifika doğrulaması başarısız oldu. | Sertifika doğrulanamadı. | 502 | Hayır | Sistem saatini ve araya giren ağ cihazlarını kontrol edin. |
| NGSDK-HTTP-0005 | Sağlayıcıdan geçersiz HTTP yanıtı alındı. | Yanıt boş, yarım veya çok büyük. | 502 | Hayır | Tekrar deneyin, sürerse NetGSM desteğine bildirin. |
| NGSDK-HTTP-0006 | İstek hız sınırı aşıldı. Lütfen kısa süre sonra tekrar deneyin. | Dakikalık istek sınırı doldu. | 429 | Evet | Bir dakika bekleyin. |
| NGSDK-HTTP-0007 | Sağlayıcı koruma devresi geçici olarak açık. | Üst üste hatalar yüzünden istekler durduruldu. | 503 | Evet | 30 saniye sonra tekrar deneyin. |
| NGSDK-HTTP-0008 | Sağlayıcı beklenmeyen içerik türü döndürdü. | JSON veya XML yerine başka içerik geldi. | 502 | Hayır | Özel adres kullanıyorsanız adresi kontrol edin. |

## NetGSM yanıtı

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-PROV-0001 | NetGSM servisi geçici olarak kullanılamıyor. | NetGSM 503 döndü. | 503 | Evet | Daha sonra tekrar deneyin. |
| NGSDK-PROV-0002 | Sağlayıcıdan tanımlanamayan bir hata kodu alındı. | NetGSM kodu katalogda yok. | 502 | Hayır | Kodu NetGSM belgelerinde arayın. |
| NGSDK-PROV-0003 | Sağlayıcı yanıtı ayrıştırılamadı. | Yanıt beklenen yapıda değil. | 502 | Hayır | Sürerse kayıt açıp kodu bildirin. |
| NGSDK-PROV-0004 | Bu hizmet için NetGSM hesabınızda aktif abonelik gerekiyor. | Hizmet hesapta açık değil. | 403 | Hayır | Hizmeti NetGSM panelinden açtırın. |
| NGSDK-PROV-0005 | İşlemin sağlayıcı tarafından kabul edilip edilmediği doğrulanamadı. | Ücretli istekten sonra bağlantı koptu. | 504 | Hayır | Yeniden göndermeyin, önce NetGSM raporuna bakın. |
| NGSDK-PROV-0006 | Hesabınızda bu hizmet veya API erişimi yetkili değil. | API yetkisi yok veya IP adresi izinli değil. | 403 | Hayır | NetGSM panelinde API yetkisini ve IP kısıtını kontrol edin. |

## SMS

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-SMS-0001 | SMS mesaj içeriği geçersiz veya izin verilen sınırı aşıyor. | Metin boş, çok uzun veya desteklenmeyen karakter içeriyor. | 400 | Hayır | Metni kısaltın ya da kodlamayı değiştirin. |
| NGSDK-SMS-0002 | SMS alıcı telefon numarası geçersiz. | Alıcı numarası hatalı. | 400 | Hayır | Numarayı düzeltin. |
| NGSDK-SMS-0003 | Gönderici başlığı hesabınızda tanımlı veya kullanılabilir değil. | Gönderici başlığı hesapta yok. | 422 | Hayır | Onaylı başlıklardan birini seçin. |
| NGSDK-SMS-0004 | SMS gönderimi sağlayıcı tarafından reddedildi. | NetGSM gönderimi kabul etmedi. | 422 | Hayır | NetGSM kodunu ve hesap durumunu kontrol edin. |
| NGSDK-SMS-0005 | SMS gönderimi kısmen kabul edildi; bazı alıcılar reddedildi. | Bazı numaralar reddedildi. | 202 | Hayır | Yanıttaki reddedilen numaraları düzeltip yalnızca onlara gönderin. |
| NGSDK-SMS-0006 | Belirtilen SMS görevi bulunamadı. | Görev numarası yanlış veya sorgu süresi geçti. | 404 | Hayır | Job ID değerini kontrol edin. |
| NGSDK-SMS-0007 | SMS görevi iptal edilemiyor (gönderim başlamış veya tamamlanmış). | Gönderim başladı veya bitti. | 409 | Hayır | Yalnızca zamanlanmış görevler iptal edilebilir. |
| NGSDK-SMS-0008 | SMS uzunluk ve segment hesaplaması yapılamadı. | Kodlama veya metin hatalı. | 400 | Hayır | Kodlamayı ve metni kontrol edin. |
| NGSDK-SMS-0009 | En az bir SMS alıcısı belirtilmelidir. | Alıcı listesi boş. | 400 | Hayır | En az bir numara ekleyin. |
| NGSDK-SMS-0010 | Alıcı numara kara listede olduğu için gönderim engellendi. | Numara kara listede. | 422 | Hayır | Alıcının izni varsa numarayı kara listeden çıkarın. |
| NGSDK-SMS-0011 | SMS şablonu geçersiz veya parametreleri uyuşmuyor. | Şablon yok veya alanları uymuyor. | 400 | Hayır | Şablonu ve parametrelerini kontrol edin. |
| NGSDK-SMS-0012 | SMS teslimat raporu alınamadı. | Rapor isteği hata döndü. | 502 | Evet | Kısa süre sonra yeniden sorgulayın. |
| NGSDK-SMS-0013 | SMS karakter kodlaması geçersiz. | Kodlama değeri tanınmadı. | 400 | Hayır | DEFAULT, TURKISH veya UNICODE kullanın. |
| NGSDK-SMS-0014 | SMS zamanlama tarihleri geçersiz. | Başlangıç geçmişte veya bitişten sonra. | 400 | Hayır | Tarihleri düzeltin. |
| NGSDK-SMS-0015 | Listedeki hiçbir SMS kaydı gönderilebilir durumda değil. | Listedeki her kayıt reddedildi. | 422 | Hayır | Numaraları ve metinleri kontrol edin. |

## OTP

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-OTP-0001 | Doğrulama kodu (OTP) gönderilemedi. | NetGSM OTP isteğini kabul etmedi. | 502 | Hayır | OTP paketinin açık olduğunu kontrol edin. |
| NGSDK-OTP-0002 | Girilen doğrulama kodu hatalı. | Girilen kod yanlış. | 400 | Hayır | Kodu yeniden girin. |
| NGSDK-OTP-0003 | Doğrulama kodunun süresi doldu. | Kodun süresi doldu. Varsayılan süre 3 dakikadır. | 410 | Hayır | Yeni kod isteyin. |
| NGSDK-OTP-0004 | Maksimum doğrulama deneme sayısı aşıldı. | Çok fazla yanlış kod girildi. | 429 | Hayır | Yeni kod isteyin. |
| NGSDK-OTP-0005 | Bu doğrulama kodu daha önce kullanıldı. | Kod daha önce kullanıldı. | 409 | Hayır | Yeni kod isteyin. |
| NGSDK-OTP-0006 | Yeni doğrulama kodu göndermek için lütfen bekleme süresinin dolmasını bekleyin. | Yeni kod için bekleme süresi dolmadı. | 429 | Hayır | Varsayılan 60 saniyeyi bekleyin. |

## WhatsApp

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-WA-0001 | WhatsApp mesajı gönderilemedi. | WhatsApp isteği reddedildi. | 502 | Hayır | İşletme numarasını ve NetGSM kodunu kontrol edin. |
| NGSDK-WA-0002 | WhatsApp şablonu onaylı değil veya parametreleri hatalı. | Şablon onaysız veya parametreleri eksik. | 400 | Hayır | Onaylı şablon seçin, parametreleri tamamlayın. |
| NGSDK-WA-0003 | Desteklenmeyen WhatsApp mesaj türü. | Mesaj türü API'de yok. | 400 | Hayır | Desteklenen bir tür kullanın. |
| NGSDK-WA-0004 | WhatsApp medya dosyası geçersiz veya boyut sınırını aşıyor. | Dosya türü veya boyutu uygun değil. | 400 | Hayır | Dosyayı değiştirin. |
| NGSDK-WA-0005 | WhatsApp 24 saatlik iletişim penceresi veya politika kuralı ihlal edildi. | Son müşteri mesajının üzerinden 24 saat geçti. | 400 | Hayır | Onaylı şablonla gönderin. |
| NGSDK-WA-0006 | Bu işlem ilgili WhatsApp numarasında desteklenmiyor. | Numara bu işlemi desteklemiyor. | 501 | Hayır | İşlemi NetGSM panelinden yapın. |

## İYS

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-IYS-0001 | İYS izin kaydı bulunamadı. | Alıcı için kayıt yok. | 404 | Hayır | Numarayı, türü ve kanalı kontrol edin. |
| NGSDK-IYS-0002 | Geçersiz İYS marka kodu. | Marka kodu hatalı veya hesaba ait değil. | 400 | Hayır | İYS marka kodunu kontrol edin. |
| NGSDK-IYS-0003 | İYS izin kaydı başarısız oldu. | İYS kaydı kabul etmedi. | 422 | Hayır | İzin tarihi, kaynak ve alıcı bilgilerini kontrol edin. |
| NGSDK-IYS-0004 | İYS izin sorgulaması başarısız oldu. | Sorgu hata döndü. | 502 | Evet | Kısa süre sonra tekrar deneyin. |
| NGSDK-IYS-0005 | Alıcının ticari elektronik ileti onayı bulunmamaktadır. | Alıcı ticari iletiye izin vermemiş. | 422 | Hayır | Bu alıcıya ticari ileti göndermeyin. |
| NGSDK-IYS-0006 | Hesabınızda NetİYS modülü aktif değil. | NetİYS modülü kapalı. | 403 | Hayır | Modülü NetGSM panelinden açtırın. |
| NGSDK-IYS-0007 | Merkezi İYS sisteminden geçerli yanıt alınamadı. | Merkezi İYS yanıt vermiyor. | 424 | Evet | Daha sonra tekrar deneyin. |

## Sesli mesaj

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-VOICE-0001 | Sesli mesaj başlatılamadı. | NetGSM çağrıyı kabul etmedi. | 502 | Hayır | NetGSM kodunu ve bakiyeyi kontrol edin. |
| NGSDK-VOICE-0002 | Geçersiz ses dosyası (yalnızca .wav ve en fazla 4 MB desteklenir). | Dosya `.wav` değil veya 4 MB'tan büyük. | 400 | Hayır | En fazla 4 MB `.wav` dosyası yükleyin. |
| NGSDK-VOICE-0003 | Ses dosyası NetGSM sunucusuna yüklenemedi. | Yükleme isteği hata döndü. | 502 | Evet | Tekrar yükleyin. |
| NGSDK-VOICE-0004 | Sesli mesaj görevi iptal edilemedi. | Görev başlamış veya numarası yanlış. | 409 | Hayır | Görev numarasını kontrol edin. |

## Faks

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-FAX-0001 | Faks gönderimi başarısız oldu. | NetGSM faksı kabul etmedi. | 502 | Hayır | Numarayı, belgeyi ve bakiyeyi kontrol edin. |
| NGSDK-FAX-0002 | Geçersiz faks dosyası veya boyut aşımı (maks 8 MB). | Dosya türü uygun değil veya 8 MB'tan büyük. | 400 | Hayır | PDF, Office veya resim dosyası yükleyin. |
| NGSDK-FAX-0003 | Faks dosyası yüklenemedi. | Yükleme isteği hata döndü. | 502 | Evet | Tekrar yükleyin. |
| NGSDK-FAX-0004 | Faks raporu alınamadı. | Rapor isteği hata döndü. | 502 | Evet | Kısa süre sonra yeniden sorgulayın. |

## Santral ve sabit telefon

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-CALL-0001 | Santral / çağrı işlemi gerçekleştirilemedi. | Santral komutu reddetti. | 502 | Hayır | Netsipp anahtarını ve dahiliyi kontrol edin. |
| NGSDK-CALL-0002 | Çağrı kaydı bulunamadı. | Filtreye uyan kayıt yok. | 404 | Hayır | Tarih aralığını değiştirin. |
| NGSDK-CALL-0003 | Geçersiz dahili numara veya kuyruk adı. | Dahili veya kuyruk yok. | 400 | Hayır | Santraldeki adı ve numarayı kontrol edin. |
| NGSDK-CALL-0004 | Çağrı veya telesekreter raporu alınamadı. | Kayıt sorgusu hata döndü. | 502 | Evet | Kısa süre sonra yeniden sorgulayın. |

## Webhook

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-WEBHOOK-0001 | Webhook kimlik doğrulaması başarısız. | Gizli başlık eksik, yanlış veya sunucuda tanımlı değil. | 401 | Hayır | `X-NetGSM-Webhook-Secret` değerini iki tarafta aynı yapın. |
| NGSDK-WEBHOOK-0002 | Geçersiz webhook veri yapısı. | Gövde okunamadı veya çok büyük. | 400 | Hayır | Gönderen tarafın verisini kontrol edin. |
| NGSDK-WEBHOOK-0003 | Mükerrer webhook olayı güvenli şekilde yok sayıldı. | Olay daha önce işlendi. | 200 | Hayır | İşlem gerekmez. |
| NGSDK-WEBHOOK-0004 | Eski veya tekrar oynatılan webhook isteği engellendi. | İstek 300 saniyeden eski veya yeniden gönderilmiş. | 409 | Hayır | Sunucu saatini kontrol edin. |
| NGSDK-WEBHOOK-0005 | Webhook olayı işlenemedi ve dead-letter kuyruğuna alındı. | Olay kaydedildi ama işlenemedi. | 500 | Evet | Webhook ekranında **Tekrar İşle** düğmesine basın. |
| NGSDK-WEBHOOK-0006 | Güvensiz webhook adresi (yerel/özel ağ veya geçersiz şema) engellendi. | Adres yerel veya özel ağa gidiyor. | 400 | Hayır | İnternete açık bir HTTPS adresi girin. |
| NGSDK-WEBHOOK-0007 | Bu hesap için zaten kayıtlı bir webhook bulunuyor; önce mevcut kaydı silin. | Hesapta kayıtlı webhook var. | 409 | Hayır | Önce mevcut kaydı silin. |

## Bakiye ve sınırlar

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-BAL-0001 | NetGSM hesap bakiyeniz veya paketiniz yetersiz. | Bakiye veya paket bitti. | 402 | Hayır | NetGSM hesabına bakiye yükleyin. |
| NGSDK-BAL-0002 | Bakiye bilgisi sorgulanamadı. | Bakiye isteği hata döndü. | 502 | Evet | Kısa süre sonra tekrar deneyin. |
| NGSDK-BAL-0003 | Tanımlı gönderim bütçesi veya günlük/aylık limit aşıldı. | Hesabın günlük veya aylık sınırı doldu. | 403 | Hayır | Sınırı yükseltin ya da yeni dönemi bekleyin. |
| NGSDK-BAL-0004 | Maliyet veya bakiye hesaplaması yapılamadı. | Bakiye değeri sayı olarak okunamadı. | 400 | Hayır | Sürerse kayıt açıp kodu bildirin. |

## Veritabanı

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-DB-0001 | Veritabanı bağlantısı kurulamadı. | SQL Server yanıt vermiyor veya bağlantı bilgisi hatalı. | 503 | Evet | SQL Server'ın çalıştığını ve `ConnectionStrings__PanelDb` değerini kontrol edin. |
| NGSDK-DB-0002 | Veri kaydı tamamlanamadı. | SQL Server kaydı yazamadı. | 500 | Hayır | Disk alanını ve kullanıcının yazma yetkisini kontrol edin. |
| NGSDK-DB-0003 | Veritabanı işlemi (transaction) geri alındı. | İşlem yarıda kaldı ve geri alındı. | 500 | Hayır | Tekrar deneyin. |
| NGSDK-DB-0004 | Kayıt başka bir kullanıcı veya işlem tarafından değiştirildi. | Kayıt sizden önce değiştirildi. | 409 | Evet | Sayfayı yenileyip tekrar deneyin. |
| NGSDK-DB-0005 | Veri bütünlüğü veya benzersizlik kısıtı ihlal edildi. | Aynı ad veya anahtar zaten var. | 409 | Hayır | Farklı bir değer girin. |
| NGSDK-DB-0006 | Veritabanı şeması hazırlanamadı. | `netgsm` şemasındaki tablolar oluşturulamadı. | 500 | Hayır | Kullanıcıya ilk açılış için `db_owner` rolü verin. |
| NGSDK-DB-0007 | Veritabanı yedeği alınamadı. | SQL Server yedek dosyasını yazamadı. | 500 | Hayır | `db_backupoperator` rolünü ve varsayılan yedek klasörünü kontrol edin. |

## Dosya

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-FILE-0001 | İstenen dosya bulunamadı. | Dosya yolu bulunamadı. | 404 | Hayır | Dosyayı yeniden yükleyin. |
| NGSDK-FILE-0002 | Desteklenmeyen dosya türü veya MIME biçimi. | Dosya uzantısı ile içeriği uyuşmuyor. | 400 | Hayır | Desteklenen bir dosya seçin. |
| NGSDK-FILE-0003 | Dosya boyutu izin verilen sınırı aşıyor. | Ses 4 MB, faks 8 MB sınırını aştı. | 413 | Hayır | Dosyayı küçültün. |
| NGSDK-FILE-0004 | Güvenlik kontrolünden geçemeyen dosya engellendi. | Dosya adı veya içeriği güvenli değil. | 400 | Hayır | Dosyayı temiz bir adla yeniden kaydedin. |
| NGSDK-FILE-0005 | Dosya içeriği işlenemedi. | Dosya bozuk veya okunamıyor. | 422 | Hayır | Dosyayı açıp yeniden kaydedin. |

## İşlemler

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-JOB-0001 | Gönderim görevi oluşturulamadı. | İşlem kaydı açılamadı. | 500 | Hayır | Veritabanını ve disk alanını kontrol edin. |
| NGSDK-JOB-0002 | Aynı idempotency anahtarıyla mükerrer işlem engellendi. | Aynı `Idempotency-Key` ile işlem var. | 409 | Hayır | Raporlardan önceki işlemin sonucuna bakın. |
| NGSDK-JOB-0003 | Arka plan görev işçisi işlem sırasında hata aldı. | Arka plan görevi hata aldı. | 500 | Hayır | Günlüğü inceleyin. |
| NGSDK-JOB-0004 | İşlem sonucu belirsiz; mükerrer gönderimi önlemek için manuel doğrulama gerekiyor. | Ücretli işlemin sonucu bilinmiyor. | 504 | Hayır | Yeniden göndermeyin, önce NetGSM raporuna bakın. |
| NGSDK-JOB-0005 | Maksimum yeniden deneme sayısı aşıldı. | Bütün denemeler başarısız oldu. | 503 | Hayır | Bağlantıyı kontrol edip sonra tekrar deneyin. |
| NGSDK-JOB-0006 | Geçersiz işlem durum geçişi engellendi. | Durum geriye dönük değiştirilmek istendi. | 409 | Hayır | Sayfayı yenileyip güncel duruma bakın. |

## Güvenlik

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-SEC-0001 | Şüpheli işlem güvenlik politikası tarafından engellendi. | İstek güvenlik kuralına takıldı. | 403 | Hayır | İsteği ve girdileri kontrol edin. |
| NGSDK-SEC-0002 | Güvensiz URL veya iç ağ adresi engellendi. | Adres iç ağa gidiyor. | 400 | Hayır | İnternete açık bir adres kullanın. |
| NGSDK-SEC-0003 | Güvenlik istek sınırı aşıldı. | Kısa sürede çok fazla istek geldi. | 429 | Hayır | Bir dakika bekleyin. |
| NGSDK-SEC-0004 | Güvenlik doğrulaması (CSRF) başarısız oldu. | İstekte `X-Requested-With` başlığı yok. | 403 | Hayır | API'yi doğrudan çağırıyorsanız başlığı ekleyin. |
| NGSDK-SEC-0005 | Acil gönderim durdurma kilidi aktif; tüm giden iletişim durduruldu. | Acil durdurma açık. | 503 | Hayır | Yönetici **Sistem Yönetimi** ekranından kapatır. |

## Panel

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-UI-0001 | Sayfa verileri yüklenemedi. | Ekran verisi alınamadı. | 500 | Evet | Sayfayı yenileyin. |
| NGSDK-UI-0002 | Form işlemi tamamlanamadı. | Form reddedildi. | 400 | Hayır | Mesajda belirtilen alanı düzeltin. |
| NGSDK-UI-0003 | Rapor dışa aktarılamadı. | CSV oluşturulamadı. | 500 | Evet | Rapor yetkisini kontrol edip tekrar deneyin. |

## Veri biçimi

| Kod | Mesaj | Neden | HTTP | Tekrar | Çözüm |
|---|---|---|---|---|---|
| NGSDK-SER-0001 | JSON veri dönüştürme hatası. | İstek JSON'a çevrilemedi. | 500 | Hayır | Sürerse kayıt açıp kodu bildirin. |
| NGSDK-SER-0002 | JSON yanıt ayrıştırma hatası. | Yanıt beklenen JSON değil. | 502 | Hayır | Sürerse kayıt açıp kodu bildirin. |
| NGSDK-SER-0003 | XML yanıt ayrıştırma hatası. | XML bozuk veya yasak DTD içeriyor. | 502 | Hayır | Sürerse kayıt açıp kodu bildirin. |
