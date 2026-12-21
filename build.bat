@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32icon:headset.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:HeadsetBattery.exe HeadsetBattery.cs
pause
