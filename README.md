<div align="center">

<a href="https://github.com/ugrqn/Blessed-Line-Net/releases/tag/v0.8.1-preview"><img src="docs/gallery/hero-tr.webp" alt="BlessedLine: cam ada açılıp kalan kotayı, hızları ve en çok veri kullanan uygulamaları gösteriyor" width="100%"></a>

<a href="https://github.com/ugrqn/Blessed-Line-Net/releases/download/v0.8.1-preview/BlessedLine-0.8.1-Setup-x64.exe"><img src="docs/gallery/indir-kurulum.svg" alt="Windows Setup x64" height="58"></a> <a href="https://github.com/ugrqn/Blessed-Line-Net/releases/download/v0.8.1-preview/BlessedLine-0.8.1-win-x64.7z"><img src="docs/gallery/indir-tasinabilir.svg" alt="Windows x64 .7z" height="58"></a> <a href="https://github.com/ugrqn/Blessed-Line-Net/releases/download/v0.8.1-preview/BlessedLine-0.8.1-win-x86.7z"><img src="docs/gallery/indir-x86.svg" alt="Windows x86 .7z" height="58"></a> <a href="https://github.com/ugrqn/Blessed-Line-Net/releases/download/v0.6.1-preview/BlessedLine-0.6.1-linux.tar.gz"><img src="docs/gallery/indir-linux.svg" alt="Linux .tar.gz" height="58"></a>

<sub><b>0.8.1</b> · Windows 10 / 11 · 11 dil / languages</sub>

</div>

<details>
<summary><b>English</b> · click to read in English</summary>

### See where your data goes

BlessedLine is an internet usage and quota monitor for Windows. One window shows your speed, the quota you have left and which application is using the data. It warns you before the quota runs out and can turn Wi-Fi off when it does.

<img src="docs/gallery/en/island.webp" align="right" width="46%" alt="The open Island (Beta) with the remaining quota, speeds and the applications of the last hour">

#### Island <sup>Beta</sup>

A glass island that stays at the top of the screen while BlessedLine is minimized. Click it and it pours open to show the remaining quota, speeds, ping and the busiest applications of the last hour.

- Drag it to the left, middle or right.
- Right-click it for the quota bar, the speed or both.
- It leaves the screen during full-screen films and games.

**Settings → Minimized window → Island (Beta)**

<br clear="right">

#### What it does

- **Keeps track of your quota.** Every network has its own counter, renewed daily, monthly or by hand.
- **Warns you early.** If a monthly quota is on course to run out before it renews, you get the estimated date.
- **Tells applications apart.** See live what each program downloads and uploads.
- **Gives you control.** Cut one application’s internet access, or set a data quota or an upload cap for it.
- **Remembers.** Usage by day and hour stays on your device and can be exported as CSV.

| | |
| :---: | :---: |
| <img src="docs/gallery/en/aero.webp" alt="Windows 7 Aero"> | <img src="docs/gallery/en/xp.webp" alt="XP Classic, Olive palette"> |
| Windows 7 Aero | XP Classic, Olive palette |
| <img src="docs/gallery/en/details.webp" alt="Live traffic and limits of an application"> | <img src="docs/gallery/en/history.webp" alt="Usage history by day"> |
| Live traffic and limits of an application | Usage history by day |

<div align="center"><img src="docs/gallery/en/small.webp" width="60%" alt="Classic small bar and quota warning"><br>Classic small bar and quota warning</div>

<br>

<sub>Pictures come from version 0.8.1 with sample data.</sub>

#### Getting started

1. Download and open the **setup program**. It does not ask for administrator permission. To use BlessedLine without installing it, extract the portable package and open `BlessedLine.exe`.
2. Windows may show an “Unknown publisher” warning because the program is not yet signed with a code-signing certificate. Choose **More info → Run anyway** to continue.
3. Enter your quota under **Edit quota…**. Windows may ask for administrator approval to measure applications.
4. The app starts in Turkish. Pick your language under **Ayarlar… → Dil** (Settings → Language).

