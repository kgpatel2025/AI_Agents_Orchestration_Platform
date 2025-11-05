#!/usr/bin/env pwsh
# Quick Start Script - Simple and Reliable

Write-Host "🚀 Quick Platform Start" -ForegroundColor Cyan

# Kill any existing dotnet processes
Write-Host "🧹 Cleaning up..." -ForegroundColor Yellow
taskkill /F /IM "dotnet.exe" 2>$null

# Wait for ports to be free
Start-Sleep -Seconds 3

# Paths
$ApiPath = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\DeliveryAutomationPlatform.API"
$WebPath = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\DeliveryAutomationPlatform.Web"

# Start API in background
Write-Host "🌐 Starting API..." -ForegroundColor Yellow
$ApiProcess = Start-Process -FilePath "dotnet" -ArgumentList "run" -WorkingDirectory $ApiPath -PassThru -WindowStyle Hidden

# Wait for API to start
Start-Sleep -Seconds 10

# Verify API is running
try {
    $response = Invoke-RestMethod -Uri "http://localhost:5000/api/requirements/health" -Method Get -TimeoutSec 5
    Write-Host "✅ API is running on http://localhost:5000" -ForegroundColor Green
}
catch {
    Write-Host "❌ API failed to start" -ForegroundColor Red
    exit 1
}

# Start Web in background
Write-Host "🌐 Starting Web..." -ForegroundColor Yellow
$WebProcess = Start-Process -FilePath "dotnet" -ArgumentList "run" -WorkingDirectory $WebPath -PassThru -WindowStyle Hidden

# Wait for Web to start
Start-Sleep -Seconds 10

# Verify Web is running
try {
    $response = Invoke-WebRequest -Uri "http://localhost:5025/" -UseBasicParsing -TimeoutSec 5
    Write-Host "✅ Web is running on http://localhost:5025" -ForegroundColor Green
}
catch {
    Write-Host "❌ Web failed to start" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "🎉 Platform is ready!" -ForegroundColor Green
Write-Host "🔗 API: http://localhost:5000" -ForegroundColor Cyan
Write-Host "🔗 Web: http://localhost:5025" -ForegroundColor Cyan
Write-Host ""
Write-Host "Process IDs:" -ForegroundColor Yellow
Write-Host "  API: $($ApiProcess.Id)" -ForegroundColor Gray
Write-Host "  Web: $($WebProcess.Id)" -ForegroundColor Gray