# BlessedLine

BlessedLine, Windows ve Linux için internet kullanımı ve kota sayacıdır. Ana pencere seçili bağlantının hızını ve kotasını, altındaki tablo ise ağ kullanan uygulamaları gösterir.

[English](docs/README.en.md) · [Sürüm notları](https://github.com/ugrqn/Blessed-Line-Net/releases/tag/v0.8.0-preview)

## İndir

| Windows 64 bit | Windows 32 bit | Linux |
| :--- | :--- | :--- |
| **[İndir · x64 .7z](https://github.com/ugrqn/Blessed-Line-Net/releases/download/v0.8.0-preview/BlessedLine-0.8.0-win-x64.7z)** | **[İndir · x86 .7z](https://github.com/ugrqn/Blessed-Line-Net/releases/download/v0.8.0-preview/BlessedLine-0.8.0-win-x86.7z)** | **[İndir · .tar.gz](https://github.com/ugrqn/Blessed-Line-Net/releases/download/v0.6.1-preview/BlessedLine-0.6.1-linux.tar.gz)** |
| Windows 11 / 64 bit Windows 10 | 32 bit Windows 10 | Debian ve Ubuntu önizlemesi |

Windows’ta eski sürüm açıksa bildirim alanındaki simgeden **Çıkış**’ı seç. Yeni arşivi ayıkla ve `BlessedLine.exe` dosyasını aç. İlk açılışta **Windows ile başlat** seçeneği etkindir. Oturum açıldığında sayaç tepside çalışır. Windows’un Başlangıç Uygulamaları listesinde **BlessedLine** adı ve program simgesi kullanılır. Ana pencereyi tepsi simgesinden açabilir, otomatik başlatmayı **Ayarlar** bölümünden kapatabilirsin. Linux paketinde Python 3 ve Tk gerekir. [Linux kullanım bilgileri](src/BlessedLine.Linux/README.md)

## Ekran görüntüleri

| Windows 7 Aero | XP Klasik |
| :---: | :---: |
| [![BlessedLine ana ekranı, Windows 7 Aero teması](docs/gallery/aero-dashboard.png)](docs/gallery/aero-dashboard.png) | [![BlessedLine ana ekranı, XP Klasik teması](docs/gallery/xp-dashboard.png)](docs/gallery/xp-dashboard.png) |
| Kota, bağlantı hızı ve uygulama trafiği. | XP Klasik’in Zeytin paleti. |

| Uygulama ayrıntıları | Kota uyarısı |
| :---: | :---: |
| [![BlessedLine uygulama ayrıntılarında grafik ve kota ayarları](docs/gallery/application-details.png)](docs/gallery/application-details.png) | [![BlessedLine kota uyarısı ve devam etme seçenekleri](docs/gallery/quota-warning.png)](docs/gallery/quota-warning.png) |
| Uygulamaya çift tıklayarak canlı grafiği ve sınırları aç. | Kotaya yaklaşınca kalan veriyi gör ve limit ekle. |

**Küçük panel** ekranın köşesinde hızı ve kalan kotayı gösterir.

[![BlessedLine küçük paneli](docs/gallery/mini-panel.png)](docs/gallery/mini-panel.png)

**Kullanım geçmişi** indirme ve yüklemeyi ayrı gösterir. Aynı pencerede uygulama sıralaması, ağ ve ping sekmeleri bulunur.

[![BlessedLine kullanım geçmişi](docs/gallery/usage-history.png)](docs/gallery/usage-history.png)

Görseller, örnek bir sayaçla çalışan Windows sürümünden alınır ve yeni Windows sürümlerinde otomatik yenilenir. [Görsellerin sürümü](docs/gallery/version.txt) · [Galeri iş akışı](.github/workflows/gallery.yml)

## Uygulamalar ve sayaçlar

- **Uygulamalar** açıkken etkin TCP bağlantısı olan programlar otomatik listelenir. Bir programı görmek için o programda bir sayfa aç veya indirme başlat. Windows’un verdiği dosya ya da uygulama paketi simgesi, kısa adın yanında görünür. Simge okunamıyorsa Windows’un genel uygulama simgesi kullanılır.
- Uygulama ölçümü başlangıçta otomatik açılır. Windows yönetici onayı isterse açılan sistem ekranında onayla. **Ayarlar → Ölçüm başlarken yönetici izni isteme** seçeneği onayı bir kez alır. Ölçüm yardımcısının bir kopyası Program Files’a kurulur ve sonraki açılışlarda sormadan başlar. Seçeneği kapatmak kopyayı ve görevi kaldırır. **Ayarlar → Ölçümü otomatik başlat** seçeneği başlangıç tercihini kaydeder. Veri kotası olan uygulamalar ölçümü açık tutar. Tabloda her uygulamanın anlık hızlarını ve iki yöndeki toplamını görebilirsin. Çizgi (—) ilk ölçüme kadar görünür.
- Üstteki kota **seçili bağlantıya**, uygulama tablosu Windows’un süreçlere bağlayabildiği **tüm bağlantılardaki TCP ve UDP trafiğine** dayanır. Kaynağı belirlenemeyen trafik “Atfedilemeyen” adıyla gösterilir.
- **Kotayı düzenle…** bölümünde kota ile **Uyarı payı (MB)** birlikte kaydedilir. İlk açılışta toplam kota 1.000 MB, uyarı payı 100 MB’dir. Yeni sayaçların uyarı payı 100 MB’dir. Mevcut sayaçların kaydedilmiş değeri korunur. Erken uyarıyı kapatmak için payı 0 yapabilirsin.
- Aylık kotada BlessedLine dönem içindeki hızına bakar. Kota yenilenmeden en az bir gün önce bitecek gibiyse tahmini bitiş tarihini dönem başına bir kez bildirir. Tahmin için en az üç gün ve kotanın beşte birinin kullanılmış olması gerekir. **Ayarlar → Görünüm ve bildirimler** bölümünden kapatabilirsin.
- Uyarı ve kota doldu pencereleri önde açılır. **Kullanmaya devam et**, **Kota ekle** menüsündeki +100, +200, +500 ve +1000 MB seçeneklerinden biri ya da **Wi-Fi’yi kapat** ile işlem yapabilirsin. Pencere açıkken sayaç çalışır.
- **Kota dolunca Wi-Fi’yi kapat** seçeneği kayıtlıysa yeni trafik kotayı geçtiğinde ve cihaz yetkileri izin verdiğinde bu bilgisayarın seçili Wi-Fi radyosu kapanır. Kota dolduktan sonra devam etmek veya yeterli kota eklemek radyoyu açar. Windows eski ağ profilini okumaya izin verdiyse BlessedLine aynı profile bağlanmayı dener.
- **Ayarlar…** içinde **XP Klasik** veya **Windows 7 Aero** görünümünü seçebilirsin. Pencere çerçevesi, yazı tipi ve denetimler temayla birlikte değişir. Ana pencerede uygulama listesini gizleyebilirsin. Dili Türkçe ve on ek dil arasından seçebilir, üç uyarı sesini dinleyebilirsin.

## Güncelleme

**Ayarlar → Güncellemeleri denetle** yeni sürümü GitHub’dan sorar, indirme boyutunu gösterir ve onaylarsan uygulamayı yenileyip yeniden açar. Çoğu güncelleme 1 MB’den küçüktür. İndirilen dosyaların imzası denetlenir, yeni sürüm açılmazsa önceki sürüm geri gelir. Günlük otomatik denetim aynı bölümden kapatılabilir ve onayın olmadan indirme yapmaz. Program Files’a kurulan kopyalar ve Linux sürümü uygulama içinden güncellenmez. [Yayın adımları](docs/guncelleme-yayini.md)

## Ağ kotaları ve kullanım geçmişi

- Windows’ta ağ değiştiğinde BlessedLine o ağın sayacını seçer. Evdeki iki Wi-Fi adını aynı sayaçta toplamak için ikinci ağa bağlanıp **Kullanım → Ağ** bölümünde mevcut ağı seç. **Kotayı düzenle → Sil** seçili sayacı kaldırır. Tüm sayaçları silersen ana ekrandan yeniden sayaç ekleyebilirsin.
- **Kullanım → Geçmiş** ekranında tarih aralığını ve ağı seç. Son 45 günlük aralıkta bir güne tıklayıp saatlerine inebilirsin. İndirme ve yükleme ayrı gösterilir. **CSV aktar** seçilen tarih aralığının ağ ve uygulama toplamlarını kaydeder. Ağ adları, IP adresleri ve tam dosya yolları CSV’ye eklenmez.
- **Kullanım → Uygulamalar** bugün en çok indirenleri, en çok yükleyenleri ve son bir saatin en yoğun uygulamalarını gösterir. Kapanan uygulamalar da yer alır. Benzer süreçleri gruplamak ölçüm görünümünü değiştirir. Ağ kuralları tek tek EXE dosyalarına uygulanır.
- **Kullanım → Ping** internet sunucusuna son beş dakikadaki ölçümleri, paket kaybını ve gecikme dalgalanmasını gösterir. Bağlantı sakinken ve normal kullanım yoğunlaştığında gecikmeyi karşılaştırır. İstersen hedef IP’yi değiştirebilirsin.

## Görünüm ve bildirimler

- **Ayarlar** içinde XP Klasik için **Zeytin** veya **Gümüş**, Windows 7 Aero için **Gece mavisi** seçilebilir. Her temanın paleti ayrı saklanır.
- **Kullanım → Ağ → Ağ adı ve rengi** üzerinden ağın görünen adını ve rengini ayarla. Adı boş bırakmak ağın kendi adını geri getirir. Ad ana ekranda ve mini panelde görünür. Renk, ana ekrandaki bağlantı satırına ve ağ kutusuna uygulanır.
- **Ayarlar → Görünüm ve bildirimler** mini paneldeki trafik oklarını, görev çubuğundaki kota çubuğunu ve tepsi rozetini açıp kapatır. Aynı bölümden ağ profili değişince bildirim almayı açabilir ve kota uyarısı, kota dolması ve kota kaydı seslerini ayrı ayrı seçebilirsin.
- Kota uyarısında son bir saatin ölçülen trafiğinde en çok indiren uygulama gösterilebilir. Bilgi, uygulama ölçümü ve yakın tarihli indirme kaydı olduğunda görünür.

## Uygulamaya özel denetimler

- Bir uygulamaya çift tıkla veya satır seçiliyken Enter’a bas. Son 60 örneğin grafiğini, veri kotasını (MB) ve Windows QoS yükleme sınırını (kbit/sn) görebilirsin. Veri kotası ölçülen indirme ve yükleme toplamını sayar, kota dolunca uygulamanın internetini keser. Sayaca uygulama ölçümü açıkken veri eklenir. Windows QoS sınırı yüklemeye uygulanır.
- Satırın sonundaki kilide basarak interneti kes veya geri aç. Üstteki sıfırlama simgesi BlessedLine’ın uygulama kurallarını, veri kotalarını ve QoS ayarlarını kaldırır. Windows yönetici onayı kurallar değişirken gerekebilir. Mevcut yönetici yardımcısı varsa onun yetkileri kullanılır.
- Sağ tık menüsünden uygulamayı favoriye al. Favoriler her sıralamada önce gelir ve açılışlar arasında saklanır.
- **Ayarlar → Trafik renklerini göster** açıkken indirme veya yükleme hızı 100 KB/sn’de sarıya, 1 MB/sn’de kırmızıya geçer.
- Ping, **internete** gidiş dönüş süresidir. 1.1.1.1 ve 8.8.8.8 adreslerinden hızlı yanıt vereni kullanır, ağ ping’i engelliyorsa 443 numaralı porta bağlantı süresini ölçer. Son beş ölçümün ortancası yazılır. Üzerine gelince hedef ve yerel ağ gecikmesi görünür. Pencere açıkken birkaç saniyede bir ölçüm yapılır. Yanıt yoksa çizgi görünür. **Wi-Fi bilgileri**, bağlı ağın sinyalini, kanalını, bağlantı hızlarını, IP yapılandırmasını ve Windows’un bildirdiği yakındaki ağları tıklayıp kopyalayabileceğin kutularda gösterir. Erişim noktası yayınlarsa ülke kodu ile üretici, model ve cihaz kategorisi de görünür. Ülke kodu telsiz ayarını belirtir. Windows erişim için konum izni isterse panelden ilgili ayarları açabilirsin.

Kurallar EXE yoluna göre uygulanır. Paylaşılan Windows hizmetlerinde ve ayrı EXE kimliği bulunmayan satırlarda ağ müdahalesi kapalıdır. [Doğrulama raporu](docs/dogrulama.md#blessedline-060)

## Aktif İndirmeler

Ölçüm açıkken en yoğun indirme yapan en fazla üç uygulama listenin üstünde gösterilir. Hızlar birkaç saniyeye yayılarak hesaplanır. Bir uygulama, öndekini en az 1,5 kat ve 5 saniye boyunca geçerse öne gelir, indirme durduktan yaklaşık 15 saniye sonra listeden çıkar. Ana pencerede bölümü sağındaki okla katlayabilirsin. Katlıyken başlıkta yalnızca en yoğun uygulama yazar.

## Küçük çubuk ve bildirim alanı

Küçük çubuk her zaman sade açılır. Sağındaki ok veya klavyedeki **↓** Aktif İndirmeler bölümünü gösterir, **↑** gizler. Panelin genişliği değişmez. Uygulamaların tamamı ana pencerede görünür. **–** pencereyi ekranın sağ üstünde küçük çubuğa dönüştürür. Toplam kotayı, kalan miktarı ve iki yöndeki hızı burada görebilirsin. Dişli simgesinden kotayı küçük pencereyi kapatmadan düzenleyebilirsin. **□** ana pencereye döner. **×** pencereyi bildirim alanına gizler ve sayaç çalışmaya devam eder. Saatin yanındaki **∧** altında BlessedLine simgesine çift tıklayarak geri açabilirsin. Tamamen kapatmak için simgeye sağ tıklayıp **Çıkış**’ı seç.

### Ada (Beta)

**Ayarlar → Küçük pencere → Ada (Beta)** seçilirse **–** düğmesi küçük çubuk yerine ekranın üst kenarında duran cam bir ada gösterir. Klasik çubuk varsayılan olarak kalır.

- Adaya tıklayınca kalan kota, hızlar, ping ve son bir saatte en çok veri kullanan uygulamalar açılır. Dişli simgesi kota düzenlemeyi ana pencerede açar. Esc tuşu veya başka bir yere tıklamak adayı kapatır.
- Adayı sürükleyip sola, ortaya veya sağa bırakabilirsin.
- Sağ tık menüsünden kota çubuğunu, hızı veya ikisini birden seçebilir, adayı bildirim alanına gizleyebilirsin.
- Tam ekran film, oyun ve sunumlarda ada ekrandan kalkar, çıkınca geri gelir.

Sayaç ve ayarların konumu `%LOCALAPPDATA%\BlessedLine\state.json` dosyasıdır. Ana pencerenin uygulama toplamları o ölçüm oturumuna aittir. Tarihsel toplamlar ve ölçüm kalitesi işaretleri cihazdaki `%LOCALAPPDATA%\BlessedLine\usage.db` dosyasında saklanır.

## Yerel geliştirme

Windows 11 x64 üzerinde `BlessedLine.slnx` dosyasının bulunduğu klasörü aç. `global.json` .NET SDK 10.0.404 veya aynı özellik bandındaki yeni yamaları seçer.

```powershell
git clone https://github.com/ugrqn/Blessed-Line-Net.git
cd Blessed-Line-Net
dotnet build BlessedLine.slnx -c Release
dotnet test BlessedLine.slnx -c Release --no-build
dotnet run --project src/BlessedLine.Desktop -c Release
```

Taşınabilir yayın üretmek için depo kökünde çalıştır.

```powershell
dotnet publish src/BlessedLine.Desktop -c Release -r win-x64 --self-contained true -o artifacts/win-x64/Desktop
```

Kurucu kaynağı `installer/BlessedLine.iss` dosyasındadır. [Windows kontrol listesi](docs/windows-kontrol.md) önizlemenin yerel ölçüm ve geri alma senaryolarını içerir. [Doğrulama kaydı](docs/dogrulama.md) çalıştırılan testleri, [ilk ürün planı](RetroNet_SOL_PLANI.md) yol haritasını gösterir.

[Uygulama bazlı ağ kuralları araştırması](docs/uygulama-kurallari.md) · [GitHub indirme sayfası kaynakları](site/)
