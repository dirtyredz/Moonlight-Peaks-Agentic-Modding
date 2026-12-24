<#
    Builds every mod's plugin in Release without deploying it into the game folder.

    Usage (from anywhere):
        pwsh tools/build-all.ps1            # build all mods, log to .tmp/build-all.log
        pwsh tools/build-all.ps1 -DryRun    # list what would run, change nothing
        -Root <dir>                         # workspace holding mods/ (default: this repo)
#>

[CmdletBinding()]
param(
    [switch]$DryRun,
    [string]$Root = (Split-Path -Parent $PSScriptRoot)
)

. (Join-Path $PSScriptRoot 'mod-runner.ps1')

function Get-BuildArgs($mod) {
    $projects = @(Get-ChildItem -Path (Join-Path $mod.FullName 'src') -Filter '*.csproj' -File)
    if ($projects.Count -ne 1) { throw "Expected exactly one .csproj under src/, found $($projects.Count)" }
    'build', $projects[0].FullName, '-c', 'Release', '-p:SkipDeploy=true', '-p:NuGetAudit=false'
}

Invoke-ModRun -Root $Root -Name 'build-all' -DryRun:$DryRun `
    -Describe { param($mod) "dotnet $((Get-BuildArgs $mod) -join ' ')" } `
    -Action { param($mod) $buildArgs = Get-BuildArgs $mod; dotnet @buildArgs }
