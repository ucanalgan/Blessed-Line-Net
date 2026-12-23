param([Parameter(Mandatory)][string] $Executable, [string] $PreviousExecutable)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$path = (Resolve-Path $Executable).Path
$state = Join-Path $env:LOCALAPPDATA 'BlessedLine/state.json'
$fixture = Join-Path $env:WINDIR 'System32/curl.exe'
$counterId = [guid]::NewGuid().ToString()
$rules = @{}
$rules[$fixture] = @{ QuotaBytes = 8000000000 }
@{ Language = 'tr'; Theme = 'XP'; AutoMeasureApplications = $false; StartWithWindows = $true
   Sound = 2; Counter = @{ Id = $counterId; Name = 'Geçiş sayacı'; UsedBytes = 500000000; LimitBytes = 1000000000 }
   AppRules = $rules; FavoriteApps = @($fixture) } |
   ConvertTo-Json -Depth 7 | Set-Content $state

$ui = [System.Windows.Automation.AutomationElement]
$scope = [System.Windows.Automation.TreeScope]::Descendants
$invoke = [System.Windows.Automation.InvokePattern]::Pattern
$expand = [System.Windows.Automation.ExpandCollapsePattern]::Pattern
$select = [System.Windows.Automation.SelectionItemPattern]::Pattern
$toggle = [System.Windows.Automation.TogglePattern]::Pattern
$value = [System.Windows.Automation.ValuePattern]::Pattern

function ById([string] $id) {
    for ($i = 0; $i -lt 71; $i++) {
        if ($script:app.HasExited) { throw "BlessedLine exited with code $($script:app.ExitCode)." }
        $condition = [System.Windows.Automation.AndCondition]::new(
            [System.Windows.Automation.PropertyCondition]::new($ui::AutomationIdProperty, $id),
            [System.Windows.Automation.PropertyCondition]::new($ui::ProcessIdProperty, $script:app.Id))
        $element = $ui::RootElement.FindFirst($scope, $condition)
        if ($element -and !$element.Current.IsOffscreen) { return $element }
        Start-Sleep -Milliseconds 175
    }
    throw "Control $id did not appear."
}

function Press([string] $id) { (ById $id).GetCurrentPattern($invoke).Invoke() }
function Pick([string] $id, [string] $text) {
    $combo = ById $id
    $combo.GetCurrentPattern($expand).Expand()
    $condition = [System.Windows.Automation.AndCondition]::new(
        [System.Windows.Automation.PropertyCondition]::new($ui::NameProperty, $text),
        [System.Windows.Automation.PropertyCondition]::new($ui::ControlTypeProperty, [System.Windows.Automation.ControlType]::ListItem))
    for ($i=0; $i -lt 32; $i++) {
        $item = $combo.FindFirst($scope, $condition)
        if ($item) {
            $item.GetCurrentPattern($select).Select()
            $combo.GetCurrentPattern($expand).Collapse()
            return
        }
        Start-Sleep -Milliseconds 125
    }
    throw "Option $text is missing from $id."
}
function Stop-App {
    if ($script:app -and !$script:app.HasExited) { $script:app.Kill(); $script:app.WaitForExit() }
}
function Saved { Get-Content $state -Raw | ConvertFrom-Json -AsHashtable }

if ($PreviousExecutable) {
    $script:app = Start-Process (Resolve-Path $PreviousExecutable).Path -PassThru
    try {
        Press EditQuotaButton
        (ById LimitInput).GetCurrentPattern($value).SetValue('1100')
        Press ApplyLimitButton
        Start-Sleep -Milliseconds 400
        if ((Saved).Counter.LimitBytes -ne 1100000000) { throw 'Previous release did not save the actual migration fixture.' }
    } finally { Stop-App }
    Write-Host 'The preceding public package saved the migration fixture.'
}

