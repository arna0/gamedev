@echo off
setlocal
cd /d "%~dp0"
if not exist "Builds\WebGL\index.html" (
    echo In Unity, choose Kinetic Shadow ^> Build WebGL first.
    pause
    exit /b 1
)
echo Keep this window open while playing. Press Ctrl+C to stop the server.
node serve.mjs --open
if errorlevel 1 pause
