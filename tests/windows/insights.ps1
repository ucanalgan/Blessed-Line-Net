param([Parameter(Mandatory)][string] $Executable)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class InsightsMouse
{
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
}
'@
$exe = (Resolve-Path $Executable).Path
$directory = Join-Path $env:LOCALAPPDATA 'BlessedLine'
$state = Join-Path $directory 'state.json'
New-Item $directory -ItemType Directory -Force | Out-Null
@{ Language = 'tr'; AutoMeasureApplications = $false; StartWithWindows = $false
   Counter = @{ Name = 'Eski sayaç'; UsedBytes = 500000000; LimitBytes = 1000000000 } } |
    ConvertTo-Json | Set-Content $state
$ui = [System.Windows.Automation.AutomationElement]
$scope = [System.Windows.Automation.TreeScope]
$invoke = [System.Windows.Automation.InvokePattern]::Pattern
$value = [System.Windows.Automation.ValuePattern]::Pattern
$select = [System.Windows.Automation.SelectionItemPattern]::Pattern
$walker = [System.Windows.Automation.TreeWalker]::RawViewWalker

function Find([string] $id) {
    $condition = [System.Windows.Automation.AndCondition]::new(
        [System.Windows.Automation.PropertyCondition]::new($ui::AutomationIdProperty, $id),
        [System.Windows.Automation.PropertyCondition]::new($ui::ProcessIdProperty, $script:app.Id))
    $ui::RootElement.FindFirst($scope::Descendants, $condition)
}

function Wait-Visible([string] $id) {
    for ($i=0; $i -lt 42; $i++) {
        $element = Find $id
        if ($element -and !$element.Current.IsOffscreen) { return $element }
        Start-Sleep -Milliseconds 200
    }
    throw "Control $id did not appear."
}

function Invoke-Control([string] $id) { (Wait-Visible $id).GetCurrentPattern($invoke).Invoke() }
function Click-Control($element) {
    $bounds = $element.Current.BoundingRectangle
    $null = [InsightsMouse]::SetCursorPos([int]($bounds.Left + $bounds.Width / 2), [int]($bounds.Top + $bounds.Height / 2))
    [InsightsMouse]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero)
    [InsightsMouse]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
}

function Stop-App {
    if ($script:app -and !$script:app.HasExited) { $script:app.Kill(); $script:app.WaitForExit() }
}

$script:app = Start-Process $exe -PassThru
try {
    Invoke-Control 'InsightsButton'
    $null = Wait-Visible 'Timeline'
    Write-Host 'History opened.'
    $page = Wait-Visible 'AppsPage'
    $page.GetCurrentPattern($select).Select()
    $null = Wait-Visible 'Rankings'
    $group = Wait-Visible 'GroupAppsBox'
    $group.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern).Toggle()
    Write-Host 'Application rankings opened and grouping was toggled.'
    (Wait-Visible 'NetworkPage').GetCurrentPattern($select).Select()
    $networkLook = (Wait-Visible 'NetworkPresentation').GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern)
    $networkLook.Expand()
    (Wait-Visible 'NetworkAlias').GetCurrentPattern($value).SetValue('Örnek ağ')
    $color = Wait-Visible 'NetworkColor'
    $color.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Expand()
    $purple = $color.FindFirst($scope::Descendants, [System.Windows.Automation.PropertyCondition]::new($ui::NameProperty, 'Mor'))
    $purple.GetCurrentPattern($select).Select()
    $color.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Collapse()
    Invoke-Control 'SaveNetworkPresentationButton'
    Start-Sleep -Milliseconds 300
    $profile = (Get-Content $state -Raw | ConvertFrom-Json).NetworkProfiles | Where-Object Alias -eq 'Örnek ağ'
    if (!$profile -or $profile.Color -ne 2) { throw 'The network alias and color did not persist.' }
    $networkLook.Collapse()
    (Wait-Visible 'PingPage').GetCurrentPattern($select).Select()
    $null = Wait-Visible 'PingHost'
    $null = Wait-Visible 'PingStats'

    Write-Host 'Ping opened.'
    $window = Wait-Visible 'PingHost'
    while ($window.Current.ControlType -ne [System.Windows.Automation.ControlType]::Window) { $window = $walker.GetParent($window) }
    $window.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
    Invoke-Control 'MiniButton'
    if ((Wait-Visible 'MiniNetworkLabel').Current.Name -ne 'Örnek ağ') { throw 'The mini panel did not use the network alias.' }
    Invoke-Control 'MiniButton'
    Write-Host 'Network presentation persisted and the alias appeared in the mini panel.'
    Invoke-Control 'EditQuotaButton'
    # Using mouse input leaves the test free to handle the native modal dialog.
    Click-Control (Wait-Visible 'DeleteCounterButton')
    Click-Control (Wait-Visible '6')
    $null = Wait-Visible 'AddFirstCounterButton'
    Start-Sleep -Milliseconds 300
    $saved = Get-Content $state -Raw | ConvertFrom-Json
    if ($null -ne $saved.Counter -or @($saved.SavedCounters).Count -ne 0) { throw 'Deleted counter is still saved.' }
    Write-Host 'New history, ranking and ping tabs opened. The last counter was removed.'
} catch {
    Write-Host $_.ScriptStackTrace
    throw
} finally { Stop-App }

$script:app = Start-Process $exe -PassThru
try {
    $null = Wait-Visible 'AddFirstCounterButton'
    Write-Host 'The empty counter screen survived restart.'
} finally { Stop-App }
