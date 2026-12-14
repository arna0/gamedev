param(
    [string] $Archive,
    [switch] $Rehearse
)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
if (!$Archive) {
    $Archive=(Get-ChildItem 'Builds/KineticShadow-Windows-*.zip' | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName
}
if (!$Archive) { throw 'Build the Windows ZIP before verifying.' }
$stamp=Get-Date -Format 'yyyyMMdd-HHmmss'
$dir=Join-Path $PSScriptRoot "Builds/Check-$stamp"
Expand-Archive -LiteralPath $Archive -DestinationPath $dir
$exe=Join-Path $dir 'KineticShadow.exe'
$size=(Get-ChildItem $dir -Recurse -File | Measure-Object -Property Length -Sum).Sum
"Fresh extraction $dir ($size bytes)"
$count=if($Rehearse){2}else{1}
$mode=if($Rehearse){'-juryRehearsal'}else{'-verifyCourse'}
for($i=1;$i -le $count;$i++) {
    $log=Join-Path $dir "Tour-$i.log"
    $flags="-batchmode $mode -screen-width 960 -screen-height 540 -screen-fullscreen 0 -logFile "+[char]34+$log+[char]34
    $process=Start-Process -FilePath $exe -WorkingDirectory $dir -ArgumentList $flags -WindowStyle Hidden -PassThru
    if(!$process.WaitForExit(390000)){
        $process.Kill()
        throw "Tour $i timed out. See $log"
    }
    $lines=Get-Content -LiteralPath $log
    $lines -match '^(TOUR|FIELD )'
    if($process.ExitCode -ne 0 -or !($lines -match '^TOUR COMPLETE') -or
        ($lines -match 'TOUR FAILED|\w+Exception:|missing (script|reference)|referenced script .*missing|crash!!!|shader .*not supported|failed to load')) {
        throw "Tour $i failed. See $log"
    }
}
