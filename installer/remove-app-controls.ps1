# Removes the Windows Firewall and QoS rules that BlessedLine created for application controls.
# The uninstaller runs this so that no application stays blocked or throttled after BlessedLine is removed.
# Only rules whose names match BlessedLine's own pattern are touched.
$ErrorActionPreference = 'Continue'
$ProgressPreference = 'SilentlyContinue'

$group = 'BlessedLine.AppControls'
$rulePattern = '^BlessedLine\.AppControls\.[0-9A-F]{24}\.(Out|In)$'
$qosPattern = '^BlessedLine\.AppControls\.[0-9A-F]{24}$'

try {
    Get-NetFirewallRule -PolicyStore PersistentStore -Group $group -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match $rulePattern } |
        Remove-NetFirewallRule -Confirm:$false
} catch {
    Write-Warning "Firewall rules could not be removed: $_"
}

if (Get-Command Get-NetQosPolicy -ErrorAction SilentlyContinue) {
    try {
        Get-NetQosPolicy -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -match $qosPattern } |
            ForEach-Object { Remove-NetQosPolicy -Name $_.Name -Confirm:$false }
    } catch {
        Write-Warning "QoS policies could not be removed: $_"
    }
}

try {
    # The task and protected copy behind the "don't ask for administrator permission" setting.
    Get-ScheduledTask -TaskName 'BlessedLine Helper' -TaskPath '\' -ErrorAction SilentlyContinue |
        Unregister-ScheduledTask -Confirm:$false
    foreach ($root in @($env:ProgramFiles, ${env:ProgramFiles(x86)}) | Where-Object { $_ }) {
        $helper = Join-Path $root 'BlessedLine Helper'
        if (Test-Path -LiteralPath $helper) { Remove-Item -LiteralPath $helper -Recurse -Force }
    }
} catch {
    Write-Warning "The measurement helper could not be removed: $_"
}

try {
    $usersRoot = Join-Path $env:SystemDrive 'Users'
    Get-ChildItem -Path (Join-Path $usersRoot '*\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Startup\BlessedLine.lnk') -ErrorAction SilentlyContinue |
        Remove-Item -Force -ErrorAction SilentlyContinue
} catch {
    Write-Warning "Startup shortcut could not be removed: $_"
}

exit 0
