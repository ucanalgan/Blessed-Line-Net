# Doğrulama kaydı

## BlessedLine 0.7.1

Windows Server 2025 çalıştırıcısında 36 çekirdek testi ve iki mimaride 32 uygulama kontrolü geçti. x86 arşivi Windows’un 32 bit uyumluluk katmanında çalıştırıldı. Temiz açılış, önceden kaydedilen sayaç ve uygulama kurallarıyla yükseltme, tepsi, küçük panel, kota uyarısı, kota ekleme, Wi-Fi bilgileri ve uygulama sınırları kontrol edildi. [Windows paket testi](https://github.com/ugrqn/Blessed-Line-Net/actions/runs/46186500177)

Testte erişilebilirlik aracından değiştirilen görünüm seçeneklerinin kaydedilmediği görüldü. Ayarlar, işaret durumu değiştiğinde kaydedecek biçimde düzeltildi ve iki arşiv tekrar oluşturuldu. Yazılım, ses ve gösterge seçenekleri yeniden başlatıldıktan sonra tekrar denendi.

| Seçilen yenilik | Sonuç |
|---|---|
| 1. Retro paletler | XP Zeytin/Gümüş ve Aero Gece mavisi ayarlardan seçildi. XP ve Aero seçimleri ayrı saklandı. |
| 3. Ağa özel ad ve renk | Windows test ağının adı ve rengi kaydedildi. Görünen ad mini panelde doğrulandı. |
| 5. Mini trafik okları | Gerçek aktarım sırasında indirme durumunun değiştiği doğrulandı. Açma/kapatma tercihi kaydedildi. |
| 6. Görev çubuğu kotası | Açma/kapatma ayarı ve kota durumlarını üreten çekirdek mantık test edildi. |
| 10. Ağ değişimi bildirimi | Tercih kaydı test edildi. Farklı fiziksel Wi-Fi profilleri arasındaki bildirim donanım testi gerektiriyor. |
| 11. Olay başına ses | 0.7.0 ayarının taşınması, ayrı ses seçimleri, sessiz durumda önizlemenin devre dışı kalması ve önizleme düğmesi kontrol edildi. |
| 15. Kota uyarısında uygulama | Son saatteki indirme lideri ve eksik ölçüm, çekirdek testinde kontrol edildi. Ölçüm kapalıyken Windows uyarısının uygulama adı göstermediği doğrulandı. |
| 12. Tepsi durum rozeti | Eşik, kota dolması, duraklatma ve bağlantı yok durumları test edildi. Rozet tercihi kaydedildi. |

| Ölçüt | Windows x64 | Windows x86 |
|---|---:|---:|
| En yüksek BlessedLine çalışma kümesi | 95,00 MiB | 94,98 MiB |
| Canlı ölçüm + geçmiş | 94,98 MiB | 94,98 MiB |
| Canlı ölçüm + görünüm ayarları | 94,98 MiB | 94,11 MiB |
| Canlı ölçüm + küçük panel | 95,00 MiB | 94,77 MiB |
| Ana uygulama + bağlantı bekleyen yardımcı | 94,98 MiB | 94,94 MiB |
| Soğuk açılış süresi, 0.7.0 → 0.7.1 | 2.542 → 1.388 ms | 5.331 → 1.473 ms |
| Açılış RAM, 0.7.0 → 0.7.1 | 75,00 → 74,96 MiB | 74,99 → 74,98 MiB |
| Boş tepsi RAM, 0.7.0 → 0.7.1 | 74,96 → 75,00 MiB | 67,42 → 68,00 MiB |
| Boş tepsi CPU, 0.7.0 → 0.7.1 | %0,35 → %0,36 | %0,35 → %0,41 |
| QoS sırasında geçici Windows PowerShell | 100,55 MiB | 88,54 MiB |
| İndirme arşivi, 0.7.0 → 0.7.1 | 49,70 → 49,71 MB | 45,37 → 45,37 MB |
| Ayıklanmış 0.7.1 klasörü | 170,36 MB | 160,01 MB |

Karşılaştırılan sürümler her mimaride aynı çalıştırıcıda sırasıyla başlatıldı. Boşta ve canlı ölçümde çalışma kümeleri yaklaşık 100 ms arayla örneklendi. Windows’un geçici PowerShell işlemi ayrı raporlandı. Paket boyutunda 1 MB = 1.000.000 bayt.

Türkçe, İngilizce ve Arapça ayar görünümleri otomasyonla açıldı. Yeni metinler Türkçe ve İngilizce hazırlandı. Diğer dokuz dilde yeni metinler İngilizce gösterilir. Fiziksel Wi-Fi geçişi, radyo kapatma ve geri bağlanma, görev çubuğu ve tepsi çiziminin farklı Windows kabuklarında görünümü ile %125/%150 fiziksel ekran ölçekleri ek doğrulama gerektiriyor. GitHub profil güncellemesi bağlı hesabın HTTP 403 yetki yanıtına takıldı. [Sürüm notları](https://github.com/ugrqn/Blessed-Line-Net/releases/tag/v0.7.1-preview) · [Galeri](gallery/)

Yayımdan sonra iki Windows arşivi ve indirme kartları giriş gerektirmeyen bağlantılardan yeniden indirildi. Dosyaların SHA-256 değerleri yerel manifestle eşleşti. Aynı arşivden alınan altı galeri görseli kırpma, okunabilirlik ve kişisel bilgi açısından incelendi. XP penceresinde uzun bağlantı durumu üç noktayla kısalıyor. Açılır liste seçili bağdaştırıcının adını gösteriyor. [Otomatik galeri kaydı](https://github.com/ugrqn/Blessed-Line-Net/actions/runs/46186918517)

## BlessedLine 0.7.0

Her iki taşınabilir Windows arşivi Windows Server 2025 üzerinde ayıklanıp çalıştırıldı. x86 paketi Windows’un 32 bit uyumluluk katmanında çalıştı. 29 çekirdek testi ve her mimaride 32 uygulama kontrolü geçti. Windows testleri ilk açılış, eski sayaç ayarları, tepsi, küçük panel, kota uyarısı, XP Klasik ve Aero, standart kullanıcı görünümü, uygulama bazlı trafik ve kuralları kapsadı. Yeni Kullanım penceresinin metinleri Türkçe ve İngilizce hazırlandı. Diğer dokuz dil, yeni metinlerde İngilizceye döner.

Yayın adayında 32 bit WinSQLite çağrı biçimi düzeltildi. Geçmiş ekranının açılması ve gerçek bir indirme kaydının süreç kapandıktan sonra da erişilebilir kalması iki pakette yeniden doğrulandı. [Windows paket testi](https://github.com/ugrqn/Blessed-Line-Net/actions/runs/46180573885) · [WinSQLite çalışma zamanı bildirimleri](https://github.com/microsoft/win32metadata/blob/main/generation/WinSDK/RecompiledIdlHeaders/um/winsqlite/winsqlite3.h)

| Ölçüt | Windows x64 | Windows x86 |
|---|---:|---:|
| En yüksek BlessedLine çalışma kümesi | 95,00 MiB | 94,99 MiB |
| Canlı ölçüm yardımcısı ve geçmiş ekranı | 95,00 MiB | 94,99 MiB |
| Ana pencere ve bağlantı bekleyen yardımcı | 94,98 MiB | 94,98 MiB |
| Başlangıç süresi, 0.6.2 → 0.7.0 | 1.996 → 944 ms | 4.264 → 981 ms |
| Başlangıç RAM, 0.6.2 → 0.7.0 | 75,00 → 74,97 MiB | 75,00 → 75,00 MiB |
| Boş tepsi RAM, 0.6.2 → 0.7.0 | 73,12 → 74,99 MiB | 61,93 → 67,61 MiB |
| Boş tepsi CPU, 0.6.2 → 0.7.0 | %0,18 → %0,30 | %0,12 → %0,30 |
| QoS işlemi sırasında geçici Windows PowerShell | 88,52 MiB | 87,27 MiB |
| 0.6.2 indirme arşivi | 49,98 MB | 45,35 MB |
| 0.7.0 indirme arşivi | 49,70 MB | 45,37 MB |
| 0.7.0 ayıklanmış klasör | 170,34 MB | 159,98 MB |

Boşta ve canlı ölçüm senaryoları yaklaşık 100 ms aralıkla örneklendi. CPU değeri çalıştırıcının mantıksal işlemcilerine göre normalize edildi. Önceki sürüm ve yeni sürüm aynı çalıştırıcıda sırayla çalıştırıldı. Geçici Windows PowerShell işlemi, BlessedLine süreçlerinden ayrı ölçüldü. İndirme boyutları 1 MB = 1.000.000 bayt üzerinden hesaplandı.

| Yenilik | Doğrulama |
|---|---|
| 1. Ağ başına kota ve ağ eşleme | Windows test ağında eski sayaç okunup mevcut profile taşındı. İki SSID arasında geçiş ve eşleme için fiziksel Wi-Fi doğrulaması gerekiyor. |
| 2. Saatlik ve günlük geçmiş | Saatlik/günlük birleştirme çekirdek testiyle, Geçmiş sekmesi Windows arayüz testiyle kontrol edildi. |
| 4. CSV | Çekirdek testi indirme/yükleme sütunlarını, ağın yerel kimlikle temsilini ve formül başlangıçlarının temizlenmesini doğruladı. |
| 5. Uygulama grupları | Windows ekranında gruplama değiştirildi. Mevcut uygulama kural testleri aynı EXE’nin ağ erişimini doğruladı. |
| 6. En çok harcayan uygulamalar | Sıralama sekmesi açıldı. Gerçek bir indirmeden kalan uygulama toplamı süreç kapandıktan sonra yerel SQLite deposundan okundu. |
| 7. Ping, kayıp ve dalgalanma | Windows’ta Ping sekmesi açıldı. Kayıp ve dalgalanma çekirdek testinde örneklerle hesaplandı. |
| 8. Yük altında gecikme | Boşta/yüklü örnek ayrımı çekirdek testinde kontrol edildi. Gerçek gecikme farkı bağlantıya ve ağ geçidine bağlı. |
| 9. Uyarlanabilir örnekleme | Windows’ta tepsi, pencere, canlı ölçüm ve kota uyarısı akışları çalıştırıldı. Ağ olayları aktif örnekleme süresini yeniden seçiyor. |
| 10. Sınırlı geçmiş deposu | Çekirdek testi verilerin daha seyrek zaman aralıklarına taşındığını ve eski verinin temizlendiğini doğruladı. |
| 11. Ölçüm kalitesi | İşaretlerin saatlik/günlük toplamlarda korunduğu çekirdek testinde görüldü. Windows’ta kasıtlı ETW kayıt kaybı oluşturulmadı. |
| 12. Performans kapısı | İndirilen iki Windows paketinde başlangıç, boş tepsi ve gerçek ölçüm yardımcısıyla geçmiş ekranı örneklendi. |
| 13. Sayaç silme | Son sayaç Windows onay penceresinden silindi. Yeni sayaç düğmesi yeniden başlatmadan sonra da görünür kaldı. |

Fiziksel Wi-Fi ağları arasında geçiş, radyo kapatma ve geri bağlanma ve %125/%150 sistem ekran ölçekleri için doğrulama bekliyor. GitHub profil düzenlemesi bağlı hesabın HTTP 403 yetki yanıtına takıldı. [Sürüm ve sağlama toplamları](https://github.com/ugrqn/Blessed-Line-Net/releases/tag/v0.7.0-preview) · [Galeri](gallery/)

Yayımdan sonra iki Windows arşivi ve indirme kartları herkese açık bağlantılardan yeniden indirildi. SHA-256 değerleri yerel yayın manifestiyle eşleşti. Yeni paketten alınan altı galeri görseli kırpma, okunabilirlik ve ekrandaki örnek veriler için kontrol edildi. [Otomatik galeri kaydı](https://github.com/ugrqn/Blessed-Line-Net/actions/runs/46180929107)

## BlessedLine 0.6.2

Temiz Windows açılışında ana pencere açıldı. Sayaç 1.000 MB kota ve 100 MB uyarı payıyla kaydedildi. Yerel Wi-Fi kesme seçeneği kapalıydı. Windows Başlangıç klasöründeki BlessedLine kısayolunun görünen adı, simgesi, EXE hedefi ve tepsi parametresi doğrulandı. Eski Başlangıç kaydının taşınması ve Ayarlar’dan devre dışı bırakıp geri açma da test edildi.

Kota düzenleme testi, geçmiş kullanım sınırın üzerindeyken değişikliklerin Wi-Fi’yi kesmediğini, yeni bir örnek eşiği aştığında kesme koşulunun oluştuğunu doğruladı. Wi-Fi bilgileri penceresi çalıştırıcıda açıldı. Ülke kodu ve cihaz bilgisi ayrıştırıcısı örnek radyo verisiyle, eksik veri durumları da kesik örneklerle test edildi. Windows çalıştırıcısında fiziksel Wi-Fi olmadığı için gerçek radyo kapatma, modem veya telefon davranışı ve yakındaki ağların yayını donanım testi gerektiriyor. [Microsoft WLAN verileri](https://learn.microsoft.com/en-us/windows/win32/api/wlanapi/ns-wlanapi-wlan_bss_entry)

Her iki paketle 32 Windows kontrolü geçti. 26 çekirdek testi, Win7 teması, küçük panel ve 11 dilde açılış kontrolleri tamamlandı. Tarayıcıda 11 dilin mobil yerleşimi ve indirme hedefleri doğrulandı. GitHub Releases’ten yeniden indirilen dosyaların SHA-256 değerleri yerel dosyalarla eşleşti. [Windows paket testi](https://github.com/ugrqn/Blessed-Line-Net/actions/runs/45502103227)

| Örneklenen çalışma kümesi | Windows x64 | Windows x86 |
|---|---:|---:|
| Ana pencere ve bağlantı bekleyen yardımcı, en yüksek toplam | 94,95 MiB | 94,97 MiB |
| Tepsi, otomatik uygulama ölçümü açık, üç örneğin ortancası | 74,9 MiB | 72,7 MiB |

Ana pencere ve yardımcı için 25 örnek 100 ms arayla alındı. Windows güvenlik duvarı veya QoS kuralı yazımında kısa süreli ayrı bir PowerShell işlemi kullanır.

## BlessedLine 0.6.1

Windows’ta uygulama yolları yalnız aynı Windows hesabının işlemlerinden alınır. Yönetici yardımcısı, bağlanan sürecin kimliğini, oturumunu ve yürütülebilir dosya yolunu kontrol eder. Yerel kanalın erişim listesi oturum sahibinin hesabıyla sınırlıdır. Mesaj boyutları her yönde sınırlanır. Dış adrese otomatik ping yerine seçili bağlantının yerel ağ geçidi ölçülür.

Windows ve Linux ayar kayıtları boyut sınırı ve atomik dosya değişimi kullanır. Linux ayar dizininin ve yeni dosyaların izinleri kullanıcıyla sınırlıdır. GitHub Actions sürümleri commit kimliklerine sabitlendi, Git kimlik bilgilerinin çalıştırıcının checkout’unda kalması kapatıldı ve doğrudan ve dolaylı NuGet bağımlılıkları tarandı. Tarama, kullanılan kaynaktan bilinen güvenlik açığı bildirmedi. [Güvenlik politikası](../SECURITY.md)

Windows kaynak testleri iki ayrı çalıştırmada geçti. Standart kullanıcı görünümü, ölçüm, kota, güvenlik duvarı kuralları, tepsi ve farklı diller çalıştırıldı. Yardımcı süreç, başka bir yürütülebilir dosyaya ait kanalı ölçüm verisi göndermeden kapattı. Linux yayın dosyalarıyla 11 dilde arayüz, kota ve Wi-Fi komut çağrısı testleri geçti. Linux test işleminin en yüksek RSS değeri 30,0 MiB idi. [Windows kaynak testi](https://github.com/ugrqn/Blessed-Line-Net/actions/runs/45425403560)

23 çekirdek testi ve 32 uygulama kontrolü her iki Windows paketinde geçti. Arşivler GitHub Releases’ten yeniden indirildi ve SHA-256 değerleri karşılaştırıldı. Her iki EXE’nin Authenticode sonucu `NotSigned`. [Windows paket testi](https://github.com/ugrqn/Blessed-Line-Net/actions/runs/45425975992) · [Arşivler ve SHA-256](https://github.com/ugrqn/Blessed-Line-Net/releases/tag/v0.6.1-preview)

| Örneklenen çalışma kümesi | Windows x64 | Windows x86 |
|---|---:|---:|
| Ana pencere ve bağlantı bekleyen yardımcı, en yüksek toplam | 94,97 MiB | 94,94 MiB |
| Tepsi, otomatik uygulama ölçümü açık, üç örneğin ortancası | 73,0 MiB | 67,3 MiB |

Windows çalışma kümesi hedefleri ana süreç için 75 MiB ve yardımcı için 20 MiB. Örneklenen toplam ana pencereyi ve bağlantı bekleyen yardımcıyı kapsar. Güvenlik duvarı veya QoS kuralı yazılırken Windows kısa süreli ayrı bir PowerShell işlemi çalıştırır.

## BlessedLine 0.6.0

Windows Server 2025 üzerinde 23 çekirdek testi ve 32 uygulama kontrolü çalıştı. Gerçek indirmede veri kotasının seçili EXE’nin bağlantısını kestiği, başka bir işlemin internet erişiminin sürdüğü ve satırdaki kilitle bağlantının geri açıldığı doğrulandı. Sıfırlama, BlessedLine’ın güvenlik duvarı ve QoS kurallarını temizledi. İlgisiz test kuralı korundu. [Windows kaynak testi](https://github.com/ugrqn/Blessed-Line-Net/actions/runs/45408926770)

Çift tıklamayla açılan canlı grafik, favori kaydı ve sıralaması, trafik renklerinin kapatılması, ping alanı ve Wi-Fi bilgi ekranı denetlendi. QoS yükleme kuralının Windows’a doğru EXE yolu ve 1.500 kbit/sn değeriyle yazıldığı görüldü. QoS doğrulaması kural kaydını kapsadı. Wi-Fi doğrulaması çalıştırıcıda ekran ve tarama denetimleriyle sınırlıydı. Fiziksel radyo, yakın ağ sinyali ve yeniden bağlanma için fiziksel bir Wi-Fi bağdaştırıcısı gerekir.

İndirilen x64 ve x86 arşivlerine aynı 32 kontrol uygulandı. Ayrıca Windows başlangıcı, tepsi ve küçük panel, Aero başlık köşesi, kota uyarıları, iki gerçek sürece veri atfı, standart kullanıcı yardımcısı ve 11 dilde açılış geçti. x86 paketi Windows’un 32 bit uyumluluk katmanında çalıştırıldı. [Windows paket testi](https://github.com/ugrqn/Blessed-Line-Net/actions/runs/45409549648)

| Çalışma kümesi | Windows x64 | Windows x86 |
|---|---:|---:|
| Ana pencere ve ayrı yetki yardımcısı, örneklenen en yüksek toplam | 97,97 MiB | 97,99 MiB |
| Tepsi, otomatik uygulama ölçümü açık | 71,8 MiB | 66,8 MiB |
| Tepsi, uygulama ölçümü kapalı | 65,0 MiB | 56,2 MiB |

Ana pencere ve yardımcı için 25 örnek 100 ms arayla alındı. Tepsi değerleri üç ölçümün ortancasıdır. Windows kural yazımında kısa süreli ayrı bir PowerShell işlemi çalışır.

İki Windows arşivi 7-Zip bütünlük testini geçti. GitHub Releases’ten indirilen arşiv ve indirme kartlarının SHA-256 değerleri yerel dosyalarla eşleşti. EXE Authenticode sonucu `NotSigned`. [Sürüm ve SHA-256 listesi](https://github.com/ugrqn/Blessed-Line-Net/releases/tag/v0.6.0-preview)

## BlessedLine 0.5.0

Windows paket testleri Win7 başlığının sol üst pikselini, otomatik ölçümle canlı süreç trafiğini, Windows başlangıç kaydını ve standart kullanıcı yardımcı kanalını kontrol etti. Tepsi modunda erken uyarı ve kota doldu pencerelerinin üstte olduğu doğrulandı. +200 MB ile seçili kota arttı, devam et seçimi pencereyi kapattı ve 150 MB uyarı payı formdan kaydedildi. 23 çekirdek testi geçti. [Windows paket testi](https://github.com/ugrqn/Blessed-Line-Net/actions/runs/45393548644)

### Tepsi başlangıcında RAM

Windows Server 2025 yönetici oturumunda üç örneğin ortancası ölçüldü. Otomatik ölçüm açıkken bu oturum tek süreçte ETW kullanır. Windows standart kullanıcı için ayrı yardımcı süreç açarsa toplam bellek kullanımı farklı olabilir.

| Paket | 0.4.1 ölçüm kapalı | 0.5.0 ölçüm kapalı | 0.5.0 otomatik ölçüm |
|---|---:|---:|---:|
| x64 çalışma kümesi | 63,8 MiB | 63,5 MiB | 71,3 MiB |
| x86 çalışma kümesi | 54,9 MiB | 55,1 MiB | 66,3 MiB |
| x64 özel bayt | 15,2 MiB | 15,3 MiB | 19,8 MiB |
| x86 özel bayt | 13,9 MiB | 13,7 MiB | 22,4 MiB |

Wi-Fi geri dönüşü, radyoyu açtıktan sonra yakalanabilen önceki Windows ağına bağlanmayı dener. Windows test çalıştırıcılarında fiziksel Wi-Fi bağdaştırıcısı ve kayıtlı ağ olmadığı için gerçek ağdan ayrılma ve yeniden bağlanma adımı donanım üzerinde doğrulanamadı. [Donanım kontrolü](windows-kontrol.md) · [Windows WLAN bağlantı API’si](https://learn.microsoft.com/windows/win32/api/wlanapi/ns-wlanapi-wlan_connection_parameters)

## BlessedLine 0.4.1

Yüklenen ICO’nun orijinal 256 piksel karesi x64 ve x86 EXE kaynaklarında bayt düzeyinde doğrulandı. Simge dosyası ayrıca küçük görev çubuğu ve bildirim alanı boyutları için 16–64 piksel kareler içerir. Windows testi mini penceredeki simgeyi, başlangıç kayıt defteri değerini, açılışı kapatıp tekrar açmayı, penceresiz ağ ölçümünü ve ikinci EXE çalıştırmasının mevcut pencereyi açmasını doğruladı. [Windows paket testi](https://github.com/ugrqn/Blessed-Line-Net/actions/runs/45386216755)

Windows Server 2025 üzerinde 0.4.0 uygulamasında ana pencere açıldı ve tepsiye gizlendi. 0.4.1 doğrudan tepside başlatıldı. Her süreç için üç ölçümün ortanca değeri kullanıldı. Çalışma kümesi o anda RAM’de bulunan sayfaları, özel baytlar ise sürecin kendi ayırdığı belleği gösterir.

| Paket | 0.4.0 çalışma kümesi | 0.4.1 çalışma kümesi | 0.4.0 özel bayt | 0.4.1 özel bayt |
|---|---:|---:|---:|---:|
| x64 | 146,8 MiB | 64,1 MiB | 55,7 MiB | 15,4 MiB |
| x86 | 129,7 MiB | 55,2 MiB | 54,4 MiB | 13,6 MiB |

İki Windows paketi de 21 çekirdek testini, çekirdek ağ ölçümü ve arayüz testlerini geçti. Oturum açılışında kullanılan kayıt doğrulandı ve kayıtlı komut test ortamında çalıştırıldı.

7-Zip her iki Windows arşivinin bütünlüğünü doğruladı. GitHub’dan indirilen paketlerin SHA-256 değerleri yerel paketlerle eşleşti. [Arşivler ve SHA-256 listesi](https://github.com/ugrqn/Blessed-Line-Net/releases/tag/v0.4.1-preview)

## BlessedLine 0.4.0

Windows kaynak derlemesi 21 birim testiyle birlikte geçti. Windows çalıştırıcısında ana ve mini pencere, mini panelden 1.234,5 MB kotanın yazılması, tepsiden dönüş, Aero tercihi, 11 dilde açılış, iki süreçte canlı trafik atfı ve standart kullanıcıda bağlantı listesi kontrol edildi. [Windows doğrulaması](https://github.com/ugrqn/Blessed-Line-Net/actions/runs/45377940525)

Kota tetikleyici testleri mevcut kotanın aşılması, sınırı yeni geçme, sayaç duraklatma ve farklı bağdaştırıcıyı kapsamaktadır. GitHub Windows çalıştırıcısında fiziksel Wi-Fi radyosu yoktur. Radyo kapanması ve açılmasının donanımdaki sonucu [Windows kontrol listesinde](windows-kontrol.md) yer alır.

Debian 13 üzerinde Linux arşivinden başlatılan Tk arayüzü, yerel ağ bağdaştırıcısı, mini panel ve 11 dil kontrolüyle açıldı. NetworkManager kapatma ve açma komutlarının çağrılması testte taklit edildi. Aynı Linux ortamında Chromium ile indirme sayfasının 11 dilinde tarayıcı diline göre açılış, Arapça ve Urduca sağdan sola yön, mobil yerleşim, dil değiştirme ve üç bağlantının hedefi kontrol edildi.

Her iki Windows paketi de Windows Server 2025 x64 çalıştırıcısında arşivden ayıklandı ve EXE üzerinden aynı arayüz, 11 dil ve trafik testlerini geçti. x86 programı Windows’un 32 bit uyumluluk katmanında çalıştırıldı. Her iki arşiv 7-Zip bütünlük testini geçti. GitHub Releases’ten indirilen Windows, Linux ve indirme sayfası paketlerinin SHA-256 değerleri yerel paketlerle eşleşti. [Windows paket testi](https://github.com/ugrqn/Blessed-Line-Net/actions/runs/45378388914) [Sürüm](https://github.com/ugrqn/Blessed-Line-Net/releases/tag/v0.4.0-preview)

## BlessedLine 0.3.0

Windows Server 2025 x64 çalıştırıcısında 15 birim testi geçti. WPF uygulaması açıldı. 550 × 550 ana pencere 304 × 123 küçük çubuğa geçti, ana boyutuna döndü ve × ile tepsiye gizlendi. EXE ikinci defa çalıştırılınca aynı pencere açıldı. Ayarlardan Windows 7 Aero seçildi ve tercih diske yazıldı. [Windows test kaydı](https://github.com/ugrqn/Blessed-Line-Net/actions/runs/45296969597)

Standart kullanıcı belirteciyle çalışan pencerede, yönetici izni öncesinde etkin bir curl bağlantısı listelendi. Yönetici oturumunda eşzamanlı curl ve PowerShell indirmeleri ayrı satırlarda görüldü. Ayrı ölçüm yardımcısı kendi yerel kanalından bir PowerShell aktarımı için 60.225 alınan bayt bildirdi. Bu sayı testte örneklenen aktarım dilimine aittir. Aynı 15 birim testi Linux’ta da geçti. Fiziksel Windows 11 masaüstünde bildirimlerin görünmesi ve mağaza uygulamalarının kendilerine özgü simgeleri elle kontrol edilebilir. [Windows kontrol listesi](windows-kontrol.md)

Taşınabilir arşiv 49.803.566 bayt, açılmış dosyalar 169.634.617 bayttır. 7-Zip bütünlük denetimi geçti. SHA-256 değeri `7ede62873178a5a914171dd2004be757b7d28aae61344f1d99aa05239f75bcdc`.

Arayüz Microsoft’un WPF Luna ve Aero tema kaynaklarını kullanır. Sistem simgeleri kurulu Windows sürümünün Shell kitaplığından gelir. Etkin TCP bağlantıları süreç kimlikleriyle eşleştirilir. Dosya simgesi Windows Shell’den, paketlenmiş uygulamaların simgeleri Windows’un AppsFolder kaydından alınır. [Microsoft TCP tablosu](https://learn.microsoft.com/en-us/windows/win32/api/iphlpapi/nf-iphlpapi-getextendedtcptable) · [Sistem simgeleri](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shgetstockiconinfo) · [Uygulama simgesi](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-ishellitemimagefactory-getimage)

## BlessedLine 0.2.0

Debian x64 ve .NET SDK 10.0.404 ile Release çözüm derlemesi 0 uyarı ve 0 hatayla tamamlandı. 15 xUnit testi geçti. Testler kota eşiğini, tek limit bildirimini, kota uzatmayı, duraklatmayı, Türkçe veri birimlerini, monotonik ölçüm aralıklarını, bağdaştırıcı değişiminde referans yenilemeyi ve duvara yaklaşan kullanım göstergesinin sınırlarını kapsar.

`dotnet publish` ile çalışma zamanı içeren `win-x64` yayın üretildi. `BlessedLine.exe`, x64 Windows GUI yürütülebilir dosyası olarak doğrulandı. Uygulama ve filtreleme uygulama süreciyle sınırlıdır. Kurucu kaynağı güncellendi, kurucu derlenmedi.

[Windows çalıştırıcısında](https://github.com/ugrqn/Blessed-Line-Net/actions/runs/45290725637) aynı kaynaklar derlendi ve 15 test geçti. WPF uygulaması açıldı. Ana panel 568 × 568, mini panel 365 × 234 ölçüldü ve ana panele dönüş kontrol edildi. Yönetici oturumundaki gerçek TCP trafiği `curl` ve PowerShell için ayrı satırlara yazıldı. Başka DPI değerleri, UDP/IPv6, ses çıkışı ve WFP kota engeli ile kurtarma [Windows kontrol listesindeki](windows-kontrol.md) sonraki deneylerdir.

7z arşivi bütünlük testinden geçti. İndirilen arşiv 44.709.485 bayt, açılmış dosyalar 153.502.667 bayttır. Arşivin SHA-256 değeri `4b9a6d6089f0b6ffff0b5435d79c2c5ca6d1d4e6e6b681536a0f142f29f135b3` olarak ölçüldü.

## RetroNet Control 0.1.0

2026-11-23, Debian 13 x64. .NET SDK 10.0.404 yerel `/tmp/retronet-dotnet` konumuna kuruldu. Başlangıçta sistem `dotnet` komutu yoktu.

| İşlem | Sonuç |
|---|---|
| Core Release derleme | Başarılı, 0 uyarı ve 0 hata |
| WPF Release çapraz derleme | Başarılı, 0 uyarı ve 0 hata |
| xUnit kota testleri | 5 geçti, 0 başarısız |
| win-x64 self-contained publish | Başarılı, `artifacts/win-x64/Desktop` |
| Taşınabilir ZIP | 402 dosya, yayın 146.452.424 bayt, ZIP 62.963.094 bayt |
| Windows 11 üzerinde başlatma, ağ ölçümü, DPI ve kurulum | Beklemede, Windows ortamı yok |
| ETW uygulama atfı, servis, IPC, SQLite, WFP engelleme ve kurtarma | Henüz uygulanmadı |

Bu paket, faz 1'in masaüstü önizleme dilimidir. Kotalar yalnızca bildirim üretir. Bağdaştırıcı seçimi tek adaptörle sınırlıdır. Oturum toplamı uygulama açıldığında sıfırdan başlar. Sayaçlar kaydedilir ancak uygulama kapalıyken tüketim toplanmaz. Inno Setup kaynağı hazırdır, kurucu derlenmemiştir. İmza yoktur.

ZIP SHA-256: `f9acd44b7dbfdab376bed324a85c7de7de75c3b3e5de4c42e76c15605a5bcbd6`.

GitHub’a aktarım için hazırlanan çözüm Debian üzerinde Release modunda yeniden derlendi. Derleme 0 uyarı ve 0 hatayla tamamlandı. Beş kota testi yeniden geçti. Sürüm varlığı olarak kullanılan taşınabilir ZIP’in bütünlüğü ve SHA-256 değeri tekrar doğrulandı.
