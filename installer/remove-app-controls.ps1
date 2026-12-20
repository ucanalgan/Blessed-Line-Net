# Finds or removes what BlessedLine set up for the whole PC: Windows Firewall and QoS rules of the
# application controls, and the measurement helper behind "don't ask for administrator permission".
# The uninstaller runs this so that no application stays blocked or throttled after BlessedLine is removed.
# Only rules whose names match BlessedLine's own pattern are touched.
#   -Mode Check    needs no administrator rights; exit code 3 means something is left to remove
#   -Mode Remove   needs administrator rights; exit code 0 means nothing is left
param([ValidateSet('Check', 'Remove')] [string] $Mode = 'Remove')
$ErrorActionPreference = 'Continue'
$ProgressPreference = 'SilentlyContinue'

$firewall = 'HKLM:\SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\FirewallRules'
$rulePattern = '^BlessedLine\.AppControls\.[0-9A-F]{24}\.(Out|In)$'
$qosPattern = '^BlessedLine\.AppControls\.[0-9A-F]{24}$'
$helperTask = 'BlessedLine Helper'

# Rule names straight from the registry: asking Get-NetFirewallRule takes several seconds.
function Get-Rules {
    (Get-Item -LiteralPath $firewall -ErrorAction SilentlyContinue).Property | Where-Object { $_ -match $rulePattern }
}
function Get-Limits {
    if (Get-Command Get-NetQosPolicy -ErrorAction SilentlyContinue) {
        Get-NetQosPolicy -ErrorAction SilentlyContinue | Where-Object { $_.Name -match $qosPattern }
    }
}
function Get-HelperTask {
    Get-ScheduledTask -TaskName $helperTask -TaskPath '\' -ErrorAction SilentlyContinue
}
function Get-HelperFolders {
    @($env:ProgramFiles, ${env:ProgramFiles(x86)}) | Where-Object { $_ } | Select-Object -Unique |
        ForEach-Object { Join-Path $_ $helperTask } | Where-Object { Test-Path -LiteralPath $_ }
}
function Test-Leftovers {
    [bool] (@(Get-Rules) + @(Get-Limits) + @(Get-HelperTask) + @(Get-HelperFolders) | Where-Object { $_ })
}

if ($Mode -eq 'Check') {
    if (Test-Leftovers) { exit 3 }
    exit 0
}

try { Get-Rules | ForEach-Object { Remove-NetFirewallRule -PolicyStore PersistentStore -Name $_ -Confirm:$false } }
catch { Write-Warning "Firewall rules could not be removed: $_" }

try { Get-Limits | ForEach-Object { Remove-NetQosPolicy -Name $_.Name -Confirm:$false } }
catch { Write-Warning "QoS policies could not be removed: $_" }

try {
    Get-HelperTask | Unregister-ScheduledTask -Confirm:$false
    Get-HelperFolders | ForEach-Object { Remove-Item -LiteralPath $_ -Recurse -Force }
} catch { Write-Warning "The measurement helper could not be removed: $_" }

if (Test-Leftovers) { exit 1 }
exit 0
