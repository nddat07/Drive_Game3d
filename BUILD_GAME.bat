@echo off
cd /d "%~dp0"
if exist Build\DrivingSim3D.exe goto run
for /d %%D in ("%ProgramFiles%\Unity\Hub\Editor\2022.3*") do set "U=%%D\Editor\Unity.exe"
if not defined U (echo Chua thay Unity 2022.3 LTS. Cai bang Unity Hub roi chay lai. & pause & exit /b 1)
echo Dang build, lan dau mat vai phut. Hay dong Unity Editor truoc.
"%U%" -batchmode -quit -projectPath "%CD%" -executeMethod Builder.Setup -logFile setup.log || goto fail
"%U%" -batchmode -quit -projectPath "%CD%" -executeMethod Builder.BuildWindows -logFile build.log || goto fail
:run
where python >nul 2>nul && start "AI" /min python Python\ai_server.py
start "" Build\DrivingSim3D.exe
exit /b
:fail
echo Build loi. Gui lai file setup.log hoac build.log.
pause
