# Builds the room server and installs or updates it on the box, then checks it answers in public (RSB-T43).
# Where that is comes from tools\hosting\hosting.local.json (copy hosting.json) or the parameters. A restart ends any bout in progress.
#   .\tools\deploy-server.ps1 -BuildOnly    builds and packs it, and connects to nothing
param([string]$Server, [string]$Target, [string]$Key, [int]$Port, [switch]$BuildOnly)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent

function Invoke-Native([scriptblock]$Command, [string]$Failed) {
    & $Command
    if ($LASTEXITCODE) { throw "$Failed (exit $LASTEXITCODE)" }
}

# A new folder every time, so nothing is ever deleted here.
$work = Join-Path ([IO.Path]::GetTempPath()) ('scrapfighter-deploy-' + [guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Path "$work\app" | Out-Null
Invoke-Native { dotnet publish "$root\Server\ScrapFighter.Server\ScrapFighter.Server.csproj" -c Release -r linux-x64 -o "$work\app" -v q --nologo } 'Build failed'
Invoke-Native { & "$env:SystemRoot\System32\tar.exe" -czf "$work\scrapfighter.tgz" -C "$work\app" . } 'Packing failed'
Copy-Item -LiteralPath "$PSScriptRoot\hosting\install.sh" -Destination $work
Write-Host ('Built: {0:0.0} MB to send' -f ((Get-Item "$work\scrapfighter.tgz").Length / 1MB))
if ($BuildOnly) { Write-Host "In $work"; exit 0 }

$file = Join-Path $PSScriptRoot 'hosting\hosting.local.json'
if (Test-Path -LiteralPath $file) {
    $hosting = Get-Content -LiteralPath $file -Raw | ConvertFrom-Json
    if (-not $Server) { $Server = $hosting.server }
    if (-not $Target) { $Target = $hosting.target }
    if (-not $Key) { $Key = $hosting.key }
    if (-not $Port) { $Port = $hosting.port }
}
if (-not $Port) { $Port = 3061 }
if (-not $Server -or -not $Target -or -not $Key) { throw 'Where to? Copy tools\hosting\hosting.json to hosting.local.json and fill it in, or give -Server, -Target and -Key.' }
$address = [uri]$Server
if ($address.Scheme -ne 'https' -or $address.Host -like '*example.com') { throw "$Server isn't a real https address." }
$Key = $Key -replace '^~', $HOME
$ssh = @('-i', $Key, '-o', 'BatchMode=yes', '-o', 'ConnectTimeout=10')

Invoke-Native { ssh @ssh $Target 'rm -rf /tmp/scrapfighter && mkdir -m 700 /tmp/scrapfighter' } "Can't reach the server"
Invoke-Native { scp @ssh -q "$work\scrapfighter.tgz" "$work\install.sh" "${Target}:/tmp/scrapfighter/" } 'Upload failed'
Invoke-Native { ssh @ssh $Target "bash /tmp/scrapfighter/install.sh $($address.Host) $Port; code=`$?; rm -rf /tmp/scrapfighter; exit `$code" } 'Install failed'

# The first run waits for the HTTPS certificate; until then curl complains, which must not stop the script.
$ErrorActionPreference = 'Continue'
foreach ($try in 1..12) {
    curl.exe -fsS -m 5 "https://$($address.Host)/healthz" 2>$null
    if (-not $LASTEXITCODE) { Write-Host "`nLive. The game connects to wss://$($address.Host)/ws"; exit 0 }
    Start-Sleep 4
}
throw 'It does not answer over HTTPS yet. On the server: journalctl -u caddy -n 40'
