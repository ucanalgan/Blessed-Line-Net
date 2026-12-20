# Dil dosyaları

Uygulamadaki metinler `src/BlessedLine.Desktop/Languages/` klasöründedir. Her dilin kendi JSON dosyası vardır (`tr.json`, `en.json`, …). Windows ve Linux sürümleri aynı dosyaları okur. Linux arşivinde `Languages` klasörü `blessedline.py` ile yan yana durmalıdır.

## Yeni metin eklemek

1. Her dil dosyasına aynı adı, aynı sırada ekle:

   ```json
   "UpdateReady": "BlessedLine {0} hazır. İndirme boyutu: {1}."
   ```

2. Metni kullan. XAML’de `{DynamicResource L_UpdateReady}`, C# içinde `TextCatalog.Format("UpdateReady", sürüm, boyut)` yaz.
3. `python3 tests/ci/check_repository.py` çalıştır. Eksik, fazla, boş veya sırası farklı metinleri ve uyuşmayan `{0}` yer tutucularını bildirir. Aynı denetim her PR’da çalışır.

## Yeni dil eklemek

1. `en.json` dosyasını yeni kodla kopyala (örneğin `de.json`) ve değerleri çevir.
2. Dili `index.json` dosyasına ekle: `{"code": "de", "name": "Deutsch", "culture": "de-DE"}`
3. `tests/linux/smoke.py` içindeki dil sayısını ve `.github/workflows/windows.yml` içindeki dil listesini güncelle.
