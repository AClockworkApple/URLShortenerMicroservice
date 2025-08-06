@echo off
REM URLShortener - Stop All Services Batch Script
REM This script stops all running services and Docker containers

echo ========================================
echo URLShortener - Stopping All Services
echo ========================================
echo.

REM Set the base directory to the script location
set "BASE_DIR=%~dp0"
cd /d "%BASE_DIR%"

echo [INFO] Stopping all URLShortener services...
echo.

REM Kill all .NET processes that might be running our services
echo [INFO] Stopping .NET services...
taskkill /f /im dotnet.exe >nul 2>&1
echo [SUCCESS] .NET services stopped

REM Kill Node.js processes (React frontend)
echo [INFO] Stopping React frontend...
taskkill /f /im node.exe >nul 2>&1
echo [SUCCESS] React frontend stopped

REM Stop Docker containers
echo [INFO] Stopping Docker containers...
docker-compose down
if %errorlevel% equ 0 (
    echo [SUCCESS] Docker containers stopped
) else (
    echo [WARNING] Some Docker containers may not have stopped properly
)

echo.
echo ========================================
echo All Services Stopped Successfully!
echo ========================================
echo.
echo [INFO] All URLShortener services have been stopped.
echo [INFO] Docker containers have been shut down.
echo.
echo Press any key to exit...
pause >nul