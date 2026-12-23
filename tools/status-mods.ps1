<#
    Read-only health dashboard for every mod in the workspace. Touches nothing - safe to run anytime.

    Per mod it reports:
        Ver     <Version> from src/*.csproj
        Dist    is dist/<Mod>-<Ver>.zip present (mod's own dist/ or the shared root dist/)?
        Git     count of uncommitted changes in the mod's repo
        Remote  ahead/behind its upstream (+ahead / -behind), or 'no upstream'
        Sync    do shared files match the tools/ canonicals? else which drift

    Usage:
        pwsh tools/status-mods.ps1
#>

[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$toolsDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$root     = Split-Path -Parent $toolsDir
$modsDir  = Join-Path $root 'mods'
$rootDist = Join-Path $root 'dist'
if (-not (Test-Path $modsDir)) { throw "No mods/ directory at $modsDir" }

$sha = [System.Security.Cryptography.SHA256]::Create()
function Get-Sha([string]$path) {
    if (-not (Test-Path $path)) { return $null }
    [BitConverter]::ToString($sha.ComputeHash([System.IO.File]::ReadAllBytes($path)))
}

# Canonical hashes for the synced shared files.
$canonical = @{
    'tests/GameContracts.cs' = Get-Sha (Join-Path $toolsDir 'test-template/GameContracts.cs')
    'pack.ps1'              = Get-Sha (Join-Path $toolsDir 'pack.template.ps1')
    'Directory.Build.props' = Get-Sha (Join-Path $toolsDir 'Directory.Build.props')
}

$rows = foreach ($mod in Get-ChildItem $modsDir -Directory | Sort-Object Name) {
    $name       = $mod.Name

    $csproj = Get-ChildItem -Path (Join-Path $mod.FullName 'src') -Filter '*.csproj' -File `
        -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $csproj) { continue }  # not a mod project

    $version = @(([xml](Get-Content $csproj.FullName)).Project.PropertyGroup.Version | Where-Object { $_ })
    $version = if ($version.Count -eq 1) { $version[0] } else { '??' }

    # Dist: zip for the current version, in the mod's own dist/ or the shared root dist/.
    $zipName = "$name-$version.zip"
    $hasDist = (Test-Path (Join-Path $mod.FullName "dist\$zipName")) -or (Test-Path (Join-Path $rootDist $zipName))

    # Git: uncommitted count + ahead/behind upstream. --no-optional-locks keeps this strictly
    # read-only (plain 'git status' can refresh .git/index).
    $status = @(git --no-optional-locks -C $mod.FullName status --porcelain=v2 --branch)
    $statusOut = $status -notmatch '^# '
    $gitCol = if ($LASTEXITCODE -ne 0) { 'git error' }
              elseif ($statusOut)      { "$(@($statusOut).Count) changed" }
              else                     { 'clean' }

    $remote = 'no upstream'
    $counts = $status -match '^# branch\.ab '
    if ($counts -and $counts[0] -match '^# branch\.ab \+(\d+) -(\d+)$') {
        $ahead, $behind = $Matches[1], $Matches[2]
        $parts = @()
        if ([int]$ahead -gt 0)  { $parts += "+$ahead" }   # commits to push
        if ([int]$behind -gt 0) { $parts += "-$behind" }  # commits to pull
        $remote = if ($parts.Count) { $parts -join ' ' } else { 'up to date' }
    }

    # Sync drift vs canonicals.
    $off = @()
    foreach ($f in $canonical.Keys) {
        if ((Get-Sha (Join-Path $mod.FullName $f)) -ne $canonical[$f]) { $off += $f }
    }
    $sync = if ($off.Count) { $off -join ',' } else { 'ok' }

    [PSCustomObject]@{
        Mod    = $name
        Ver    = $version
        Dist   = if ($hasDist) { 'yes' } else { 'no' }
        Git    = $gitCol
        Remote = $remote
        Sync   = $sync
    }
}

$rows | Format-Table -AutoSize | Out-Host

$drifted = @($rows | Where-Object { $_.Sync -ne 'ok' })
$dirtyMods = @($rows | Where-Object { $_.Git -like '*changed*' })
Write-Host ("Summary: {0} mods, {1} with drift, {2} with uncommitted changes." -f `
    $rows.Count, $drifted.Count, $dirtyMods.Count)
if ($drifted.Count) { Write-Host "  Drift -> run tools/sync-mod-files.ps1: $(($drifted.Mod) -join ', ')" }
