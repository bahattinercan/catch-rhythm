# Run Unity EditMode tests in batch mode from the repository root with:
#   .\unity-tests.ps1
# Results are written to TestResults/editmode.xml and TestResults/editmode.log.
$ErrorActionPreference = 'Stop'
$repoRoot = $PSScriptRoot
$resultsDirectory = Join-Path $repoRoot 'TestResults'
New-Item -ItemType Directory -Force -Path $resultsDirectory | Out-Null
$resultsPath = Join-Path $resultsDirectory 'editmode.xml'
$logPath = Join-Path $resultsDirectory 'editmode.log'
$unityPath = 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe'
$arguments = "-batchmode -projectPath `"$repoRoot`" -runTests -testPlatform EditMode -testResults `"$resultsPath`" -logFile `"$logPath`""
$unityProcess = Start-Process -FilePath $unityPath -ArgumentList $arguments -Wait -PassThru -NoNewWindow

if (-not (Test-Path -LiteralPath $resultsPath -PathType Leaf)) {
    Write-Error "Unity did not produce test results at $resultsPath. Unity exit code: $($unityProcess.ExitCode)"
    exit 1
}

[xml]$testResults = Get-Content -LiteralPath $resultsPath -Raw
$testRun = $testResults.SelectSingleNode('/test-run')
if ($null -eq $testRun) {
    Write-Error "NUnit XML has no test-run element: $resultsPath"
    exit 1
}
$total = [int]$testRun.GetAttribute('total')
$passed = [int]$testRun.GetAttribute('passed')
$failed = [int]$testRun.GetAttribute('failed')
$skipped = [int]$testRun.GetAttribute('skipped')
Write-Output "NUnit summary: total=$total passed=$passed failed=$failed skipped=$skipped"
if ($failed -gt 0 -or $unityProcess.ExitCode -ne 0) {
    exit 1
}
