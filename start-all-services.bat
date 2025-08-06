@echo off
REM URLShortener - Start All Services Batch Script
REM This script starts all microservices, API Gateway, and React frontend simultaneously

echo ========================================
echo URLShortener - Starting All Services
echo ========================================
echo.

REM Set the base directory to the script location
set "BASE_DIR=%~dp0"
cd /d "%BASE_DIR%"

echo [INFO] Base directory: %BASE_DIR%
echo.

REM Check if Docker is running
echo [INFO] Checking Docker status...
docker version >nul 2>&1
if %errorlevel% neq 0 (
    echo [ERROR] Docker is not running or not installed!
    echo [INFO] Please start Docker Desktop and try again.
    pause
    exit /b 1
)
echo [SUCCESS] Docker is running
echo.

REM Check if .NET is installed
echo [INFO] Checking .NET installation...
dotnet --version >nul 2>&1
if %errorlevel% neq 0 (
    echo [ERROR] .NET is not installed or not in PATH!
    echo [INFO] Please install .NET SDK and try again.
    pause
    exit /b 1
)
echo [SUCCESS] .NET is available
echo.

REM Check if Node.js is installed
echo [INFO] Checking Node.js installation...
node --version >nul 2>&1
if %errorlevel% neq 0 (
    echo [ERROR] Node.js is not installed or not in PATH!
    echo [INFO] Please install Node.js and try again.
    pause
    exit /b 1
)
echo [SUCCESS] Node.js is available
echo.

REM Start Infrastructure (Docker Compose)
echo ========================================
echo Starting Infrastructure (Redis + SQL Server)
echo ========================================
echo [INFO] Starting Docker containers...
docker-compose up -d
if %errorlevel% neq 0 (
    echo [ERROR] Failed to start Docker containers!
    pause
    exit /b 1
)
echo [SUCCESS] Infrastructure started successfully
echo.

REM Wait for infrastructure to be ready
echo [INFO] Waiting for infrastructure to be ready...
timeout /t 10 /nobreak >nul
echo.

REM Start all .NET services in separate windows
echo ========================================
echo Starting .NET Services
echo ========================================

REM Start User Service
echo [INFO] Starting User Service...
start "URLShortener - User Service" cmd /k "cd /d \"%BASE_DIR%\URLShortener.UserService\" && echo Starting User Service on ports 5100/5101... && dotnet run"

REM Wait a moment between service starts
timeout /t 3 /nobreak >nul

REM Start URL Service
echo [INFO] Starting URL Service...
start "URLShortener - URL Service" cmd /k "cd /d \"%BASE_DIR%\URLShortener.UrlService\" && echo Starting URL Service on ports 5000/5001... && dotnet run"

REM Wait a moment between service starts
timeout /t 3 /nobreak >nul

REM Start API Gateway
echo [INFO] Starting API Gateway...
start "URLShortener - API Gateway" cmd /k "cd /d \"%BASE_DIR%\URLShortener.ApiGateway\" && echo Starting API Gateway on ports 5280/5281... && dotnet run"

REM Wait a moment between service starts
timeout /t 3 /nobreak >nul

REM Start Web App Server
echo [INFO] Starting Web App Server...
start "URLShortener - Web App Server" cmd /k "cd /d \"%BASE_DIR%\URLShortener.WebApp\URLShortener.WebApp.Server\" && echo Starting Web App Server on ports 5200/5201... && dotnet run"

REM Wait for backend services to start
echo [INFO] Waiting for backend services to initialize...
timeout /t 15 /nobreak >nul

REM Start React Frontend
echo ========================================
echo Starting React Frontend
echo ========================================
echo [INFO] Starting React development server...
start "URLShortener - React Frontend" cmd /k "cd /d \"%BASE_DIR%\URLShortener.WebApp\urlshortener.webapp.client\" && echo Starting React frontend on port 3000... && npm run dev"

echo.
echo ========================================
echo All Services Started Successfully!
echo ========================================
echo.
echo Services running on:
echo - Redis Server:        localhost:6379
echo - Redis Commander:     http://localhost:8081
echo - SQL Server:          localhost:1433
echo - User Service:        https://localhost:5101 (HTTP: 5100)
echo - URL Service:         https://localhost:5001 (HTTP: 5000)
echo - API Gateway:         https://localhost:5281 (HTTP: 5280)
echo - Web App Server:      https://localhost:5201 (HTTP: 5200)
echo - React Frontend:      http://localhost:3000
echo.
echo [INFO] All services are starting in separate windows.
echo [INFO] Please wait a few moments for all services to fully initialize.
echo [INFO] You can access the application at: http://localhost:3000
echo.
echo [INFO] To stop all services:
echo   1. Close all service windows
echo   2. Run: docker-compose down
echo.
echo Press any key to exit this window...
pause >nul