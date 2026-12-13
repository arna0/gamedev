param(
    [string]$Editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe',
    [switch]$RecordCourse,
    [switch]$Soak,
    [switch]$Build
)
$ErrorActionPreference = 'Stop'
$logs = Join-Path $PSScriptRoot 'Logs'
New-Item -ItemType Directory -Path $logs -Force | Out-Null

function Invoke-ExtractionCheck([string]$Name, [string]$Method, [string]$Success, [string]$Flags) {
    $log = Join-Path $logs "$Name.log"
    $arguments = "-batchmode $Flags -projectPath `"$PSScriptRoot`" -buildTarget WebGL -executeMethod $Method -logFile `"$log`""
    $unity = Start-Process -FilePath $Editor -ArgumentList $arguments -PassThru -WindowStyle Hidden
    $unity.WaitForExit()
    $errors = Select-String -Path $log -Pattern 'error CS\d+|^\w+Exception:|^Assertion failed|^FAILED:|^Shader error'
    if ($unity.ExitCode -ne 0 -or $errors -or !(Select-String -Quiet -SimpleMatch $Success -Path $log)) {
        $errors | Select-Object -First 10 | ForEach-Object { Write-Output $_.Line }
        throw "Check failed. See $log"
    }
    Select-String -Path $log -Pattern '^PASS:|^EXTRACTION CHECKS COMPLETE|Build Finished, Result:' |
        ForEach-Object { Write-Output $_.Line }
}

$testFlags = if ($Soak) { '-soak' } else { '' }
if ($RecordCourse) { $testFlags += ' -recordCourse' }
Invoke-ExtractionCheck 'ExtractionChecks' 'KineticShadow.Escape.EscapeChecks.Run' 'EXTRACTION CHECKS COMPLETE' $testFlags
if ($Build) {
    $previous = $env:BINARYEN_CORES, $env:EMCC_CORES
    try {
        $env:BINARYEN_CORES = '2'
        $env:EMCC_CORES = '2'
        Invoke-ExtractionCheck 'ExtractionBuild' 'WebGLBuild.Run' 'Build Finished, Result: Success' '-quit'
    }
    finally {
        $env:BINARYEN_CORES, $env:EMCC_CORES = $previous
    }
}
