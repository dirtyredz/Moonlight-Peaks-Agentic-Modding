# Shared loop for build-all.ps1 and pack-all.ps1: find the mods, run one action per mod, keep going
# past failures, log to .tmp/<name>.log and exit with OK (0) or FAILED (1). Dot-source only.
function Invoke-ModRun {
    param(
        [string]$Root,
        [string]$Name,
        [switch]$DryRun,
        [scriptblock]$Describe,  # ($mod) -> lines saying what would run
        [scriptblock]$Action     # ($mod) -> runs it; throws or leaves a nonzero exit code on failure
    )
    $ErrorActionPreference = 'Stop'
    $Root = (Resolve-Path -LiteralPath $Root).ProviderPath
    $modsDir = Join-Path $Root 'mods'
    $mods = @(
        if (Test-Path -LiteralPath $modsDir) {
            Get-ChildItem -LiteralPath $modsDir -Directory |
                Where-Object { Test-Path (Join-Path $_.FullName 'src\*.csproj') } |
                Sort-Object Name
        }
    )

    $log = $null
    if (-not $DryRun) {
        $logs = Join-Path $Root '.tmp'
        [void][IO.Directory]::CreateDirectory($logs)
        $log = Join-Path $logs "$Name.log"
        Set-Content -LiteralPath $log -Value $null
    }
    function Write-Line {
        process {
            if ($log) { $_ | Tee-Object -FilePath $log -Append } else { $_ }
        }
    }

    $mode = if ($DryRun) { ' (dry run, nothing is changed)' } else { '' }
    "$Name in $Root - $($mods.Count) mods$mode" | Write-Line
    $results = @()
    foreach ($mod in $mods) {
        "== $($mod.Name) ==" | Write-Line
        try {
            & $Describe $mod | Write-Line
            if (-not $DryRun) {
                # Native stderr must be logged, not turned into a terminating error.
                $ErrorActionPreference = 'Continue'
                $global:LASTEXITCODE = 0
                & $Action $mod 2>&1 | ForEach-Object { "$_" } | Write-Line
                $code = $LASTEXITCODE
                $ErrorActionPreference = 'Stop'
                if ($code -ne 0) { throw "exited $code" }
            }
            $results += [pscustomobject]@{ Mod = $mod.Name; Ok = $true; Note = '' }
        }
        catch {
            $ErrorActionPreference = 'Stop'
            $results += [pscustomobject]@{ Mod = $mod.Name; Ok = $false; Note = "$_" }
            "$($mod.Name) FAILED - $_" | Write-Line
        }
    }

    'Summary:' | Write-Line
    foreach ($r in $results) {
        $(if ($r.Ok) { "  OK      $($r.Mod)" } else { "  FAILED  $($r.Mod) - $($r.Note)" }) | Write-Line
    }
    if ($log) { "Log: $log" }

    $failed = @($results | Where-Object { -not $_.Ok })
    if (-not $mods.Count) {
        "FAILED - no mods with src/*.csproj under $modsDir" | Write-Line
        exit 1
    }
    if ($failed.Count) {
        "FAILED ($($failed.Count)/$($mods.Count)) $($failed.Mod -join ', ')" | Write-Line
        exit 1
    }
    "OK ($($mods.Count)/$($mods.Count))" | Write-Line
    exit 0
}
