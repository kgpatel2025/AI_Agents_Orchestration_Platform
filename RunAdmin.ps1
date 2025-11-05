# DeliveryAutomationPlatform - Simple Administrator Launch
Write-Host ""
Write-Host "🚀 DeliveryAutomationPlatform - Administrator Launch" -ForegroundColor Cyan
Write-Host "===================================================" -ForegroundColor Cyan

# Check Administrator status
$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole] "Administrator")

if (-not $isAdmin) {
    Write-Host ""
    Write-Host "❌ ERROR: Not running as Administrator!" -ForegroundColor Red
    Write-Host ""
    Write-Host "🔧 To fix this:" -ForegroundColor Yellow
    Write-Host "   1. Close this PowerShell window" -ForegroundColor White
    Write-Host "   2. Right-click PowerShell icon" -ForegroundColor White
    Write-Host "   3. Select 'Run as Administrator'" -ForegroundColor White
    Write-Host "   4. Navigate to this folder and run again" -ForegroundColor White
    Write-Host ""
    Read-Host "Press Enter to exit"
    exit 1
}

Write-Host ""
Write-Host "✅ Running with Administrator privileges" -ForegroundColor Green

# Navigate and run
Write-Host ""
Write-Host "📁 Navigating to API directory..." -ForegroundColor Yellow
Set-Location "src\DeliveryAutomationPlatform.API"

Write-Host "🔨 Building project..." -ForegroundColor Yellow
dotnet build

if ($LASTEXITCODE -ne 0) {
    Write-Host ""
    Write-Host "❌ Build failed!" -ForegroundColor Red
    Read-Host "Press Enter to exit"
    exit 1
}

Write-Host ""
Write-Host "✅ Build successful!" -ForegroundColor Green
Write-Host ""
Write-Host "🌐 Starting server with .NET 8 fixes..." -ForegroundColor Cyan
Write-Host "   Server will be available at: http://localhost:5000" -ForegroundColor White
Write-Host "   Press Ctrl+C to stop the server" -ForegroundColor Gray
Write-Host ""

# Run the application
dotnet run