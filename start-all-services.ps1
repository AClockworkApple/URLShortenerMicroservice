# URLShortener - Start All Services Script
# This script starts all microservices, API Gateway, and React frontend

param(
    [switch]$Production,
    [switch]$Development = $true,
    [switch]$SkipBuild,
    [switch]$Verbose,
    [switch]$Help
)

if ($Help) {
    Write-Host @"
URLShortener - Start All Services Script

USAGE:
    .\start-all-services.ps1 [OPTIONS]

OPTIONS:
    -Production     Start in production mode
    -Development    Start in development mode (default)
    -SkipBuild      Skip building projects before starting
    -Verbose        Show detailed output
    -Help           Show this help message

EXAMPLES:
    .\start-all-services.ps1                    # Start in development mode
    .\start-all-services.ps1 -Production        # Start in production mode
    .\start-all-services.ps1 -SkipBuild         # Start without building
    .\start-all-services.ps1 -Verbose           # Start with detailed output

SERVICES STARTED:
    - Redis Server (Docker)
    - SQL Server (LocalDB)
    - UserService (Port 5100/5101)
    - UrlService (Port 5000/5001)
    - API Gateway (Port 5280/5281)
    - WebApp Server (Port 5200/5201)
    - React Frontend (Port 3000)

REQUIREMENTS:
    - .NET 8 SDK
    - Node.js 18+
    - Docker Desktop
    - SQL Server LocalDB

"@
    exit 0
}

# Configuration
$ErrorActionPreference = "Stop"
$VerbosePreference = if ($Verbose) { "Continue" } else { "SilentlyContinue" }

# Colors for output
$Colors = @{
    Success = "Green"
    Warning = "Yellow"
    Error = "Red"
    Info = "Cyan"
    Header = "Magenta"
}

function Write-ColorOutput {
    param([string]$Message, [string]$Color = "White")
    Write-Host $Message -ForegroundColor $Colors[$Color]
}

function Write-Header {
    param([string]$Title)
    Write-Host ""
    Write-ColorOutput "=" * 60 -Color "Header"
    Write-ColorOutput "  $Title" -Color "Header"
    Write-ColorOutput "=" * 60 -Color "Header"
    Write-Host ""
}

function Test-Prerequisites {
    Write-Header "Checking Prerequisites"
    
    $prerequisites = @()
    
    # Check .NET SDK
    try {
        $dotnetVersion = dotnet --version
        Write-ColorOutput "✓ .NET SDK: $dotnetVersion" -Color "Success"
    } catch {
        Write-ColorOutput "✗ .NET SDK not found" -Color "Error"
        $prerequisites += ".NET 8 SDK"
    }
    
    # Check Node.js
    try {
        $nodeVersion = node --version
        Write-ColorOutput "✓ Node.js: $nodeVersion" -Color "Success"
    } catch {
        Write-ColorOutput "✗ Node.js not found" -Color "Error"
        $prerequisites += "Node.js 18+"
    }
    
    # Check npm
    try {
        $npmVersion = npm --version
        Write-ColorOutput "✓ npm: $npmVersion" -Color "Success"
    } catch {
        Write-ColorOutput "✗ npm not found" -Color "Error"
        $prerequisites += "npm"
    }
    
    # Check Docker
    try {
        $dockerVersion = docker --version
        Write-ColorOutput "✓ Docker: $dockerVersion" -Color "Success"
    } catch {
        Write-ColorOutput "✗ Docker not found" -Color "Error"
        $prerequisites += "Docker Desktop"
    }
    
    # Check SQL Server LocalDB
    try {
        $sqlLocalDb = SqlLocalDB info
        Write-ColorOutput "✓ SQL Server LocalDB available" -Color "Success"
    } catch {
        Write-ColorOutput "✗ SQL Server LocalDB not found" -Color "Error"
        $prerequisites += "SQL Server LocalDB"
    }
    
    if ($prerequisites.Count -gt 0) {
        Write-ColorOutput "Missing prerequisites:" -Color "Error"
        foreach ($prereq in $prerequisites) {
            Write-ColorOutput "  - $prereq" -Color "Error"
        }
        Write-ColorOutput "Please install missing prerequisites and try again." -Color "Error"
        exit 1
    }
    
    Write-ColorOutput "All prerequisites satisfied!" -Color "Success"
}

