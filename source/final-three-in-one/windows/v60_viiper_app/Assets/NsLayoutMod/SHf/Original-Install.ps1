param([string]$GameDir = "")

$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$modFiles = @("SHf-NSLayout_P.pak", "SHf-NSLayout_P.ucas", "SHf-NSLayout_P.utoc")

if (-not $GameDir) {
    $steam = $null
    try { $steam = (Get-ItemProperty "HKCU:\Software\Valve\Steam" -ErrorAction Stop).SteamPath } catch {}
    if (-not $steam) { $steam = Join-Path ${env:ProgramFiles(x86)} "Steam" }
    $GameDir = Join-Path $steam "steamapps\common\SILENT HILL f"
}

$paks = Join-Path $GameDir "SHf\Content\Paks"
if (-not (Test-Path -LiteralPath (Join-Path $GameDir "SHf.exe")) -or -not (Test-Path -LiteralPath $paks)) {
    throw "SILENT HILL f was not found at: $GameDir. Pass -GameDir with your installation folder."
}

$running = Get-Process -Name "SHf-Win64-Shipping" -ErrorAction SilentlyContinue
if ($running) { throw "Please exit SILENT HILL f before installing the mod." }

$dest = Join-Path $paks "~mods"
New-Item -ItemType Directory -Path $dest -Force | Out-Null
foreach ($name in $modFiles) {
    $source = Join-Path $here $name
    if (-not (Test-Path -LiteralPath $source)) { throw "Package file is missing: $name" }
    Copy-Item -LiteralPath $source -Destination (Join-Path $dest $name) -Force
    $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $dest $name)).Hash
    Write-Output "$name  SHA256=$hash"
}
Write-Output ""
Write-Output "Installed SHf NS Layout to: $dest"
Write-Output "Start the game from Steam. To remove it, run Uninstall.ps1."
