@echo off
setlocal
cd /d "%~dp0"
set "fx=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" exit /b 1
if not exist build mkdir build
set "refs=/r:System.Net.Http.dll,System.Web.Extensions.dll,System.Xaml.dll,System.Drawing.dll /lib:%fx%\WPF /r:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,UIAutomationTypes.dll,UIAutomationProvider.dll"
set "opts=/nologo /optimize+ /warn:4 /warnaserror+ /codepage:65001 /resource:src\Tema.xaml,Tema /resource:src\Acceso.xaml,Acceso %refs%"
"%fx%\csc.exe" /nologo /out:build\Icono.exe /r:System.Drawing.dll tests\Icono.cs
if errorlevel 1 exit /b 1
build\Icono.exe
if errorlevel 1 exit /b 1
"%fx%\csc.exe" %opts% /target:winexe /win32icon:build\marca.ico /win32manifest:src\app.manifest /out:FarmaStock.exe src\*.cs
if errorlevel 1 exit /b 1
"%fx%\csc.exe" %opts% /target:exe /main:Pruebas /out:build\Pruebas.exe src\*.cs tests\Pruebas.cs
exit /b %errorlevel%