From 0.8.0, **Settings → Check for updates** is enough. If an older version is running, choose **Exit** from its notification area icon first. The Linux preview needs Python 3 and Tk: [Linux instructions](src/BlessedLine.Linux/README.md)

#### User guide

<details>
<summary>Counters, applications and ping</summary>

- Track total traffic and the remaining quota on the selected connection. Windows requests per-app measurement at startup. Approve the Windows administrator prompt when required. You can turn measurement off from Settings.
- On Windows, turn on **Turn off Wi-Fi at quota** and approve the administrator prompt. The topmost warning offers a configurable warning threshold, continued use and four quick quota extensions. If the app switched Wi-Fi off, continuing or adding enough quota restores the radio and tries the previous Windows Wi-Fi profile when it is available.
- Use the small window to see the total and remaining quota and edit the limit. Change your language or theme in **Settings**.

- Double-click an application for live traffic, a transfer quota and its Windows QoS upload cap. The row icon toggles Internet access. Right-click to pin favorites and use Settings to toggle traffic colors.
- Ping is the round trip to the Internet. It uses the faster of 1.1.1.1 and 8.8.8.8, times a connection to port 443 when the network blocks ping, and shows the median of the last five answers. Hover to see the target and the local network latency. The Wi-Fi panel shows connection and nearby network details when Windows supplies them.

</details>

<details>
<summary>Usage history and per-network quotas</summary>

- Windows switches to the matching quota when the active network changes. To share one counter between two Wi-Fi names, join the second network and link it to the existing profile under **Usage → Network**. Use **Edit quota → Delete** to remove a counter. You can create a new one from the dashboard after deleting them all.
- **Usage → History** shows download and upload separately. Select a day in the last 45 days to see its hourly traffic. **Export CSV** saves totals for the selected dates. The CSV excludes network names, IP addresses and full file paths.
- **Usage → Applications** ranks today’s uploads and downloads or the last hour’s busiest apps. Closed apps still appear. You can group related processes in the measurement view. App rules continue to apply to individual executables.
- **Usage → Ping** shows five minutes of Internet latency, loss and jitter. Compare idle latency with latency during normal use, or supply a different target IP.

</details>

<details>
<summary>Appearance and notifications</summary>

- In **Settings**, XP Classic offers **Olive** and **Silver** and Windows 7 Aero offers **Midnight blue**. Each theme remembers its selected palette.
- Under **Usage → Network**, set the active network’s display name and color. Clear the display name to use the network’s own name again. The mini panel shows the display name.
- Choose **Settings → Minimized window → Island (Beta)** to replace the mini panel with a glass island at the top edge of the screen. Click it for the remaining quota, speeds, ping and the busiest applications of the last hour, drag it to the left, middle or right, and right-click it for its options. It leaves the screen during full-screen films, games and presentations. The classic bar stays the default.
- **Settings → Appearance and notifications** controls mini panel traffic arrows, taskbar quota progress and the notification area badge. Enable the optional alert for network profile changes and choose separate sounds for low quota, reached quota and a saved quota.
- The quota alert can show the top downloader in the last hour of measured application traffic when recent download data is available.

</details>

<details>
<summary>Build it yourself</summary>

Open the folder that contains `BlessedLine.slnx` on Windows 11 x64. `global.json` selects .NET SDK 10.0.404 or a newer patch in the same band.

```powershell
git clone https://github.com/ugrqn/Blessed-Line-Net.git
cd Blessed-Line-Net
dotnet build BlessedLine.slnx -c Release
dotnet test BlessedLine.slnx -c Release --no-build
dotnet run --project src/BlessedLine.Desktop -c Release
```

</details>

</details>

<details open>
<summary><b>Türkçe</b> · açıklamaları gizlemek için tıkla</summary>

### İnternetin nereye gittiğini gör

BlessedLine, Windows için internet ve kota sayacıdır. Hızını, kalan kotanı ve veriyi hangi uygulamanın kullandığını tek pencerede gösterir. Kota dolmadan uyarır; istersen dolunca Wi-Fi’yi kapatır.

