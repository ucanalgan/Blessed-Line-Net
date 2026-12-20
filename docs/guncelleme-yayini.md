# Uygulama içi güncelleme yayını

BlessedLine, GitHub’daki en yeni yayında `update-win-x64.json` (veya `update-win-x86.json`) dosyasını arar. Bu dosya yayındaki her dosyanın SHA-256 özetini içerir ve `.sig` dosyasıyla imzalıdır. Yalnızca BlessedLine’ın kendi dosyaları değiştiyse küçük paket (`-app.zip`, yaklaşık 0,7 MB), .NET dosyaları da değiştiyse tam paket (`-full.zip`, yaklaşık 70 MB) indirilir.

## Yayındaki dosyalar

| Dosya | Kime |
| :--- | :--- |
| `BlessedLine-<sürüm>-Setup-x64.exe` | Çoğu kişi için kurulum programı. Yönetici izni istemez, `%LOCALAPPDATA%\Programs\BlessedLine` klasörüne kurar ve uygulama içinden güncellenir. |
| `BlessedLine-<sürüm>-win-x64.7z` | Kurulumsuz (taşınabilir) sürüm |
| `BlessedLine-<sürüm>-win-x86.7z` | 32 bit Windows 10 |
| `update-*.json`, `.sig`, `-app.zip`, `-full.zip` | Uygulama içi güncelleme |
| `BlessedLine-<sürüm>-SHA256SUMS.txt` | Dosya denetimi |

Sürüm notunun başına kurulum programının doğrudan bağlantısını koy. GitHub güncelleme dosyalarını listede gizleyemez.

Kaldırıcı yönetici iznini yalnızca uygulama engeli, yükleme sınırı veya ölçüm yardımcısı kurulu kaldıysa ister.

## İmza anahtarı

Özel anahtar depoya veya GitHub’a konmaz. Açık anahtar `src/BlessedLine.Desktop/Updates/AppUpdater.cs` içindedir. Özel anahtar kaybolursa kurulu kopyalar yeni güncellemeleri kabul etmez ve kullanıcıların yeni sürümü elle indirmesi gerekir. Anahtarın yedeğini güvenli bir yerde tut.

### Anahtarı şifrele (bir kez)

```powershell
dotnet run tools/update-package.cs -- protect "$HOME/.blessedline/update-signing-key.pem" "$HOME/.blessedline/update-signing-key.protected.pem"
```

Komut en az 12 karakterlik bir şifreyi iki kez sorar. Yazarken ekranda bir şey görünmez. Şifreyi bir şifre yöneticisinde sakla. **Şifre unutulursa anahtar geri getirilemez.** Şifreli dosyanın çalıştığını bir yayın denemesiyle gördükten sonra şifresiz `update-signing-key.pem` dosyasını çevrimdışı bir yedeğe (örneğin USB bellek) taşı.

Yeni anahtar üretmek (`keygen`) yalnızca ilk kurulumda gerekir. Anahtar değişirse kurulu kopyalar güncellemeleri reddeder.

## Yayın adımları

1. `BlessedLine.Desktop.csproj` ve `installer/BlessedLine.iss` içindeki sürümü yükselt, `docs/surum-notlari-<sürüm>.md` dosyasını yaz. Güncelleme yalnızca daha yüksek sürüm numarasında önerilir.
2. Yardımcının protokolü veya ölçüm kodu değiştiyse `QuietHelper.Revision` değerini artır.
3. Değişiklikleri main'e birleştir, sonra güncel main dalında çalıştır:

   ```powershell
   ./tools/release.ps1 -Upload
   ```

   Betik testleri çalıştırır, x64 ve x86 paketlerini derler, içlerinde kullanıcı klasörünün yolunu arar, imza şifresini sorar, imzayı doğrular ve GitHub'da taslak oluşturur. `-Upload` olmadan yalnızca `artifacts/release-<sürüm>/upload` klasörünü hazırlar. `-SkipFull`, .NET sürümü önceki yayınla aynıysa yaklaşık 137 MB'lık tam paketleri yüklemez.
4. Taslağı GitHub'da kontrol edip **Publish** ile yayınla. Taslak durumundayken uygulama onu görmez.

Bu imza, uygulama içi güncellemenin gerçekten bu anahtarın sahibinden geldiğini kanıtlar. Windows'un "Bilinmeyen yayımcı" uyarısını kaldırmaz. Onun için bir sertifika kurumundan kod imzalama sertifikası gerekir.

## Yerelde deneme

`BLESSEDLINE_UPDATE_FEED` ortam değişkeni, yalnızca `127.0.0.1` gibi yerel bir adres gösteriyorsa GitHub yerine kullanılır. Adres, GitHub’ın `releases` yanıtıyla aynı biçimde JSON döndürmelidir. İmza bu durumda da denetlenir.
