# Uygulama içi güncelleme yayını

BlessedLine, GitHub’daki en yeni yayında `update-win-x64.json` (veya `update-win-x86.json`) dosyasını arar. Bu dosya yayındaki her dosyanın SHA-256 özetini içerir ve `.sig` dosyasıyla imzalıdır. Yalnızca BlessedLine’ın kendi dosyaları değiştiyse küçük paket (`-app.zip`, yaklaşık 0,7 MB), .NET dosyaları da değiştiyse tam paket (`-full.zip`, yaklaşık 70 MB) indirilir.

## İmza anahtarı

Özel anahtar depoya veya GitHub’a konmaz. Açık anahtar `src/BlessedLine.Desktop/Updates/AppUpdater.cs` içindedir. Özel anahtar kaybolursa kurulu kopyalar yeni güncellemeleri kabul etmez ve kullanıcıların yeni sürümü elle indirmesi gerekir. Anahtarın yedeğini güvenli bir yerde tut.

Yeni anahtar üretmek yalnızca ilk kurulumda gerekir:

```powershell
dotnet run tools/update-package.cs -- keygen "$HOME\.blessedline\update-signing-key.pem"
```

## Yayın adımları

1. `BlessedLine.Desktop.csproj` ve `installer/BlessedLine.iss` içindeki sürümü yükselt. Güncelleme yalnızca daha yüksek sürüm numarasında önerilir.
2. Yardımcının protokolü veya ölçüm kodu değiştiyse `QuietHelper.Revision` değerini artır.
3. Paketleri üret ve imzala (x86 için `win-x86` ile tekrarla):

   ```powershell
   dotnet publish src/BlessedLine.Desktop -c Release -r win-x64 --self-contained true -o artifacts/win-x64/BlessedLine
   dotnet run tools/update-package.cs -- pack artifacts/win-x64/BlessedLine 0.8.1 win-x64 "$HOME\.blessedline\update-signing-key.pem" artifacts/update
   ```

4. `artifacts/update` içindeki dört dosyayı GitHub yayınına ekle. Yayın taslak durumundayken uygulama onu görmez.

## Yerelde deneme

`BLESSEDLINE_UPDATE_FEED` ortam değişkeni, yalnızca `127.0.0.1` gibi yerel bir adres gösteriyorsa GitHub yerine kullanılır. Adres, GitHub’ın `releases` yanıtıyla aynı biçimde JSON döndürmelidir. İmza bu durumda da denetlenir.
