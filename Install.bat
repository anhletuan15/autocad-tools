@echo off
chcp 65001 >nul
setlocal
set "SRC=%~dp0CADTools.bundle"
set "DST=%APPDATA%\Autodesk\ApplicationPlugins\CADTools.bundle"
tasklist /FI "IMAGENAME eq acad.exe" 2>nul | find /I "acad.exe" >nul
if not errorlevel 1 (
  echo.
  echo AutoCAD dang mo. Hay DONG AutoCAD roi chay lai Install.bat.
  echo.
  pause
  exit /b 1
)
echo Dang cai CADTools vao: %DST%
if exist "%DST%" rmdir /s /q "%DST%"
if exist "%DST%" (
  echo Khong xoa duoc ban cu ^(file dang bi khoa^). Hay khoi dong lai may roi thu lai.
  pause
  exit /b 1
)
xcopy "%SRC%" "%DST%\" /e /i /y >nul
if errorlevel 1 (echo Loi khi copy file! & pause & exit /b 1)
powershell -NoProfile -Command "Get-ChildItem -LiteralPath '%DST%' -Recurse | Unblock-File" 2>nul
echo.
echo Xong! Hay dong va mo lai AutoCAD 2025/2026. Tab "CAD Tools" se hien tren Ribbon.
pause
