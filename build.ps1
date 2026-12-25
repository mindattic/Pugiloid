# Builds Scrap Jockey with Unity 7 in batch mode (RSB-T2).
#   .\build.ps1                 Windows player  -> Build\Windows\ScrapJockey.Game.exe
#   .\build.ps1 -Target Setup   only set the project up (URP, material, scene, player settings)
# /release deploys the Windows player to R:\Apps\ScrapJockey.Game through run.ps1 instead.
param(
    [ValidateSet('Windows', 'Setup')][string]$Target = 'Windows',
    [string]$Unity = "C:\Program Files\Unity\Hub\Editor\7000.0.0b1\Editor\Unity.exe"
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$method = @{ Windows = 'BuildWindows'; Setup = 'SetupAndExit' }[$Target]
$log = Join-Path $root "Logs\build-$($Target.ToLower()).log"
New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null
$p = Start-Process -FilePath $Unity -Wait -PassThru -NoNewWindow -ArgumentList @(
    '-batchmode', '-nographics', '-projectPath', "`"$root`"",
    '-executeMethod', "ScrapJockey.EditorTools.BuildScript.$method", '-logFile', "`"$log`"")
if ($p.ExitCode -ne 0) { Get-Content $log -Tail 60; throw "Unity $Target build failed ($($p.ExitCode)); see $log" }
switch ($Target) {
    'Windows' { Write-Host "Built $(Join-Path $root 'Build\Windows\ScrapJockey.Game.exe')" }
    default   { Write-Host 'Project set up.' }
}