$script:app = Start-Process $path -PassThru
try {
    Press SettingsButton
    Pick PaletteList 'Zeytin'
    (ById AeroThemeOption).GetCurrentPattern($select).Select()
    Pick PaletteList 'Gece mavisi'
    (ById XpThemeOption).GetCurrentPattern($select).Select()
    if ((Saved).XpPalette -ne 1 -or (Saved).AeroPalette -ne 1) { throw 'Theme families did not keep their independent palettes.' }
    Pick PaletteList 'Gümüş'
    (ById PresentationOptions).GetCurrentPattern($expand).Expand()
    $scroll = (ById SettingsViewport).GetCurrentPattern([System.Windows.Automation.ScrollPattern]::Pattern)
    if ($scroll.Current.VerticallyScrollable) { $scroll.SetScrollPercent(-1, 100) }
    $sounds = ById Sounds
    if ($sounds.GetCurrentPattern([System.Windows.Automation.SelectionPattern]::Pattern).Current.GetSelection()[0].Current.Name -ne 'Sert uyarı') {
        throw 'The previous quota sound was not retained.'
    }

    (ById NetworkNotifyCheck).GetCurrentPattern($toggle).Toggle()
    (ById TrayStatusCheck).GetCurrentPattern($toggle).Toggle()
    (ById TaskbarQuotaCheck).GetCurrentPattern($toggle).Toggle()
    (ById MiniTrafficCheck).GetCurrentPattern($toggle).Toggle()
    Pick Sounds 'Sessiz'
    if ((ById PreviewSoundButton).Current.IsEnabled) { throw 'The silent setting should disable its sound preview.' }
    Pick SoundEventList 'Limit doldu'
    Pick Sounds 'Yumuşak melodi'
    Press PreviewSoundButton
    Pick SoundEventList 'Kota kaydedildi'
    Pick Sounds 'Normal bildirim'
    Start-Sleep -Milliseconds 350
    $saved = Saved
    if (!$saved.NotifyNetworkChanges -or $saved.TrayStatus -or $saved.TaskbarQuota -or $saved.MiniTrafficIndicators) {
        throw 'A presentation toggle was not stored.'
    }
    if ($saved.WarningSound -ne -1 -or $saved.LimitSound -ne 1 -or $saved.ConfirmationSound -ne 0 -or $saved.Sound -ne 2) {
        throw 'Stored sounds were not independent.'
    }
    if ($saved.Counter.Id -ne $counterId -or !$saved.AppRules.Contains($fixture) -or $saved.AppRules[$fixture].QuotaBytes -ne 8000000000) {
        throw 'The updated settings lost a saved counter or an app rule.'
    }
    Write-Host 'Theme variants, four presentation toggles, sound preview, and backward-compatible settings passed.'
} catch {
    Write-Host $_.ScriptStackTrace
    throw
} finally { Stop-App }

$script:app = Start-Process $path -PassThru
try {
    Press SettingsButton
    if ((Saved).XpPalette -ne 2 -or (Saved).WarningSound -ne -1) { throw 'Appearance or sound preferences changed on restart.' }
    Write-Host 'The presentation preferences survived restart.'
} finally { Stop-App }

$script:app = Start-Process $path -PassThru
try {
    Press SettingsButton
    if (!(ById ClassicMiniOption).GetCurrentPattern($select).Current.IsSelected) { throw 'The classic bar should stay the default.' }
    (ById IslandMiniOption).GetCurrentPattern($select).Select()
    Press MiniButton
    $own = [System.Windows.Automation.PropertyCondition]::new($ui::ProcessIdProperty, $script:app.Id)
    $bounds = $null
    for ($i = 0; $i -lt 40 -and !$bounds; $i++) {
        Start-Sleep -Milliseconds 100
        # The island is the only window left, and far lower than the main window.
        $windows = @($ui::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $own) | Where-Object { !$_.Current.IsOffscreen })
        if ($windows.Count -eq 1 -and $windows[0].Current.BoundingRectangle.Height -lt 200) { $bounds = $windows[0].Current.BoundingRectangle }
    }
    if (!$bounds) { throw 'Minimizing did not replace the main window with the island.' }
    if ((Saved).MiniStyle -ne 'Island') { throw 'The island choice was not stored.' }
    # A second start brings the main window back.
    $null = Start-Process $path -PassThru
    $null = ById MiniButton
    Write-Host "The island replaced the minimized window at $bounds and gave way to the main window again."
} finally { Stop-App }

foreach ($language in @('en', 'ar')) {
    $localized = Saved
    $localized.Language = $language
    $localized | ConvertTo-Json -Depth 12 | Set-Content $state
    $script:app = Start-Process $path -PassThru
    try {
        Press SettingsButton
        $null = ById PaletteList
        $texts = Get-Content (Join-Path $PSScriptRoot "../../src/BlessedLine.Desktop/Languages/$language.json") -Raw -Encoding utf8 | ConvertFrom-Json
        if ((ById PresentationOptions).Current.Name -ne $texts.PresentationOptions) {
            throw "Appearance settings were not displayed in $language."
        }
        if ($language -eq 'ar') {
            $left = (ById MiniButton).Current.BoundingRectangle.Left
            $brand = (ById BrandIcon).Current.BoundingRectangle.Left
            if ($left -ge $brand) { throw 'The Arabic title bar was not right to left.' }
        }
    } finally { Stop-App }
}
Write-Host 'New controls were available in Turkish, English and the Arabic right-to-left layout.'