<img src="docs/gallery/tr/island.webp" align="right" width="46%" alt="Ada (Beta) açıkken kalan kota, hızlar ve son bir saatin uygulamaları">

#### Ada <sup>Beta</sup>

Küçülttüğünde ekranın üstünde duran cam bir ada. Tıklayınca damla gibi açılır; kalan kotayı, hızları, ping’i ve son bir saatte en çok veri kullananları gösterir.

- Sola, ortaya veya sağa sürükle.
- Sağ tıkla: kota çubuğu, hız ya da ikisi.
- Tam ekran film ve oyunlarda ekrandan kalkar.

**Ayarlar → Küçük pencere → Ada (Beta)**

<br clear="right">

#### Ne işe yarar?

- **Kotanı takip eder.** Her ağın kendi sayacı vardır. Günlük, aylık ya da elle yenilenen kota kurabilirsin.
- **Erkenden uyarır.** Aylık kota bu hızla erken bitecekse tahmini tarihi söyler.
- **Uygulamaları ayırır.** Hangi programın ne kadar indirdiğini ve yüklediğini canlı gösterir.
- **Denetim verir.** Bir uygulamanın internetini kesebilir, veri kotası veya yükleme sınırı koyabilirsin.
- **Geçmişi tutar.** Gün gün ve saat saat kullanım cihazında kalır, istersen CSV olarak kaydedersin.

| | |
| :---: | :---: |
| <img src="docs/gallery/tr/aero.webp" alt="Windows 7 Aero"> | <img src="docs/gallery/tr/xp.webp" alt="XP Klasik, Zeytin paleti"> |
| Windows 7 Aero | XP Klasik, Zeytin paleti |
| <img src="docs/gallery/tr/details.webp" alt="Uygulamanın canlı trafiği ve sınırları"> | <img src="docs/gallery/tr/history.webp" alt="Gün gün kullanım geçmişi"> |
| Uygulamanın canlı trafiği ve sınırları | Gün gün kullanım geçmişi |

<div align="center"><img src="docs/gallery/tr/small.webp" width="60%" alt="Klasik küçük çubuk ve kota uyarısı"><br>Klasik küçük çubuk ve kota uyarısı</div>

<br>

<sub>Görseller 0.8.1 sürümünden, örnek verilerle hazırlandı.</sub>

#### Başlarken

1. **Kurulum programını** indir ve aç. Yönetici izni istemez. Kurmadan kullanmak istersen taşınabilir paketi ayıklayıp `BlessedLine.exe` dosyasını aç.
2. Windows “Bilinmeyen yayımcı” uyarısı gösterebilir, çünkü program henüz kod imzalama sertifikasıyla imzalanmıyor. **Ek bilgi → Yine de çalıştır** ile devam edebilirsin.
3. Kotanı **Kotayı düzenle…** ile yaz. Uygulama ölçümü için Windows yönetici onayı isteyebilir.

0.8.0 kullanıyorsan **Ayarlar → Güncellemeleri denetle** yeterli. Daha eski bir sürüm açıksa önce bildirim alanındaki simgeden **Çıkış**’ı seç. Linux önizlemesi Python 3 ve Tk ister: [Linux kullanım bilgileri](src/BlessedLine.Linux/README.md)

#### Kullanım kılavuzu

<details>
<summary>Uygulamalar ve sayaçlar</summary>

