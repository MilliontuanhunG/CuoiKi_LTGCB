@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Copy-NeonAscent.ps1"
if errorlevel 1 (
  echo Could not copy the diagram. See the error above.
) else (
  echo Diagram copied with a fresh timestamp. Click the Machinations canvas and press Ctrl+V within 10 minutes.
)
pause
