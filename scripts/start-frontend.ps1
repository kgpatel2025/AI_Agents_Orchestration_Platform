# Start Frontend Development Server
# This script can be run from anywhere and will automatically navigate to the frontend directory

param(
    [switch]$Background,
    [switch]$Help
)

if ($Help) {
    Write-Host "Start Frontend Development Server" -ForegroundColor Green
    Write-Host ""
    Write-Host "Usage: .\start-frontend.ps1 [-Background] [-Help]" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Parameters:" -ForegroundColor Cyan
    Write-Host "  -Background  : Run the server in the background" -ForegroundColor White
    Write-Host "  -Help        : Show this help message" -ForegroundColor White
    Write-Host ""
    Write-Host "Examples:" -ForegroundColor Cyan
    Write-Host "  .\start-frontend.ps1              # Start server in foreground" -ForegroundColor White
    Write-Host "  .\start-frontend.ps1 -Background  # Start server in background" -ForegroundColor White
    exit 0
}

# Get the frontend path from environment variable
$frontendPath = [Environment]::GetEnvironmentVariable("FRONTEND_PATH", "User")

if (-not $frontendPath) {
    Write-Host "Error: FRONTEND_PATH environment variable not set." -ForegroundColor Red
    Write-Host "Setting it now..." -ForegroundColor Yellow
    $frontendPath = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\delivery-automation-frontend"
    [Environment]::SetEnvironmentVariable("FRONTEND_PATH", $frontendPath, "User")
    Write-Host "Environment variable set to: $frontendPath" -ForegroundColor Green
    Write-Host "You may need to restart your terminal for the change to take effect." -ForegroundColor Yellow
}

# Check if the directory exists
if (-not (Test-Path $frontendPath)) {
    Write-Host "Error: Frontend directory not found at: $frontendPath" -ForegroundColor Red
    exit 1
}

# Check if package.json exists
$packageJsonPath = Join-Path $frontendPath "package.json"
if (-not (Test-Path $packageJsonPath)) {
    Write-Host "Error: package.json not found at: $packageJsonPath" -ForegroundColor Red
    exit 1
}

Write-Host "Starting frontend development server..." -ForegroundColor Green
Write-Host "Frontend path: $frontendPath" -ForegroundColor Cyan

# Change to frontend directory and start the server
Set-Location $frontendPath

if ($Background) {
    Write-Host "Starting server in background..." -ForegroundColor Yellow
    Start-Process -FilePath "powershell" -ArgumentList "-Command", "cd '$frontendPath'; npm run dev" -WindowStyle Hidden
    Write-Host "Frontend server started in background. Check http://localhost:3000" -ForegroundColor Green
    Write-Host "To stop the background server, use: Get-Process -Name node | Stop-Process" -ForegroundColor Yellow
} else {
    Write-Host "Starting server in foreground... (Press Ctrl+C to stop)" -ForegroundColor Yellow
    npm run dev
}