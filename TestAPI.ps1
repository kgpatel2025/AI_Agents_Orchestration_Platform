# Quick Test Script for DeliveryAutomationPlatform
# Run this after starting the server to verify it's working

Write-Host ""
Write-Host "🧪 Testing DeliveryAutomationPlatform API" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

Write-Host "1. Testing root endpoint..." -ForegroundColor Yellow
try {
    $response1 = Invoke-RestMethod -Uri "http://127.0.0.1:5000/" -Method GET
    Write-Host "✅ Root endpoint: $response1" -ForegroundColor Green
} catch {
    Write-Host "❌ Root endpoint failed: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host ""
Write-Host "2. Testing health endpoint..." -ForegroundColor Yellow
try {
    $response2 = Invoke-RestMethod -Uri "http://127.0.0.1:5000/health" -Method GET
    Write-Host "✅ Health endpoint: Status=$($response2.Status), Time=$($response2.Timestamp)" -ForegroundColor Green
} catch {
    Write-Host "❌ Health endpoint failed: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host ""
Write-Host "3. Testing Swagger..." -ForegroundColor Yellow
try {
    $response3 = Invoke-WebRequest -Uri "http://127.0.0.1:5000/swagger" -Method GET -UseBasicParsing
    if ($response3.StatusCode -eq 200) {
        Write-Host "✅ Swagger UI available at: http://127.0.0.1:5000/swagger" -ForegroundColor Green
    }
} catch {
    Write-Host "❌ Swagger failed: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host ""
Write-Host "🎉 Test complete!" -ForegroundColor Cyan