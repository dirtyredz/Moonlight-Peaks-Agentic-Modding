# Build and run each standalone suite, including the plugin build, without deploying.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$logs = Join-Path $root '.tmp'
[void][IO.Directory]::CreateDirectory($logs)
$log = Join-Path $logs 'test-mods.log'
$required = 'ChestLabels', 'CoffinBreak', 'DeadReckoning', 'FangtasticPalette', 'FormLock',
    'LastSwing', 'ModNook', 'MoonlightTogether', 'PlantPeek', 'PurrtasticPalette', 'Transplant', 'Vampscape'
$mods = Join-Path $root 'mods'
$found = @(
    if (Test-Path $mods) {
        Get-ChildItem $mods -Directory |
            Where-Object { Test-Path (Join-Path $_.FullName 'src\*.csproj') } |
            ForEach-Object Name
    }
)
$names = @($required + $found | Sort-Object -Unique)
$failed = @()
"Testing $($names.Count) mods" | Tee-Object -FilePath $log
foreach ($name in $names) {
    "== $name ==" | Tee-Object -FilePath $log -Append
    try {
        $dir = Join-Path $mods $name
        foreach ($folder in 'src', 'tests') {
            $projects = @(Get-ChildItem (Join-Path $dir $folder) -File -Filter '*.csproj')
            $expected = if ($folder -eq 'src') { "$name.csproj" } else { "$name.Tests.csproj" }
            if ($projects.Count -ne 1 -or $projects[0].Name -ne $expected) {
                throw "Expected exactly $folder/$expected"
            }
        }
        dotnet run --project $projects[0].FullName -c Release -p:SkipDeploy=true -p:NuGetAudit=false |
            Tee-Object -FilePath $log -Append
        if ($LASTEXITCODE -ne 0) { throw "dotnet exited $LASTEXITCODE" }
        "$name OK" | Tee-Object -FilePath $log -Append
    }
    catch {
        $failed += $name
        "$name FAILED - $_" | Tee-Object -FilePath $log -Append
    }
}
if ($failed.Count) {
    "FAILED ($($failed.Count)/$($names.Count)) $($failed -join ', ')" | Tee-Object -FilePath $log -Append
    exit 1
}
"OK ($($names.Count)/$($names.Count))" | Tee-Object -FilePath $log -Append
