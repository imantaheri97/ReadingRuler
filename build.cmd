@echo off
cd /d "%~dp0"
if not exist dist mkdir dist
set CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /codepage:65001 /optimize+ /target:winexe /win32manifest:app.manifest /win32icon:eye.ico /out:dist\ReadingRuler.exe Ruler.cs
if errorlevel 1 exit /b 1
if "%1"=="test" "%CSC%" /nologo /codepage:65001 /win32icon:eye.ico /main:Check /win32manifest:app.manifest /out:dist\Check.exe Ruler.cs tests\Check.cs


