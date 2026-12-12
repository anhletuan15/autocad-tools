@echo off
chcp 65001 >nul
setlocal
set "SRC=%~dp0CADTools.bundle"
set "DST=%APPDATA%\Autodesk\ApplicationPlugins\CADTools.bundle"
echo Dang cai CADTools vao: %DST%
if exist "%DST%" rmdir /s /q "%DST%"
xcopy "%SRC%" "%DST%\" /e /i /y >nul
powershell -NoProfile -Command "Get-ChildItem -LiteralPath '%DST%' -Recurse | Unblock-File" 2>nul
echo.
echo Xong! Hay dong va mo lai AutoCAD 2025/2026. Tab "CAD Tools" se hien tren Ribbon.
pause
