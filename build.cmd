@echo off
cd /d "%~dp0"
setlocal
set "Builder=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe"
"%Builder%" ReadingRuler.csproj /nologo /verbosity:minimal
if errorlevel 1 exit /b 1
if "%1"=="test" "%Builder%" ReadingRuler.csproj /nologo /verbosity:minimal /p:RunChecks=true


