# =============================================================================
#  PeopleCore HRMS  Start Everything
#  Usage:
#    .\Start-HRMS.ps1              Start all services + frontend
#    .\Start-HRMS.ps1 -BackendOnly Start only backend services
#    .\Start-HRMS.ps1 -Stop        Kill all running HRMS processes
# =============================================================================

param(
    [switch]$BackendOnly,
    [switch]$Stop
)

$Root    = $PSScriptRoot
$SrcRoot = Join-Path $Root "backend\src"

$Services = @(
    @{ Name = "Identity";  Port = 5001; Project = "$SrcRoot\IdentityService\Identity.API\Identity.API.csproj";   Color = "Cyan"    }
    @{ Name = "Employee";  Port = 5100; Project = "$SrcRoot\EmployeeService\Employee.API\Employee.API.csproj";   Color = "Green"   }
    @{ Name = "Workforce"; Port = 5003; Project = "$SrcRoot\WorkforceService\Workforce.API\Workforce.API.csproj"; Color = "Yellow"  }
    @{ Name = "Payroll";   Port = 5088; Project = "$SrcRoot\PayrollService\Payroll.API\Payroll.API.csproj";       Color = "Magenta" }
    @{ Name = "Talent";    Port = 5112; Project = "$SrcRoot\TalentService\Talent.API\Talent.API.csproj";         Color = "Blue"    }
    @{ Name = "Gateway";   Port = 5053; Project = "$SrcRoot\Gateway\HRMS.Gateway\HRMS.Gateway.csproj";           Color = "White"   }
)

#  Helper: kill process on a port 
function Stop-Port([int]$Port) {
    $conn = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue
    if ($conn) {
        Stop-Process -Id $conn.OwningProcess -Force -ErrorAction SilentlyContinue
        Write-Host "  Stopped port $Port (PID $($conn.OwningProcess))" -ForegroundColor DarkYellow
    }
}

#  Stop mode 
if ($Stop) {
    Write-Host ""
    Write-Host "  Stopping all HRMS services..." -ForegroundColor Yellow
    foreach ($svc in $Services) { Stop-Port -Port $svc.Port }
    # Stop frontend (port 4200)
    Stop-Port -Port 4200
    Write-Host "  All stopped." -ForegroundColor Green
    Write-Host ""
    exit 0
}

#  Banner 
Write-Host ""
Write-Host "  " -ForegroundColor DarkCyan
Write-Host "         PeopleCore HRMS    Startup        " -ForegroundColor DarkCyan
Write-Host "  " -ForegroundColor DarkCyan
Write-Host ""

#  Clear ports 
Write-Host "  Clearing ports..." -ForegroundColor DarkGray
foreach ($svc in $Services) { Stop-Port -Port $svc.Port }
if (-not $BackendOnly) { Stop-Port -Port 4200 }
Write-Host ""

#  Start RabbitMQ (Docker) 
Write-Host "  Checking RabbitMQ..." -ForegroundColor DarkGray
$rmq = docker ps --filter "name=hrms-rabbitmq" --filter "status=running" -q 2>$null
if (-not $rmq) {
    $existing = docker ps -a --filter "name=hrms-rabbitmq" -q 2>$null
    if ($existing) {
        docker start hrms-rabbitmq | Out-Null
        Write-Host "  RabbitMQ container started." -ForegroundColor Green
    } else {
        docker run -d --name hrms-rabbitmq `
            -p 5672:5672 -p 15672:15672 `
            rabbitmq:3.13-management-alpine | Out-Null
        Write-Host "  RabbitMQ container created and started." -ForegroundColor Green
    }
} else {
    Write-Host "  RabbitMQ already running." -ForegroundColor DarkGray
}
Write-Host ""

#  Launch backend services in separate windows 
Write-Host "  Starting backend services..." -ForegroundColor DarkCyan
foreach ($svc in $Services) {
    $cmd = "dotnet run --project `"$($svc.Project)`""
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "[console]::Title = 'HRMS $($svc.Name)'; $cmd"
    Write-Host ("  {0,-12} :$($svc.Port)  started" -f $svc.Name) -ForegroundColor $svc.Color
}
Write-Host ""

#  Start frontend 
if (-not $BackendOnly) {
    Write-Host "  Starting Angular frontend..." -ForegroundColor DarkCyan
    $frontendPath = Join-Path $Root "frontend"
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "[console]::Title = 'HRMS Frontend'; Set-Location '$frontendPath'; npm start"
    Write-Host "  Frontend        :4200  started" -ForegroundColor Cyan
    Write-Host ""
}

#  Wait for services to boot 
Write-Host "  Waiting 15 seconds for services to initialize..." -ForegroundColor DarkGray
Start-Sleep -Seconds 15

#  Health check 
Write-Host ""
Write-Host "  Health check..." -ForegroundColor DarkGray
$allOk = $true
foreach ($svc in $Services) {
    $conn = Get-NetTCPConnection -LocalPort $svc.Port -State Listen -ErrorAction SilentlyContinue
    if ($conn) {
        Write-Host ("  {0,-12} :$($svc.Port)  OK" -f $svc.Name) -ForegroundColor Green
    } else {
        Write-Host ("  {0,-12} :$($svc.Port)  NOT READY (still starting?)" -f $svc.Name) -ForegroundColor Yellow
        $allOk = $false
    }
}

#  Summary 
Write-Host ""
Write-Host "  " -ForegroundColor DarkCyan
Write-Host "                Access Points               " -ForegroundColor DarkCyan
Write-Host "  " -ForegroundColor DarkCyan
if (-not $BackendOnly) {
Write-Host "    Frontend      http://localhost:4200     " -ForegroundColor White
}
Write-Host "    Gateway API   http://localhost:5053     " -ForegroundColor White
Write-Host "    Swagger UI    http://localhost:5053/swagger " -ForegroundColor White
Write-Host "    RabbitMQ UI   http://localhost:15672    " -ForegroundColor White
Write-Host "  " -ForegroundColor DarkCyan
Write-Host "    Default login:  admin@peoplecore.in     " -ForegroundColor DarkGray
Write-Host "    Password:       Admin@PeopleCore#2024   " -ForegroundColor DarkGray
Write-Host "  " -ForegroundColor DarkCyan
Write-Host ""
Write-Host "  To stop all services run:  .\Start-HRMS.ps1 -Stop" -ForegroundColor DarkGray
Write-Host ""

# Open browser
if (-not $BackendOnly) {
    Start-Process "http://localhost:4200"
}

