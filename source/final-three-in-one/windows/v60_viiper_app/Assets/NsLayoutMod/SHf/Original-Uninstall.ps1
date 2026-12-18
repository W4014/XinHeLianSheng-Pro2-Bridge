param([string]$GameDir = "")

$ErrorActionPreference = "Stop"
$modFiles = @("SHf-NSLayout_P.pak", "SHf-NSLayout_P.ucas", "SHf-NSLayout_P.utoc")

if (-not $GameDir) {
    $steam = $null
    try { $steam = (Get-ItemProperty "HKCU:\Software\Valve\Steam" -ErrorAction Stop).SteamPath } catch {}
    if (-not $steam) { $steam = Join-Path ${env:ProgramFiles(x86)} "Steam" }
    $GameDir = Join-Path $steam "steamapps\common\SILENT HILL f"
}

$paks = Join-Path $GameDir "SHf\Content\Paks"
$dest = Join-Path $paks "~mods"
if (-not (Test-Path -LiteralPath $dest)) {
    Write-Output "Mod folder does not exist; nothing to remove: $dest"
    exit 0
}

$running = Get-Process -Name "SHf-Win64-Shipping" -ErrorAction SilentlyContinue
if ($running) { throw "Please exit SILENT HILL f before uninstalling the mod." }

foreach ($name in $modFiles) {
    $target = Join-Path $dest $name
    if (Test-Path -LiteralPath $target) {
        Remove-Item -LiteralPath $target -Force
        Write-Output "Removed $name"
    }
}

# Remove ~mods only when our files were the only contents.
if ((Get-ChildItem -LiteralPath $dest -Force | Measure-Object).Count -eq 0) {
    Remove-Item -LiteralPath $dest -Force
    Write-Output "Removed empty ~mods folder."
} else {
    Write-Output "Other files remain in ~mods; the folder was kept."
}
Write-Output "SHf NS Layout was uninstalled. Original game files were never modified."
