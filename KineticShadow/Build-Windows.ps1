param(
    [string]$Editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe'
)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$log = Join-Path $PSScriptRoot 'Logs/WindowsBuild.log'
New-Item -ItemType Directory -Path (Split-Path $log) -Force | Out-Null
$flags = "-batchmode -quit -projectPath `"$PSScriptRoot`" -buildTarget Win64 -executeMethod WebGLBuild.Windows -logFile `"$log`""
$process = Start-Process -FilePath $Editor -ArgumentList $flags -PassThru -WindowStyle Hidden
$process.WaitForExit()
if ($process.ExitCode -ne 0 -or !(Test-Path 'Builds/Windows/KineticShadow.exe') -or
    !(Select-String -Quiet -SimpleMatch 'Build Finished, Result: Success' -Path $log)) {
    throw "Windows build failed. See $log"
}
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$out = Join-Path $PSScriptRoot "Builds/KineticShadow-Windows-$stamp"
New-Item -ItemType Directory -Path $out | Out-Null
Get-ChildItem -LiteralPath 'Builds/Windows' | Where-Object {
    $_.Name -notmatch 'DoNotShip|DontShip|BackUpThisFolder|BurstDebugInformation|\.pdb$'
} | Copy-Item -Destination $out -Recurse
Copy-Item -LiteralPath 'README.md','DEMO.md','PLAYTEST.md','CREDITS.md','Jury.pdf' -Destination $out
Compress-Archive -Path "$out/*" -DestinationPath "$out.zip" -CompressionLevel Fastest
Get-FileHash -Algorithm SHA256 -LiteralPath "$out.zip" | Format-List