- **Uygulamalar** açıkken etkin TCP bağlantısı olan programlar otomatik listelenir. Bir programı görmek için o programda bir sayfa aç veya indirme başlat. Windows’un verdiği dosya ya da uygulama paketi simgesi, kısa adın yanında görünür. Simge okunamıyorsa Windows’un genel uygulama simgesi kullanılır.
- Uygulama ölçümü başlangıçta otomatik açılır. Windows yönetici onayı isterse açılan sistem ekranında onayla. **Ayarlar → Ölçüm başlarken yönetici izni isteme** seçeneği onayı bir kez alır. Ölçüm yardımcısının bir kopyası Program Files’a kurulur ve sonraki açılışlarda sormadan başlar. Seçeneği kapatmak kopyayı ve görevi kaldırır. **Ayarlar → Ölçümü otomatik başlat** seçeneği başlangıç tercihini kaydeder. Veri kotası olan uygulamalar ölçümü açık tutar. Tabloda her uygulamanın anlık hızlarını ve iki yöndeki toplamını görebilirsin. Çizgi (—) ilk ölçüme kadar görünür.
- Üstteki kota **seçili bağlantıya**, uygulama tablosu Windows’un süreçlere bağlayabildiği **tüm bağlantılardaki TCP ve UDP trafiğine** dayanır. Kaynağı belirlenemeyen trafik “Atfedilemeyen” adıyla gösterilir.
- **Kotayı düzenle…** bölümünde kota ile **Uyarı payı (MB)** birlikte kaydedilir. İlk açılışta toplam kota 1.000 MB, uyarı payı 100 MB’dir. Yeni sayaçların uyarı payı 100 MB’dir. Mevcut sayaçların kaydedilmiş değeri korunur. Erken uyarıyı kapatmak için payı 0 yapabilirsin.
- Aylık kotada BlessedLine dönem içindeki hızına bakar. Kota yenilenmeden en az bir gün önce bitecek gibiyse tahmini bitiş tarihini dönem başına bir kez bildirir. Tahmin için en az üç gün ve kotanın beşte birinin kullanılmış olması gerekir. **Ayarlar → Görünüm ve bildirimler** bölümünden kapatabilirsin.
- Uyarı ve kota doldu pencereleri önde açılır. **Kullanmaya devam et**, **Kota ekle** menüsündeki +100, +200, +500 ve +1000 MB seçeneklerinden biri ya da **Wi-Fi’yi kapat** ile işlem yapabilirsin. Pencere açıkken sayaç çalışır.
- **Kota dolunca Wi-Fi’yi kapat** seçeneği kayıtlıysa yeni trafik kotayı geçtiğinde ve cihaz yetkileri izin verdiğinde bu bilgisayarın seçili Wi-Fi radyosu kapanır. Kota dolduktan sonra devam etmek veya yeterli kota eklemek radyoyu açar. Windows eski ağ profilini okumaya izin verdiyse BlessedLine aynı profile bağlanmayı dener.
- **Ayarlar…** içinde **XP Klasik** veya **Windows 7 Aero** görünümünü seçebilirsin. Pencere çerçevesi, yazı tipi ve denetimler temayla birlikte değişir. Ana pencerede uygulama listesini gizleyebilirsin. Dili Türkçe ve on ek dil arasından seçebilir, üç uyarı sesini dinleyebilirsin.

</details>

<details>
<summary>Aktif İndirmeler</summary>

Ölçüm açıkken en yoğun indirme yapan en fazla üç uygulama listenin üstünde gösterilir. Hızlar birkaç saniyeye yayılarak hesaplanır. Bir uygulama, öndekini en az 1,5 kat ve 5 saniye boyunca geçerse öne gelir, indirme durduktan yaklaşık 15 saniye sonra listeden çıkar. Ana pencerede bölümü sağındaki okla katlayabilirsin. Katlıyken başlıkta yalnızca en yoğun uygulama yazar.

</details>

<details>
<summary>Küçük çubuk, ada ve bildirim alanı</summary>

Küçük çubuk her zaman sade açılır. Sağındaki ok veya klavyedeki **↓** Aktif İndirmeler bölümünü gösterir, **↑** gizler. Panelin genişliği değişmez. Uygulamaların tamamı ana pencerede görünür. **–** pencereyi ekranın sağ üstünde küçük çubuğa dönüştürür. Toplam kotayı, kalan miktarı ve iki yöndeki hızı burada görebilirsin. Dişli simgesinden kotayı küçük pencereyi kapatmadan düzenleyebilirsin. **□** ana pencereye döner. **×** pencereyi bildirim alanına gizler ve sayaç çalışmaya devam eder. Saatin yanındaki **∧** altında BlessedLine simgesine çift tıklayarak geri açabilirsin. Tamamen kapatmak için simgeye sağ tıklayıp **Çıkış**’ı seç.

