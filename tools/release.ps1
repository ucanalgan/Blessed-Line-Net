<#
.SYNOPSIS
    Sürümü derler, kurulum programını hazırlar, imzalar ve istenirse GitHub'a taslak olarak yükler.
.EXAMPLE
    ./tools/release.ps1            # yalnızca üretir ve imzalar
    ./tools/release.ps1 -Upload    # ayrıca GitHub'da taslak oluşturur
#>
param(
    [switch] $Upload,
    # .NET sürümü önceki yayınla aynıysa tam güncelleme paketlerini (yaklaşık 137 MB) yüklemez.
    [switch] $SkipFull,
    [string] $Key = (Join-Path $HOME '.blessedline/update-signing-key.protected.pem'),
    [string] $Output
)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)

function Step([string] $text) { Write-Host "`n== $text" -ForegroundColor Cyan }
function Run([scriptblock] $command, [string] $failure, [int] $attempts = 1) {
    for ($attempt = 1; ; $attempt++) {
        & $command
        if ($LASTEXITCODE -eq 0) { return }
        if ($attempt -ge $attempts) { throw $failure }
        Write-Host "Olmadı ($attempt/$attempts), 5 saniye sonra yeniden denenecek." -ForegroundColor Yellow
        Start-Sleep -Seconds 5
    }
}

$version = ([xml](Get-Content src/BlessedLine.Desktop/BlessedLine.Desktop.csproj -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (!$Output) { $Output = Join-Path (Get-Location) "artifacts/release-$version" }
$tag = "v$version-preview"
$inno = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
$sevenZip = @("$env:ProgramFiles\7-Zip\7z.exe", "${env:ProgramFiles(x86)}\7-Zip\7z.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1

Step "BlessedLine $version için ön denetim"
if (!(Test-Path $Key)) { throw "Şifreli anahtar bulunamadı: $Key. Önce docs/guncelleme-yayini.md içindeki 'Anahtarı şifrele' adımını yap." }
if (!$sevenZip) { throw '7-Zip kurulu değil.' }
if (!$inno) { throw 'Inno Setup 6 kurulu değil. Kurmak için: winget install JRSoftware.InnoSetup' }
if (Test-Path $Output) { throw "$Output zaten var. Yeniden üretmek için önce o klasörü sil." }
if (git status --porcelain) { throw 'Commit edilmemiş değişiklik var.' }
if ($Upload) {
    Run { git fetch -q origin } 'GitHub''a ulaşılamadı.'
    if ((git rev-parse HEAD) -ne (git rev-parse origin/main)) { throw 'Yükleme yalnızca güncel main dalından yapılır.' }
    $existing = gh release list --limit 100 --json tagName --jq '.[].tagName'
    if ($LASTEXITCODE -ne 0) { throw 'GitHub yayınları okunamadı.' }
    if (@($existing) -contains $tag) { throw "$tag zaten var. Önce csproj ve kurucudaki sürümü yükselt." }
}

Step 'Testler'
Run { dotnet test BlessedLine.slnx -c Release --nologo -v q } 'Testler geçmedi.'

Step 'Paketler derleniyor'
$builds = foreach ($arch in 'x64', 'x86') {
    $folder = Join-Path $Output "$arch/BlessedLine"
    Run { dotnet publish src/BlessedLine.Desktop -c Release -r "win-$arch" --self-contained true -o $folder --nologo -v q | Out-Host } "win-$arch derlenemedi."
    "win-$arch=$folder"
}

Step 'Kişisel bilgi taraması'
$latin = [Text.Encoding]::GetEncoding(28591)
foreach ($file in Get-ChildItem $Output -Recurse -File -Filter 'BlessedLine*') {
    $text = $latin.GetString([IO.File]::ReadAllBytes($file.FullName))
    foreach ($needle in "\Users\$env:USERNAME", "/Users/$env:USERNAME") {
        if ($text.IndexOf($needle, [StringComparison]::OrdinalIgnoreCase) -ge 0 -or
            $text.IndexOf($latin.GetString([Text.Encoding]::Unicode.GetBytes($needle)), [StringComparison]::OrdinalIgnoreCase) -ge 0) {
            throw "$($file.Name) içinde kullanıcı klasörünün yolu var."
        }
    }
}

Step 'İmzalama (şifreni yaz, ekranda görünmez)'
$package = Join-Path $Output 'upload'
Run { dotnet run tools/update-package.cs -- pack $version $Key $package @builds } 'İmzalanamadı.'
Run { dotnet run tools/update-package.cs -- verify $package @builds } 'İmza doğrulanamadı.'

Step 'Arşivler'
foreach ($arch in 'x64', 'x86') {
    Push-Location (Join-Path $Output $arch)
    try { Run { & $sevenZip a -t7z -mx=9 -bso0 -bsp0 (Join-Path $package "BlessedLine-$version-win-$arch.7z") BlessedLine } 'Arşiv oluşturulamadı.' }
    finally { Pop-Location }
}

Step 'Kurulum programı'
# Antivirüs yeni oluşan Setup.exe'yi kısa süre kilitleyebiliyor (EndUpdateResource failed, 110).
Run { & $inno /Qp "/DSource=$(Join-Path $Output 'x64/BlessedLine')" "/O$package" installer/BlessedLine.iss } 'Kurulum programı derlenemedi.' -attempts 5

$sums = Get-ChildItem $package -File | Where-Object { $_.Extension -in '.7z', '.exe' } | Sort-Object Name | ForEach-Object { "$((Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $($_.Name)" }
[IO.File]::WriteAllText((Join-Path $package "BlessedLine-$version-SHA256SUMS.txt"), (($sums -join "`n") + "`n"))

$files = Get-ChildItem $package -File | Where-Object { !$SkipFull -or $_.Name -notlike '*-full.zip' }
Step 'Hazır'
$files | ForEach-Object { '{0,-44} {1,8:N2} MB' -f $_.Name, ($_.Length / 1MB) }
if (!$Upload) { Write-Host "`nDosyalar: $package"; return }

$total = ($files | Measure-Object Length -Sum).Sum / 1MB
if ((Read-Host ("`n{0:N0} MB yüklenip {1} taslağı oluşturulsun mu? (e/h)" -f $total, $tag)) -ne 'e') { Write-Host 'Yüklenmedi.'; return }
$notes = "docs/surum-notlari-$version.md"
if (!(Test-Path $notes)) { throw "$notes yok." }
Run { gh release create $tag --draft --prerelease --target (git rev-parse HEAD) --title "BlessedLine $version Preview" --notes-file $notes @($files.FullName) } 'Taslak oluşturulamadı.'
Write-Host "`nTaslak hazır. GitHub'da kontrol edip Publish'e basınca herkese açılır."
