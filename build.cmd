@echo off
setlocal
cd /d "%~dp0"
if not exist dist mkdir dist
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:dist\PinSave.exe /win32icon:assets\PinSave.ico /resource:assets\logo.png,logo.png src\PinSave.cs src\UI.cs
exit /b %errorlevel%
