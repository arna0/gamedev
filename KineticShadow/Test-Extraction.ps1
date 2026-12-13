param(
    [string]$Editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe',
    [switch]$RecordCourse,
    [switch]$Soak,
    [switch]$Native,
    [ValidateSet('All','Controls','Reflex','Launch','Story','Records','Presentation')]
    [string]$Group = 'All',
    [switch]$Build
)
$ErrorActionPreference = 'Stop'
if ($Native -and $Build) { throw 'For a standalone Windows build run Build-Windows.ps1.' }
if ($Group -ne 'All' -and ($Build -or $Soak -or $RecordCourse)) { throw 'Build, soak and recording require the All group.' }
$target = if ($Native) { 'Win64' } else { 'WebGL' }
$logs = Join-Path $PSScriptRoot 'Logs'
New-Item -ItemType Directory -Path $logs -Force | Out-Null

function Invoke-ExtractionCheck([string]$Name, [string]$Method, [string]$Success, [string]$Flags) {
    $log = Join-Path $logs "$Name.log"
    $arguments = "-batchmode $Flags -projectPath `"$PSScriptRoot`" -buildTarget $target -executeMethod $Method -logFile `"$log`""
    $unity = Start-Process -FilePath $Editor -ArgumentList $arguments -PassThru -WindowStyle Hidden
    $unity.WaitForExit()
    if ($Name -eq 'ExtractionChecks' -and !(Select-String -Path $log -Quiet -SimpleMatch "CHECK GROUP $Group ")) {
        throw "Unity did not run group $Group. See $log"
    }
    $errors = Select-String -Path $log -Pattern 'error CS\d+|^\w+Exception:|^Assertion failed|^FAILED:|^Shader error'
    if ($unity.ExitCode -ne 0 -or $errors -or !(Select-String -Quiet -SimpleMatch $Success -Path $log)) {
        $errors | Select-Object -First 10 | ForEach-Object { Write-Output $_.Line }
        throw "Check failed. See $log"
    }
    Select-String -Path $log -Pattern '^PASS:|^EXTRACTION CHECKS COMPLETE|Build Finished, Result:' |
        ForEach-Object { Write-Output $_.Line }
}

$testFlags = if ($Soak) { '-soak' } else { '' }
$testFlags += " -checkGroup $Group"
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
