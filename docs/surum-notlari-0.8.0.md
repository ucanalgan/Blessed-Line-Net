# BlessedLine 0.8.0-preview sürüm notları (taslak)

0.7.1-preview sonrasındaki PR #11–#19.

## Yenilikler
- **Kaldırıcı temizliği.** Kaldırma sırasında BlessedLine kapatılır, `BlessedLine.AppControls.*` güvenlik duvarı ve QoS kuralları ile başlangıç kısayolu silinir.
- **Boyutlandırılabilir ana pencere.** Boyut ve konum kaydedilir, çoklu monitörde ekran dışına taşma önlenir.
- **Uygulama arama ve hızlı süzgeç.** Ada göre arama, “Sadece kurallı” süzgeci, `Ctrl+F`, `Esc` ve `↓` kısayolları.
- **Otomatik kota yenileme.** Günlük ve aylık dönem, yenileme günü seçimi. Mevcut sayaçlar “Manuel” kalır.
- **Kullanım geçmişinde tahmin.** Günlük ortalama ve tahmini kalan kota süresi.
- **Tepsi menüsünde acil durum.** Tüm kısıtlamaları tek adımda kaldırma.
- **Atfedilemeyen trafik ayrıldı.** Windows sistemi ve okunamayan işlem ayrı satırlarda. Windows hizmetleri ve bir saniyede açılıp kapanan programlar kendi adlarıyla görünür, ağ denetimleri hizmet satırlarında kapalıdır.
- **Uygulama içi güncelleme.** Yeni sürüm boyutu gösterilerek sorulur, imzası doğrulanır. Çoğu güncelleme 1 MB’den küçüktür. Açılmayan sürüm geri alınır.
- **İzinsiz ölçüm seçeneği.** Windows izni bir kez verilir, sonraki açılışlarda ölçüm sormadan başlar.
- **Wi-Fi kapatma düzeltildi.** Seçenek yönetici izni istemez. Açılamadığında nedeni kutunun altında yazar, dolu kotada da açık kalır.
- **Aktif İndirmeler.** En yoğun indirme yapan üç uygulama, sırası sık değişmeyen ve katlanabilen bir bölümde.
- **Sade küçük panel.** Küçültünce her zaman küçük çubuk açılır, aktif indirmeler ok ile gösterilir. İndirme ve yükleme simgeleri yenilendi.
- **Doğru ping.** Yerel ağ geçidi yerine internete gidiş dönüş süresi ölçülür, ping engelliyse TCP kullanılır.
- **11 dil tamamlandı.** Her dilin kendi dosyası var, eksik çeviriler eklendi.

## İç değişiklikler
- `BlessedLine.Desktop` klasörleri Views, Networking, Policy, Tray ve Settings olarak düzenlendi. `MainWindow` parçalandı.
- Çekirdek testleri 36’dan 70’e çıktı.

## Yayımdan önce
- Yeni 9 dil metni hâlâ İngilizce olabilir (`python3 tests/ci/check_repository.py` sayıyı gösterir).
- Windows paketlerini CI’ın `windows-package` işinden veya `dotnet publish` ile üret, SHA-256 manifestini hazırla.
- README, `docs/README.en.md` ve `site/index.html` indirme bağlantıları yayından sonra 0.8.0’a çekilir.
- Linux paketi 0.6.1’de kaldı.
