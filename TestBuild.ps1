# Simple test build script - can be run without Administrator privileges
Write-Host ""
Write-Host "🔧 Testing Project Build" -ForegroundColor Cyan
Write-Host "========================" -ForegroundColor Cyan
Write-Host ""

# Navigate to API directory
$apiPath = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\DeliveryAutomationPlatform.API"
Write-Host "📁 Navigating to: $apiPath" -ForegroundColor Yellow

if (-not (Test-Path $apiPath)) {
    Write-Host "❌ API directory not found!" -ForegroundColor Red
    exit 1
}

Set-Location $apiPath
Write-Host "✅ Current directory: $(Get-Location)" -ForegroundColor Green

# Show project files
Write-Host ""
Write-Host "📋 Project files found:" -ForegroundColor Yellow
Get-ChildItem -Filter "*.csproj" | ForEach-Object { Write-Host "  - $($_.Name)" -ForegroundColor White }

# Test build
Write-Host ""
Write-Host "🔨 Testing build..." -ForegroundColor Yellow
dotnet build

if ($LASTEXITCODE -eq 0) {
    Write-Host ""
    Write-Host "✅ Build successful! Ready to run with Administrator privileges." -ForegroundColor Green
    Write-Host ""
    Write-Host "Next steps:" -ForegroundColor Cyan
    Write-Host "1. Right-click PowerShell and 'Run as Administrator'" -ForegroundColor White
    Write-Host "2. Navigate to: C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer" -ForegroundColor White
    Write-Host "3. Run: .\RunAsAdmin.ps1" -ForegroundColor White
} else {
    Write-Host ""
    Write-Host "❌ Build failed! Please check errors above." -ForegroundColor Red
}