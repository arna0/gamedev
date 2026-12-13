# Produce a portable offline folder without exporting the Unity project or its caches.
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$build = Join-Path $PSScriptRoot 'Builds/WebGL'
$report = Join-Path $PSScriptRoot 'Logs/ExtractionBuild.log'
if (!(Test-Path $report) -or !(Select-String -SimpleMatch -Quiet -Path $report -Pattern 'Build Finished, Result: Success')) {
    throw 'A successful Test-Extraction.ps1 -Build is required before packaging.'
}
$files = Get-ChildItem -LiteralPath "$build/Build" -File
if ($files.Count -lt 4 -or !(Test-Path "$build/index.html")) { throw 'The WebGL build is incomplete.' }
$lastChange = Get-ChildItem -LiteralPath 'Assets/_Project','Assets/WebGLTemplates','Assets/Sprites' -File -Recurse |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($lastChange.LastWriteTime -gt (Get-Item $report).LastWriteTime) {
    throw "Sources changed since building. Check $($lastChange.FullName) and rebuild."
}
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$out = Join-Path $PSScriptRoot "Builds/KineticShadow-$stamp"
$assets = Join-Path $out 'Builds/WebGL'
New-Item -ItemType Directory -Path $assets -Force | Out-Null
Copy-Item -LiteralPath "$build/index.html","$build/Build" -Destination $assets -Recurse
Copy-Item -LiteralPath 'Play Unity.cmd','serve.mjs','README.md','DEMO.md','PLAYTEST.md','CREDITS.md','Jury.pdf','test-webgl.mjs' -Destination $out
Compress-Archive -Path "$out/*" -DestinationPath "$out.zip" -CompressionLevel Fastest
Get-FileHash -Algorithm SHA256 -LiteralPath "$out.zip" | Format-List
