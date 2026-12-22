@echo off
setlocal
cd /d "%~dp0"
set "UNITY=C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe"
if not exist "%UNITY%" exit /b 2
start "" /wait "%UNITY%" -batchmode -quit -buildTarget WebGL -projectPath "%CD%" -executeMethod StudioBuild.Web -logFile "%CD%\WebBuild.log"
if errorlevel 1 exit /b 1
findstr /C:"MARK SIX WEB BUILT" WebBuild.log || exit /b 1
tar.exe -a -cf Build/MarkSix-Web.zip -C Build/Web index.html Build StreamingAssets
exit /b %errorlevel%
