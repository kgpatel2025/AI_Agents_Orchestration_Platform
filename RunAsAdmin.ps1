# DeliveryAutomationPlatform - Run as Administrator
# This script runs the API with Administrator privileges to resolve .NET 8 Kestrel issues

Write-Host ""
Write-Host "🚀 DeliveryAutomationPlatform - Administrator Launch Script" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host ""

# Check if running as Administrator
$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole] "Administrator")

if (-not $isAdmin) {
    Write-Host "❌ Not running as Administrator!" -ForegroundColor Red
    Write-Host ""
    Write-Host "To run with Administrator privileges:" -ForegroundColor Yellow
    Write-Host "1. Right-click PowerShell and 'Run as Administrator'" -ForegroundColor White
    Write-Host "2. Navigate to: C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer" -ForegroundColor White
    Write-Host "3. Run: .\RunAsAdmin.ps1" -ForegroundColor White
    Write-Host ""
    exit 1
}

Write-Host "✅ Running with Administrator privileges" -ForegroundColor Green
Write-Host ""

# Navigate to API directory
$apiPath = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\DeliveryAutomationPlatform.API"
Write-Host "📁 Navigating to: $apiPath" -ForegroundColor Yellow

# Check if directory exists
if (-not (Test-Path $apiPath)) {
    Write-Host "❌ API directory not found: $apiPath" -ForegroundColor Red
    Write-Host "Current directory contents:" -ForegroundColor Yellow
    Get-ChildItem -Path "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer" -Directory
    exit 1
}

Set-Location $apiPath

# Verify we're in the right place
Write-Host "✅ Current directory: $(Get-Location)" -ForegroundColor Green
Write-Host "Project files:" -ForegroundColor Yellow
Get-ChildItem -Filter "*.csproj"

# Build the project
Write-Host ""
Write-Host "🔨 Building project..." -ForegroundColor Yellow
dotnet build
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Build failed!" -ForegroundColor Red
    exit 1
}

Write-Host "✅ Build successful!" -ForegroundColor Green
Write-Host ""

# Start the server
Write-Host "🌐 Starting DeliveryAutomationPlatform API with .NET 8 fixes..." -ForegroundColor Cyan
Write-Host "Server will be available at: http://localhost:5000" -ForegroundColor White
Write-Host ""
Write-Host "Press Ctrl+C to stop the server" -ForegroundColor Gray
Write-Host ""

dotnet run