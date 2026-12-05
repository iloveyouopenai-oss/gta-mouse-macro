@echo off
setlocal
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe

if not exist "%CSC%" (
    echo [ERROR] Could not find .NET Framework C# compiler at %CSC%
    pause
    exit /b 1
)

echo Compiling MouseMacro.exe ...
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:"%~dp0MouseMacro.exe" /reference:System.dll,System.Drawing.dll,System.Windows.Forms.dll "%~dp0MouseMacro.cs"

if errorlevel 1 (
    echo [ERROR] Build failed!
    pause
    exit /b 1
)

echo [OK] Build succeeded: %~dp0MouseMacro.exe
endlocal
