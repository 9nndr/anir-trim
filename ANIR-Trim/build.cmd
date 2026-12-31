@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (echo csc.exe not found & pause & exit /b 1)
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /platform:anycpu /win32manifest:src\app.manifest /out:AnirTrim.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll src\*.cs
set "RC=%ERRORLEVEL%"
echo exit code %RC%
pause
exit /b %RC%
