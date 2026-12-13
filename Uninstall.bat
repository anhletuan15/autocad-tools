@echo off
chcp 65001 >nul
set "DST=%APPDATA%\Autodesk\ApplicationPlugins\CADTools.bundle"
if exist "%DST%" (rmdir /s /q "%DST%" & echo Da go CADTools.) else (echo Khong tim thay CADTools.)
echo Hay dong va mo lai AutoCAD.
pause
