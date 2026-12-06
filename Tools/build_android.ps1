param(
    [string]$Unity = $env:UNITY_PATH,
    [string]$ProjectPath = (Resolve-Path "$PSScriptRoot\..").Path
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

if (-not $Unity -or -not (Test-Path $Unity)) {
    throw "Unity.exe not found. Set UNITY_PATH or pass -Unity <path>."
}

$logDir = Join-Path $ProjectPath 'Builds'
New-Item -ItemType Directory -Force $logDir | Out-Null
$log = Join-Path $logDir 'build.log'

Write-Host "Unity:   $Unity"
Write-Host "Project: $ProjectPath"
Write-Host "Log:     $log"

$process = Start-Process -FilePath $Unity -Wait -PassThru -ArgumentList @(
    '-batchmode', '-quit', '-projectPath', $ProjectPath,
    '-executeMethod', 'Prismbloom.EditorTools.BuildScript.Build',
    '-logFile', $log
)

if ($process.ExitCode -ne 0) {
    Write-Host "Build failed with exit code $($process.ExitCode). Last log lines:"
    Get-Content $log -Tail 40
    exit $process.ExitCode
}

$apk = Join-Path $ProjectPath 'Builds\Android\Prismbloom.apk'
if (-not (Test-Path $apk)) { throw "Unity exited 0 but $apk is missing. Check $log." }
Write-Host "APK: $apk"
