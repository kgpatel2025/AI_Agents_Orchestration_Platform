#!/usr/bin/env pwsh
# Reliable Platform Startup Script
# This script ensures both API and Web services start properly and stay running

param(
    [switch]$Force,
    [switch]$SkipCleanup,
    [int]$WaitTimeout = 30
)

# Configuration
$ApiPath = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\DeliveryAutomationPlatform.API"
$WebPath = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\DeliveryAutomationPlatform.Web"
$ApiPort = 5000
$WebPort = 5025
$ApiUrl = "http://localhost:$ApiPort"
$WebUrl = "http://localhost:$WebPort"

Write-Host "🚀 Starting Delivery Automation Platform..." -ForegroundColor Cyan
Write-Host "API Path: $ApiPath" -ForegroundColor Gray
Write-Host "Web Path: $WebPath" -ForegroundColor Gray

# Function to check if a port is in use
function Test-Port {
    param([int]$Port)
    try {
        $connection = New-Object System.Net.Sockets.TcpClient
        $connection.Connect("localhost", $Port)
        $connection.Close()
        return $true
    }
    catch {
        return $false
    }
}

# Function to wait for service to be ready
function Wait-ForService {
    param([string]$Url, [string]$ServiceName, [int]$TimeoutSeconds = 30)
    
    Write-Host "⏳ Waiting for $ServiceName to be ready at $Url..." -ForegroundColor Yellow
    
    $elapsed = 0
    while ($elapsed -lt $TimeoutSeconds) {
        try {
            $response = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 2 -ErrorAction SilentlyContinue
            if ($response.StatusCode -eq 200) {
                Write-Host "✅ $ServiceName is ready!" -ForegroundColor Green
                return $true
            }
        }
        catch {
            # Service not ready yet
        }
        
        Start-Sleep -Seconds 2
        $elapsed += 2
        Write-Host "." -NoNewline -ForegroundColor Yellow
    }
    
    Write-Host ""
    Write-Host "❌ $ServiceName failed to start within $TimeoutSeconds seconds" -ForegroundColor Red
    return $false
}

# Step 1: Cleanup existing processes
if (-not $SkipCleanup) {
    Write-Host "🧹 Cleaning up existing processes..." -ForegroundColor Yellow
    
    # Kill all dotnet processes
    try {
        Get-Process -Name "dotnet" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
        Write-Host "✅ Existing dotnet processes terminated" -ForegroundColor Green
    }
    catch {
        Write-Host "ℹ️ No existing dotnet processes found" -ForegroundColor Gray
    }
    
    # Wait for ports to be free
    $portCheckAttempts = 0
    while ((Test-Port $ApiPort) -or (Test-Port $WebPort)) {
        if ($portCheckAttempts -gt 10) {
            Write-Host "❌ Ports still in use after cleanup. Use -Force to override." -ForegroundColor Red
            if (-not $Force) {
                exit 1
            }
            break
        }
        Write-Host "⏳ Waiting for ports to be free..." -ForegroundColor Yellow
        Start-Sleep -Seconds 2
        $portCheckAttempts++
    }
}

# Step 2: Verify paths exist
Write-Host "📁 Verifying project paths..." -ForegroundColor Yellow

if (-not (Test-Path $ApiPath)) {
    Write-Host "❌ API project path not found: $ApiPath" -ForegroundColor Red
    exit 1
}

if (-not (Test-Path $WebPath)) {
    Write-Host "❌ Web project path not found: $WebPath" -ForegroundColor Red
    exit 1
}

$ApiProjectFile = Join-Path $ApiPath "DeliveryAutomationPlatform.API.csproj"
$WebProjectFile = Join-Path $WebPath "DeliveryAutomationPlatform.Web.csproj"

if (-not (Test-Path $ApiProjectFile)) {
    Write-Host "❌ API project file not found: $ApiProjectFile" -ForegroundColor Red
    exit 1
}

if (-not (Test-Path $WebProjectFile)) {
    Write-Host "❌ Web project file not found: $WebProjectFile" -ForegroundColor Red
    exit 1
}

Write-Host "✅ All project paths verified" -ForegroundColor Green

# Step 3: Build projects
Write-Host "🔨 Building projects..." -ForegroundColor Yellow

Push-Location $ApiPath
try {
    Write-Host "Building API..." -ForegroundColor Gray
    $buildResult = dotnet build --configuration Release --verbosity minimal
    if ($LASTEXITCODE -ne 0) {
        Write-Host "❌ API build failed" -ForegroundColor Red
        exit 1
    }
}
finally {
    Pop-Location
}

Push-Location $WebPath
try {
    Write-Host "Building Web..." -ForegroundColor Gray
    $buildResult = dotnet build --configuration Release --verbosity minimal
    if ($LASTEXITCODE -ne 0) {
        Write-Host "❌ Web build failed" -ForegroundColor Red
        exit 1
    }
}
finally {
    Pop-Location
}