**Ada (Beta)**

**Ayarlar → Küçük pencere → Ada (Beta)** seçilirse **–** düğmesi küçük çubuk yerine ekranın üst kenarında duran cam bir ada gösterir. Klasik çubuk varsayılan olarak kalır.

- Adaya tıklayınca kalan kota, hızlar, ping ve son bir saatte en çok veri kullanan uygulamalar açılır. Dişli simgesi kota düzenlemeyi ana pencerede açar. Esc tuşu veya başka bir yere tıklamak adayı kapatır.
- Adayı sürükleyip sola, ortaya veya sağa bırakabilirsin.
- Sağ tık menüsünden kota çubuğunu, hızı veya ikisini birden seçebilir, adayı bildirim alanına gizleyebilirsin.
- Tam ekran film, oyun ve sunumlarda ada ekrandan kalkar, çıkınca geri gelir.

Sayaç ve ayarların konumu `%LOCALAPPDATA%\BlessedLine\state.json` dosyasıdır. Ana pencerenin uygulama toplamları o ölçüm oturumuna aittir. Tarihsel toplamlar ve ölçüm kalitesi işaretleri cihazdaki `%LOCALAPPDATA%\BlessedLine\usage.db` dosyasında saklanır.

</details>

<details>
<summary>Ağ kotaları ve kullanım geçmişi</summary>

- Windows’ta ağ değiştiğinde BlessedLine o ağın sayacını seçer. Evdeki iki Wi-Fi adını aynı sayaçta toplamak için ikinci ağa bağlanıp **Kullanım → Ağ** bölümünde mevcut ağı seç. **Kotayı düzenle → Sil** seçili sayacı kaldırır. Tüm sayaçları silersen ana ekrandan yeniden sayaç ekleyebilirsin.
- **Kullanım → Geçmiş** ekranında tarih aralığını ve ağı seç. Son 45 günlük aralıkta bir güne tıklayıp saatlerine inebilirsin. İndirme ve yükleme ayrı gösterilir. **CSV aktar** seçilen tarih aralığının ağ ve uygulama toplamlarını kaydeder. Ağ adları, IP adresleri ve tam dosya yolları CSV’ye eklenmez.
- **Kullanım → Uygulamalar** bugün en çok indirenleri, en çok yükleyenleri ve son bir saatin en yoğun uygulamalarını gösterir. Kapanan uygulamalar da yer alır. Benzer süreçleri gruplamak ölçüm görünümünü değiştirir. Ağ kuralları tek tek EXE dosyalarına uygulanır.
- **Kullanım → Ping** internet sunucusuna son beş dakikadaki ölçümleri, paket kaybını ve gecikme dalgalanmasını gösterir. Bağlantı sakinken ve normal kullanım yoğunlaştığında gecikmeyi karşılaştırır. İstersen hedef IP’yi değiştirebilirsin.

</details>

<details>
<summary>Uygulamaya özel denetimler</summary>

