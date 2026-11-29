@echo off
chcp 65001 >nul
setlocal

set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo 找不到 .NET Framework 4 的 csc.exe，请先安装 .NET Framework 4.x
  exit /b 1
)

if not exist dist mkdir dist

"%CSC%" /nologo /target:winexe /out:dist\naiwa.exe /win32icon:naiwa.ico ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /resource:assets\idle.png,idle.png ^
  /resource:assets\mouth.png,mouth.png ^
  /resource:assets\chew.png,chew.png ^
  /resource:assets\laugh.png,laugh.png ^
  /resource:assets\baji.wav,baji.wav ^
  /resource:assets\gulp.wav,gulp.wav ^
  /resource:assets\laugh.wav,laugh.wav ^
  src\naiwa_pet.cs

if errorlevel 1 (
  echo 编译失败
  exit /b 1
)
echo 编译成功: dist\naiwa.exe
