param([string]$Unity = "$env:ProgramFiles\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe")
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..").Path
if (!(Test-Path -LiteralPath $Unity)) { throw "Unity 6000.6.7f1 missing at $Unity" }
New-Item -ItemType Directory -Force -Path "$root\Logs" | Out-Null
function Invoke-SurvivorUnity([string]$Method,[string]$Log,[string]$Extra) {
    $arguments = "-batchmode -projectPath `"$root`" -executeMethod PixelZombieSurvivor.Editor.$Method -logFile `"$root\Logs\$Log.log`" $Extra"
    $process = Start-Process -FilePath $Unity -ArgumentList $arguments -Wait -PassThru
    if ($process.ExitCode -ne 0) { throw "$Method failed. See Logs\$Log.log" }
}
$start = Get-Date
Invoke-SurvivorUnity 'SmokeTestRunner.Run' 'smoke' ''
$report = Get-Item "$root\Logs\pzs_smoke.txt"
if ($report.LastWriteTime -lt $start -or !(Select-String -Path $report.FullName -Pattern '^Result: PASS$' -Quiet)) {
    throw 'Missing or failed smoke test report'
}
$buildStart = Get-Date
Invoke-SurvivorUnity 'PlayerBuilder.BuildWindows64' 'build' '-quit'
$player = Get-Item "$root\Builds\Windows\PixelZombieSurvivor.exe"
if ($player.Length -eq 0 -or $player.LastWriteTime -lt $buildStart) { throw 'No fresh Windows player' }
Invoke-SurvivorUnity 'ShortcutCreator.CreateShortcutsFromCommandLine' 'shortcuts' '-quit'
$shortcut = Get-Item "$root\Pixel Zombie Survivor.lnk"
if ($shortcut.LastWriteTime -lt $buildStart) { throw 'No fresh shortcut' }
$target = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcut.FullName).TargetPath
if ($target -ne $player.FullName) { throw 'Shortcut points to a different build' }
Write-Output $player.FullName