- Bir uygulamaya çift tıkla veya satır seçiliyken Enter’a bas. Son 60 örneğin grafiğini, veri kotasını (MB) ve Windows QoS yükleme sınırını (kbit/sn) görebilirsin. Veri kotası ölçülen indirme ve yükleme toplamını sayar, kota dolunca uygulamanın internetini keser. Sayaca uygulama ölçümü açıkken veri eklenir. Windows QoS sınırı yüklemeye uygulanır.
- Satırın sonundaki kilide basarak interneti kes veya geri aç. Üstteki sıfırlama simgesi BlessedLine’ın uygulama kurallarını, veri kotalarını ve QoS ayarlarını kaldırır. Windows yönetici onayı kurallar değişirken gerekebilir. Mevcut yönetici yardımcısı varsa onun yetkileri kullanılır.
- Sağ tık menüsünden uygulamayı favoriye al. Favoriler her sıralamada önce gelir ve açılışlar arasında saklanır.
- **Ayarlar → Trafik renklerini göster** açıkken indirme veya yükleme hızı 100 KB/sn’de sarıya, 1 MB/sn’de kırmızıya geçer.
- Ping, **internete** gidiş dönüş süresidir. 1.1.1.1 ve 8.8.8.8 adreslerinden hızlı yanıt vereni kullanır, ağ ping’i engelliyorsa 443 numaralı porta bağlantı süresini ölçer. Son beş ölçümün ortancası yazılır. Üzerine gelince hedef ve yerel ağ gecikmesi görünür. Pencere açıkken birkaç saniyede bir ölçüm yapılır. Yanıt yoksa çizgi görünür. **Wi-Fi bilgileri**, bağlı ağın sinyalini, kanalını, bağlantı hızlarını, IP yapılandırmasını ve Windows’un bildirdiği yakındaki ağları tıklayıp kopyalayabileceğin kutularda gösterir. Erişim noktası yayınlarsa ülke kodu ile üretici, model ve cihaz kategorisi de görünür. Ülke kodu telsiz ayarını belirtir. Windows erişim için konum izni isterse panelden ilgili ayarları açabilirsin.

Kurallar EXE yoluna göre uygulanır. Paylaşılan Windows hizmetlerinde ve ayrı EXE kimliği bulunmayan satırlarda ağ müdahalesi kapalıdır. [Doğrulama raporu](docs/dogrulama.md#blessedline-060)

</details>

<details>
<summary>Görünüm ve bildirimler</summary>

- **Ayarlar** içinde XP Klasik için **Zeytin** veya **Gümüş**, Windows 7 Aero için **Gece mavisi** seçilebilir. Her temanın paleti ayrı saklanır.
- **Kullanım → Ağ → Ağ adı ve rengi** üzerinden ağın görünen adını ve rengini ayarla. Adı boş bırakmak ağın kendi adını geri getirir. Ad ana ekranda ve mini panelde görünür. Renk, ana ekrandaki bağlantı satırına ve ağ kutusuna uygulanır.
- **Ayarlar → Görünüm ve bildirimler** mini paneldeki trafik oklarını, görev çubuğundaki kota çubuğunu ve tepsi rozetini açıp kapatır. Aynı bölümden ağ profili değişince bildirim almayı açabilir ve kota uyarısı, kota dolması ve kota kaydı seslerini ayrı ayrı seçebilirsin.
- Kota uyarısında son bir saatin ölçülen trafiğinde en çok indiren uygulama gösterilebilir. Bilgi, uygulama ölçümü ve yakın tarihli indirme kaydı olduğunda görünür.

</details>

<details>
<summary>Güncelleme</summary>

**Ayarlar → Güncellemeleri denetle** yeni sürümü GitHub’dan sorar, indirme boyutunu gösterir ve onaylarsan uygulamayı yenileyip yeniden açar. Çoğu güncelleme 1 MB’den küçüktür. İndirilen dosyaların imzası denetlenir, yeni sürüm açılmazsa önceki sürüm geri gelir. Günlük otomatik denetim aynı bölümden kapatılabilir ve onayın olmadan indirme yapmaz. Program Files’a kurulan kopyalar ve Linux sürümü uygulama içinden güncellenmez. [Yayın adımları](docs/guncelleme-yayini.md)

</details>

<details>
<summary>Yerel geliştirme</summary>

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

[Uygulama bazlı ağ kuralları araştırması](docs/uygulama-kurallari.md) · [Dil dosyaları](docs/diller.md) · [İndirme sayfasının kaynağı](site/)

</details>

</details>

<div align="center"><br>

[Sürüm notları · Release notes](https://github.com/ugrqn/Blessed-Line-Net/releases/tag/v0.8.1-preview) · [Güvenlik · Security](SECURITY.md) · [Doğrulama kaydı](docs/dogrulama.md)

</div>
