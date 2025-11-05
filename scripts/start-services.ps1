# Simple service startup script
Write-Host "🚀 Starting Delivery Automation Platform Services..." -ForegroundColor Green

# Stop any existing processes
Write-Host "Stopping existing processes..." -ForegroundColor Yellow
taskkill /F /IM "dotnet.exe" 2>$null
Start-Sleep -Seconds 2

# Navigate to project root
$projectRoot = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer"
Set-Location $projectRoot

# Start API service in background
Write-Host "Starting API service on port 5000..." -ForegroundColor Cyan
$apiPath = "$projectRoot\src\DeliveryAutomationPlatform.API"
$apiJob = Start-Job -ScriptBlock {
    param($path)
    Set-Location $path
    dotnet run --urls "http://localhost:5000"
} -ArgumentList $apiPath

Start-Sleep -Seconds 8

# Start Web service in background
Write-Host "Starting Web service on port 5025..." -ForegroundColor Cyan
$webPath = "$projectRoot\src\DeliveryAutomationPlatform.Web"
$webJob = Start-Job -ScriptBlock {
    param($path)
    Set-Location $path
    dotnet run --urls "http://localhost:5025"
} -ArgumentList $webPath

Start-Sleep -Seconds 5

# Check if services are running
Write-Host "Checking service health..." -ForegroundColor Yellow
try {
    $apiResponse = Invoke-WebRequest -Uri "http://localhost:5000/api/requirements/health" -UseBasicParsing -TimeoutSec 5
    Write-Host "✅ API Service: Running (Status: $($apiResponse.StatusCode))" -ForegroundColor Green
} catch {
    Write-Host "❌ API Service: Not responding" -ForegroundColor Red
}

try {
    $webResponse = Invoke-WebRequest -Uri "http://localhost:5025/" -UseBasicParsing -TimeoutSec 5
    Write-Host "✅ Web Service: Running (Status: $($webResponse.StatusCode))" -ForegroundColor Green
} catch {
    Write-Host "❌ Web Service: Not responding" -ForegroundColor Red
}

Write-Host "`n🌐 Services should be available at:" -ForegroundColor Green
Write-Host "   • Web UI: http://localhost:5025" -ForegroundColor Cyan
Write-Host "   • API: http://localhost:5000" -ForegroundColor Cyan
Write-Host "`n⚡ Services are running in background jobs. Use 'Get-Job' to check status." -ForegroundColor Yellow
Write-Host "   To stop services: Get-Job | Stop-Job; taskkill /F /IM 'dotnet.exe'" -ForegroundColor Yellow