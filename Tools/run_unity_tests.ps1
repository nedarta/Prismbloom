param(
    [string]$Unity = $env:UNITY_PATH,
    [string]$ProjectPath = (Resolve-Path "$PSScriptRoot\..").Path,
    [ValidateSet('EditMode', 'PlayMode')]
    [string]$Platform = 'EditMode'
)

if (-not $Unity) {
    $candidates = @()
    $candidates += Get-ChildItem 'C:\Program Files\Unity\Hub\Editor' -Directory -ErrorAction SilentlyContinue
    $candidates += Get-ChildItem 'C:\Users\*\Unity' -Directory -ErrorAction SilentlyContinue |
        ForEach-Object { Get-ChildItem $_.FullName -Directory -ErrorAction SilentlyContinue }
    foreach ($c in ($candidates | Sort-Object Name -Descending)) {
        $exe = Join-Path $c.FullName 'Editor\Unity.exe'
        if (Test-Path $exe) { $Unity = $exe; break }
    }
}
if (-not $Unity -or -not (Test-Path $Unity)) { throw "Unity.exe not found. Set UNITY_PATH." }

$builds = Join-Path $ProjectPath 'Builds'
New-Item -ItemType Directory -Force $builds | Out-Null
$results = Join-Path $builds "$Platform-tests.xml"
$log = Join-Path $builds "$Platform-tests.log"

$process = Start-Process -FilePath $Unity -Wait -PassThru -ArgumentList @(
    '-batchmode', '-projectPath', $ProjectPath,
    '-runTests', '-testPlatform', $Platform,
    '-testResults', $results, '-logFile', $log
)

if (Test-Path $results) {
    [xml]$xml = Get-Content $results
    $run = $xml.'test-run'
    Write-Host "Tests: passed=$($run.passed) failed=$($run.failed) total=$($run.total)"
}
if ($process.ExitCode -ne 0) {
    Write-Host "Unity tests failed with exit code $($process.ExitCode). See $log"
    exit $process.ExitCode
}
