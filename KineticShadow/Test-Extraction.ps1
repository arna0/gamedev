param(
    [string]$Editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe',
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

Invoke-ExtractionCheck 'ExtractionChecks' 'KineticShadow.Escape.EscapeChecks.Run' 'EXTRACTION CHECKS COMPLETE' ''
if ($Build) {
    Invoke-ExtractionCheck 'ExtractionBuild' 'WebGLBuild.Run' 'Build Finished, Result: Success' '-quit'
}
