@echo off
rem CampusBite'i tek tikla baslatir: Docker, alti servis, ekran ve tarayici.
cd /d "%~dp0"

curl -s -o nul http://localhost:5173
if not errorlevel 1 (
    echo Site zaten acik.
    start "" http://localhost:5173
    exit /b 0
)

docker start campus-postgres campus-rabbitmq campus-mailpit
if errorlevel 1 (
    echo.
    echo Docker'a ulasilamadi. Docker Desktop'i ac, hazir olunca tekrar dene.
    pause
    exit /b 1
)

rem Her servis kendi penceresinde calisir; pencereyi kapatinca servis durur.
start "Identity.Service" /min cmd /k dotnet run --project Identity.Service
start "FoodQr.Service" /min cmd /k dotnet run --project FoodQr.Service
start "ProjectMatch.Service" /min cmd /k dotnet run --project ProjectMatch.Service
start "LostFound.Service" /min cmd /k dotnet run --project LostFound.Service
start "Events.Service" /min cmd /k dotnet run --project Events.Service
start "Sharing.Service" /min cmd /k dotnet run --project Sharing.Service
start "Frontend" /min cmd /k npm run dev --prefix Frontend

echo Servisler aciliyor, biraz bekle...
for %%p in (5101 5181 5291 5391 5491 5591 5173) do call :bekle %%p
start "" http://localhost:5173
exit /b 0

:bekle
rem Servis cevap verene kadar dener, en fazla yaklasik 2 dakika.
for /l %%i in (1,1,120) do (
    curl -s -o nul http://localhost:%1
    if not errorlevel 1 exit /b 0
    ping -n 2 127.0.0.1 >nul
)
echo %1 portundaki servis acilmadi. Gorev cubugundaki penceresinde hataya bak.
pause
exit /b 1
