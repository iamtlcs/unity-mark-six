@echo off
setlocal
cd /d "%~dp0"
set "UNITY=C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe"
if not exist "%UNITY%" exit /b 2
start "" /wait "%UNITY%" -batchmode -quit -force-d3d11 -projectPath "%CD%" -executeMethod StudioBuild.Build -logFile "%CD%\Build.log"
if errorlevel 1 goto fail
findstr /C:"MARK SIX BUILT" Build.log || goto fail
start "" /wait "%CD%\Build\MarkSix.exe" -batchmode -nographics -checkDraw -logFile "%CD%\Player.log"
if errorlevel 1 goto fail
findstr /C:"PLAYER CHECK PASS" Player.log || goto fail
exit /b 0
:fail
echo Check Build.log and Player.log in the project directory.
exit /b 1
