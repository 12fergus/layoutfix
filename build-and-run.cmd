@echo off
rem Closes a running LayoutFix, builds (restore, build, test, publish, zip, installer if Inno Setup exists) and starts the new build.
rem Full output: build.log
cd /d "%~dp0"
del /q build.done 2>nul
taskkill /im LayoutFix.exe /f >nul 2>&1
timeout /t 1 /nobreak >nul
powershell -NoProfile -ExecutionPolicy Bypass -Command "& { & .\build.ps1 *>&1 | Tee-Object -FilePath build.log; \"EXITCODE=$LASTEXITCODE\" | Out-File -Append build.log }"
if exist artifacts\publish\win-x64\LayoutFix.exe start "" "artifacts\publish\win-x64\LayoutFix.exe"
echo finished> build.done
