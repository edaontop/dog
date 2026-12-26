@echo off
cd /d "%~dp0"
taskkill /im Dog.exe /f >nul 2>&1
timeout /t 1 /nobreak >nul
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" goto nocsc
echo Building Dog...
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:dog.ico /out:Dog.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll src\*.cs > build.txt 2>&1
if errorlevel 1 goto failed
start "" "%~dp0Dog.exe"
exit /b
:nocsc
echo .NET Framework 4 compiler (csc.exe) not found.
pause
exit /b
:failed
echo Build failed. Details are in build.txt.
pause