Write-Host "✅ Build completed successfully" -ForegroundColor Green

# Step 4: Start API Service
Write-Host "🌐 Starting API service..." -ForegroundColor Yellow

$ApiJob = Start-Job -ScriptBlock {
    param($ApiPath, $ApiPort)
    Set-Location $ApiPath
    dotnet run --urls "http://localhost:$ApiPort" --configuration Release
} -ArgumentList $ApiPath, $ApiPort

# Wait for API to be ready
$apiReady = Wait-ForService -Url "$ApiUrl/api/requirements/health" -ServiceName "API" -TimeoutSeconds $WaitTimeout

if (-not $apiReady) {
    Write-Host "❌ API service failed to start" -ForegroundColor Red
    Stop-Job $ApiJob -ErrorAction SilentlyContinue
    Remove-Job $ApiJob -ErrorAction SilentlyContinue
    exit 1
}

# Step 5: Start Web Service
Write-Host "🌐 Starting Web service..." -ForegroundColor Yellow

$WebJob = Start-Job -ScriptBlock {
    param($WebPath, $WebPort)
    Set-Location $WebPath
    dotnet run --urls "http://localhost:$WebPort" --configuration Release
} -ArgumentList $WebPath, $WebPort

# Wait for Web to be ready
$webReady = Wait-ForService -Url "$WebUrl/" -ServiceName "Web" -TimeoutSeconds $WaitTimeout

if (-not $webReady) {
    Write-Host "❌ Web service failed to start" -ForegroundColor Red
    Stop-Job $ApiJob -ErrorAction SilentlyContinue
    Stop-Job $WebJob -ErrorAction SilentlyContinue
    Remove-Job $ApiJob -ErrorAction SilentlyContinue
    Remove-Job $WebJob -ErrorAction SilentlyContinue
    exit 1
}

# Step 6: Final verification
Write-Host "🔍 Final verification..." -ForegroundColor Yellow

try {
    $apiHealth = Invoke-RestMethod -Uri "$ApiUrl/api/requirements/health" -Method Get -TimeoutSec 5
    Write-Host "✅ API Health Check: OK" -ForegroundColor Green
}
catch {
    Write-Host "❌ API Health Check: FAILED" -ForegroundColor Red
}

try {
    $webResponse = Invoke-WebRequest -Uri $WebUrl -UseBasicParsing -TimeoutSec 5
    if ($webResponse.StatusCode -eq 200) {
        Write-Host "✅ Web Application: OK" -ForegroundColor Green
    }
}
catch {
    Write-Host "❌ Web Application: FAILED" -ForegroundColor Red
}

# Success message
Write-Host ""
Write-Host "🎉 Platform started successfully!" -ForegroundColor Green
Write-Host "🔗 API: $ApiUrl" -ForegroundColor Cyan
Write-Host "🔗 Web: $WebUrl" -ForegroundColor Cyan
Write-Host "🔗 Swagger: $ApiUrl/swagger" -ForegroundColor Cyan
Write-Host ""
Write-Host "💡 Services are running in background jobs:" -ForegroundColor Yellow
Write-Host "   - API Job ID: $($ApiJob.Id)" -ForegroundColor Gray
Write-Host "   - Web Job ID: $($WebJob.Id)" -ForegroundColor Gray
Write-Host ""
Write-Host "🛑 To stop services, run: Get-Job | Stop-Job; Get-Job | Remove-Job" -ForegroundColor Yellow
Write-Host "📊 To check status, run: Get-Job" -ForegroundColor Yellow

# Keep script running to monitor services
Write-Host "👀 Monitoring services... Press Ctrl+C to stop all services" -ForegroundColor Cyan

try {
    while ($true) {
        Start-Sleep -Seconds 30
        
        # Check if jobs are still running
        $apiStatus = Get-Job -Id $ApiJob.Id -ErrorAction SilentlyContinue
        $webStatus = Get-Job -Id $WebJob.Id -ErrorAction SilentlyContinue
        
        if ($apiStatus.State -ne "Running") {
            Write-Host "⚠️ API job stopped unexpectedly" -ForegroundColor Red
        }
        
        if ($webStatus.State -ne "Running") {
            Write-Host "⚠️ Web job stopped unexpectedly" -ForegroundColor Red
        }
        
        Write-Host "📊 Services running... ($(Get-Date -Format 'HH:mm:ss'))" -ForegroundColor Gray
    }
}
catch {
    Write-Host ""
    Write-Host "🛑 Shutting down services..." -ForegroundColor Yellow
    Stop-Job $ApiJob -ErrorAction SilentlyContinue
    Stop-Job $WebJob -ErrorAction SilentlyContinue
    Remove-Job $ApiJob -ErrorAction SilentlyContinue
    Remove-Job $WebJob -ErrorAction SilentlyContinue
    Write-Host "✅ Services stopped" -ForegroundColor Green
}