function Start-Infrastructure {
    Write-Header "Starting Infrastructure Services"
    
    # Start Redis with Docker
    Write-ColorOutput "Starting Redis server..." -Color "Info"
    try {
        # Check if Redis container already exists
        $existingRedis = docker ps -a --filter "name=urlshortener-redis" --format "{{.Names}}"
        
        if ($existingRedis) {
            Write-ColorOutput "Redis container exists, starting..." -Color "Info"
            docker start urlshortener-redis | Out-Null
        } else {
            Write-ColorOutput "Creating new Redis container..." -Color "Info"
            docker run -d --name urlshortener-redis -p 6379:6379 redis:7-alpine | Out-Null
        }
        
        # Wait for Redis to be ready
        $retries = 0
        do {
            Start-Sleep -Seconds 1
            $redisReady = docker exec urlshortener-redis redis-cli ping 2>$null
            $retries++
        } while ($redisReady -ne "PONG" -and $retries -lt 30)
        
        if ($redisReady -eq "PONG") {
            Write-ColorOutput "✓ Redis server started successfully" -Color "Success"
        } else {
            throw "Redis failed to start"
        }
    } catch {
        Write-ColorOutput "✗ Failed to start Redis: $($_.Exception.Message)" -Color "Error"
        exit 1
    }
    
    # Start SQL Server LocalDB
    Write-ColorOutput "Starting SQL Server LocalDB..." -Color "Info"
    try {
        SqlLocalDB start MSSQLLocalDB | Out-Null
        Write-ColorOutput "✓ SQL Server LocalDB started successfully" -Color "Success"
    } catch {
        Write-ColorOutput "✗ Failed to start SQL Server LocalDB: $($_.Exception.Message)" -Color "Error"
        exit 1
    }
}

function Build-Projects {
    if ($SkipBuild) {
        Write-ColorOutput "Skipping build step..." -Color "Warning"
        return
    }
    
    Write-Header "Building Projects"
    
    $projects = @(
        "URLShortener.Shared",
        "URLShortener.UserService", 
        "URLShortener.UrlService",
        "URLShortener.ApiGateway",
        "URLShortener.WebApp\URLShortener.WebApp.Server"
    )
    
    foreach ($project in $projects) {
        Write-ColorOutput "Building $project..." -Color "Info"
        try {
            if ($Production) {
                dotnet build "$project\$project.csproj" --configuration Release --verbosity quiet
            } else {
                dotnet build "$project\$project.csproj" --configuration Debug --verbosity quiet
            }
            Write-ColorOutput "✓ $project built successfully" -Color "Success"
        } catch {
            Write-ColorOutput "✗ Failed to build $project" -Color "Error"
            exit 1
        }
    }
    
    # Build React frontend
    Write-ColorOutput "Installing React dependencies..." -Color "Info"
    try {
        Set-Location "URLShortener.WebApp\urlshortener.webapp.client"
        npm install --silent
        Write-ColorOutput "✓ React dependencies installed" -Color "Success"
        Set-Location "..\..\"
    } catch {
        Write-ColorOutput "✗ Failed to install React dependencies" -Color "Error"
        Set-Location "..\..\"
        exit 1
    }
}

