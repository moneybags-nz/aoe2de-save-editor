@echo off
setlocal
pushd "%~dp0"
set "FW=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FW%\csc.exe" (
  echo A 64-bit Windows installation with .NET Framework 4.8 is required.
  popd
  exit /b 1
)
"%FW%\csc.exe" /nologo /target:winexe /win32icon:Editor.ico /platform:x64 /optimize+ /out:"..\AoE2SaveEditor.exe" /main:Stockpile.Editor /r:"%FW%\WPF\PresentationCore.dll" /r:"%FW%\WPF\PresentationFramework.dll" /r:"%FW%\WPF\WindowsBase.dll" /r:"%FW%\System.Xaml.dll" /resource:"Editor.xaml",Editor.xaml Values.cs PlayerHint.cs SaveWriter.cs Editor.cs
set "err=%errorlevel%"
popd
exit /b %err%
