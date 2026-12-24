<#
    Runs every mod's own pack.ps1, producing mods/<Mod>/dist/<Mod>-<version>.zip. pack.ps1 builds with
    deployment disabled, so the game folder is not touched.

    An existing zip for the same version IS replaced (also in a shared <Root>/dist/, if that folder
    exists); each replacement is announced before it happens.

    Usage (from anywhere):
        pwsh tools/pack-all.ps1             # pack all mods, log to .tmp/pack-all.log
        pwsh tools/pack-all.ps1 -DryRun     # list what would run and be replaced, change nothing
        -Root <dir>                         # workspace holding mods/ (default: this repo)
#>

[CmdletBinding()]
param(
    [switch]$DryRun,
    [string]$Root = (Split-Path -Parent $PSScriptRoot)
)

. (Join-Path $PSScriptRoot 'mod-runner.ps1')

$shell = (Get-Process -Id $PID).Path

Invoke-ModRun -Root $Root -Name 'pack-all' -DryRun:$DryRun `
    -Describe {
        param($mod)
        $script = Join-Path $mod.FullName 'pack.ps1'
        if (-not (Test-Path -LiteralPath $script)) { throw 'No pack.ps1' }
        "run $script"
        $project = Get-ChildItem -Path (Join-Path $mod.FullName 'src') -Filter '*.csproj' -File | Select-Object -First 1
        $version = @(([xml](Get-Content $project.FullName)).Project.PropertyGroup.Version | Where-Object { $_ })
        $zipName = "$($project.BaseName)-$($version[0]).zip"
        $modsParent = Split-Path -Parent (Split-Path -Parent $mod.FullName)
        foreach ($dist in (Join-Path $mod.FullName 'dist'), (Join-Path $modsParent 'dist')) {
            $zip = Join-Path $dist $zipName
            if (Test-Path -LiteralPath $zip) { "REPLACES existing $zip" }
        }
    } `
    -Action {
        param($mod)
        # A child process, so one pack.ps1 cannot leak state into the next.
        & $shell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $mod.FullName 'pack.ps1')
    }