function Start-Services {
    Write-Header "Starting Microservices"
    
    $services = @(
        @{
            Name = "UserService"
            Path = "URLShortener.UserService"
            Port = if ($Production) { "5100" } else { "5101" }
            Url = if ($Production) { "https://localhost:5100" } else { "http://localhost:5101" }
        },
        @{
            Name = "UrlService" 
            Path = "URLShortener.UrlService"
            Port = if ($Production) { "5000" } else { "5001" }
            Url = if ($Production) { "https://localhost:5000" } else { "http://localhost:5001" }
        },
        @{
            Name = "ApiGateway"
            Path = "URLShortener.ApiGateway" 
            Port = if ($Production) { "5280" } else { "5281" }
            Url = if ($Production) { "https://localhost:5280" } else { "http://localhost:5281" }
        },
        @{
            Name = "WebApp.Server"
            Path = "URLShortener.WebApp\URLShortener.WebApp.Server"
            Port = if ($Production) { "5200" } else { "5201" }
            Url = if ($Production) { "https://localhost:5200" } else { "http://localhost:5201" }
        }
    )
    
    $jobs = @()
    
    foreach ($service in $services) {
        Write-ColorOutput "Starting $($service.Name) on port $($service.Port)..." -Color "Info"
        
        $env = if ($Production) { "Production" } else { "Development" }
        
        $job = Start-Job -ScriptBlock {
            param($servicePath, $environment, $verbose)
            Set-Location $servicePath
            if ($verbose) {
                dotnet run --environment $environment
            } else {
                dotnet run --environment $environment 2>$null
            }
        } -ArgumentList $service.Path, $env, $Verbose
        
        $jobs += @{
            Job = $job
            Service = $service
        }
        
        # Wait a moment between service starts
        Start-Sleep -Seconds 2
    }
    
    # Wait for services to start and verify they're running
    Write-ColorOutput "Waiting for services to start..." -Color "Info"
    Start-Sleep -Seconds 10
    
    foreach ($jobInfo in $jobs) {
        $service = $jobInfo.Service
        try {
            # Test if service is responding
            $response = Invoke-WebRequest -Uri "$($service.Url)/health" -TimeoutSec 5 -UseBasicParsing -ErrorAction SilentlyContinue
            if ($response.StatusCode -eq 200) {
                Write-ColorOutput "✓ $($service.Name) is running on $($service.Url)" -Color "Success"
            } else {
                Write-ColorOutput "⚠ $($service.Name) may not be fully ready" -Color "Warning"
            }
        } catch {
            Write-ColorOutput "⚠ $($service.Name) health check failed, but service may still be starting" -Color "Warning"
        }
    }
    
    return $jobs
}

function Start-Frontend {
    Write-Header "Starting React Frontend"
    
    Write-ColorOutput "Starting React development server..." -Color "Info"
    
    $frontendJob = Start-Job -ScriptBlock {
        param($verbose)
        Set-Location "URLShortener.WebApp\urlshortener.webapp.client"
        if ($verbose) {
            npm run dev
        } else {
            npm run dev 2>$null
        }
    } -ArgumentList $Verbose
    
    # Wait for frontend to start
    Start-Sleep -Seconds 5
    
    # Test if frontend is responding
    $retries = 0
    do {
        try {
            $response = Invoke-WebRequest -Uri "http://localhost:3000" -TimeoutSec 3 -UseBasicParsing -ErrorAction SilentlyContinue
            if ($response.StatusCode -eq 200) {
                Write-ColorOutput "✓ React frontend is running on http://localhost:3000" -Color "Success"
                break
            }
        } catch {
            # Frontend might still be starting
        }
        Start-Sleep -Seconds 2
        $retries++
    } while ($retries -lt 15)
    
    if ($retries -eq 15) {
        Write-ColorOutput "⚠ Frontend may still be starting, check http://localhost:3000" -Color "Warning"
    }
    
    return $frontendJob
}

