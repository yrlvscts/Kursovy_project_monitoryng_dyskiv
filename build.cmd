@echo off
setlocal
cd /d "%~dp0"
set "COURSE_CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%COURSE_CSC%" set "COURSE_CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%COURSE_CSC%" (
  echo C# compiler not found. Open the project in Visual Studio with .NET Framework 4.8 targeting pack.
  pause
  exit /b 1
)
"%COURSE_CSC%" /nologo /target:winexe /codepage:65001 /warn:4 /out:DiskSpaceMonitor.exe /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll Program.cs MainForm.cs
if errorlevel 1 (
  echo Build failed. Read the compiler messages above.
  pause
  exit /b 1
)
echo Build completed: DiskSpaceMonitor.exe
pause
