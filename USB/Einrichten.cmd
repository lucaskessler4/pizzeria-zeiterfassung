@echo off
setlocal
set "appdir=%LOCALAPPDATA%\Programs\Don Camillo"
if not exist "%appdir%" mkdir "%appdir%"
copy /Y "%~dp0DonCamillo.exe" "%appdir%\DonCamillo.exe" >nul
if errorlevel 1 goto failed
powershell -NoProfile -Command "$s=(New-Object -ComObject WScript.Shell).CreateShortcut([IO.Path]::Combine([Environment]::GetFolderPath('DesktopDirectory'),'Don Camillo.lnk')); $s.TargetPath=[IO.Path]::Combine($env:LOCALAPPDATA,'Programs','Don Camillo','DonCamillo.exe'); $s.Save()"
if errorlevel 1 goto failed
start "" "%appdir%\DonCamillo.exe"
exit /b 0
:failed
echo Einrichtung fehlgeschlagen. Bitte eine laufende Don-Camillo-Instanz schliessen und erneut versuchen.
pause
exit /b 1
