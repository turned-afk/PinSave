@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:PinSave.exe /win32icon:assets\PinSave.ico /resource:assets\logo.png,logo.png PinSave.cs UI.cs