function Show-ServiceStatus {
    Write-Header "Service Status Summary"
    
    $services = @(
        @{ Name = "Redis"; Url = "redis://localhost:6379"; Type = "Infrastructure" },
        @{ Name = "SQL Server LocalDB"; Url = "localhost"; Type = "Infrastructure" },
        @{ Name = "UserService"; Url = if ($Production) { "https://localhost:5100/health" } else { "http://localhost:5101/health" }; Type = "Microservice" },
        @{ Name = "UrlService"; Url = if ($Production) { "https://localhost:5000/health" } else { "http://localhost:5001/health" }; Type = "Microservice" },
        @{ Name = "API Gateway"; Url = if ($Production) { "https://localhost:5280/health" } else { "http://localhost:5281/health" }; Type = "Gateway" },
        @{ Name = "WebApp Server"; Url = if ($Production) { "https://localhost:5200/health" } else { "http://localhost:5201/health" }; Type = "Web Server" },
        @{ Name = "React Frontend"; Url = "http://localhost:3000"; Type = "Frontend" }
    )
    
    Write-ColorOutput "Service Status:" -Color "Info"
    Write-Host ""
    
    foreach ($service in $services) {
        $status = "Unknown"
        $color = "Warning"
        
        try {
            if ($service.Name -eq "Redis") {
                $redisStatus = docker exec urlshortener-redis redis-cli ping 2>$null
                if ($redisStatus -eq "PONG") {
                    $status = "Running"
                    $color = "Success"
                } else {
                    $status = "Stopped"
                    $color = "Error"
                }
            } elseif ($service.Name -eq "SQL Server LocalDB") {
                $sqlStatus = SqlLocalDB info MSSQLLocalDB 2>$null
                if ($sqlStatus -match "Running") {
                    $status = "Running"
                    $color = "Success"
                } else {
                    $status = "Stopped"
                    $color = "Error"
                }
            } else {
                $response = Invoke-WebRequest -Uri $service.Url -TimeoutSec 3 -UseBasicParsing -ErrorAction SilentlyContinue
                if ($response.StatusCode -eq 200) {
                    $status = "Running"
                    $color = "Success"
                } else {
                    $status = "Error"
                    $color = "Error"
                }
            }
        } catch {
            $status = "Stopped"
            $color = "Error"
        }
        
        $nameFormatted = $service.Name.PadRight(20)
        $typeFormatted = $service.Type.PadRight(15)
        Write-Host "  $nameFormatted $typeFormatted " -NoNewline
        Write-ColorOutput $status -Color $color
    }
    
    Write-Host ""
    Write-ColorOutput "Application URLs:" -Color "Info"
    Write-ColorOutput "  Frontend:    http://localhost:3000" -Color "Success"
    Write-ColorOutput "  API Gateway: $(if ($Production) { 'https://localhost:5280' } else { 'http://localhost:5281' })" -Color "Success"
    Write-ColorOutput "  Health:      $(if ($Production) { 'https://localhost:5280/health' } else { 'http://localhost:5281/health' })" -Color "Success"
}

function Wait-ForExit {
    Write-Header "Services Running"
    
    Write-ColorOutput "All services are now running!" -Color "Success"
    Write-Host ""
    Write-ColorOutput "Press Ctrl+C to stop all services and exit" -Color "Info"
    Write-Host ""
    
    try {
        # Keep script running and show periodic status
        while ($true) {
            Start-Sleep -Seconds 30
            Write-ColorOutput "$(Get-Date -Format 'HH:mm:ss') - Services running..." -Color "Info"
        }
    } catch {
        Write-ColorOutput "Shutting down services..." -Color "Warning"
    }
}

function Stop-AllServices {
    Write-Header "Stopping All Services"
    
    # Stop all background jobs
    Get-Job | Stop-Job
    Get-Job | Remove-Job
    
    # Stop Redis container
    try {
        docker stop urlshortener-redis | Out-Null
        Write-ColorOutput "✓ Redis container stopped" -Color "Success"
    } catch {
        Write-ColorOutput "⚠ Could not stop Redis container" -Color "Warning"
    }
    
    Write-ColorOutput "All services stopped." -Color "Success"
}

# Main execution
try {
    Write-Header "URLShortener - Starting All Services"
    
    if ($Production) {
        Write-ColorOutput "Running in PRODUCTION mode" -Color "Warning"
    } else {
        Write-ColorOutput "Running in DEVELOPMENT mode" -Color "Info"
    }
    
    Test-Prerequisites
    Start-Infrastructure
    Build-Projects
    $serviceJobs = Start-Services
    $frontendJob = Start-Frontend
    Show-ServiceStatus
    Wait-ForExit
    
} catch {
    Write-ColorOutput "Error: $($_.Exception.Message)" -Color "Error"
    exit 1
} finally {
    Stop-AllServices
}