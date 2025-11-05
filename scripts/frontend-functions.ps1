# Add this function to your PowerShell profile for easy frontend management
# To add to profile: notepad $PROFILE (create the file if it doesn't exist)

function Start-Frontend {
    param(
        [switch]$Background
    )
    
    $frontendPath = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\delivery-automation-frontend"
    
    if (-not (Test-Path $frontendPath)) {
        Write-Host "Error: Frontend directory not found at: $frontendPath" -ForegroundColor Red
        return
    }
    
    Write-Host "Starting frontend development server..." -ForegroundColor Green
    Write-Host "Frontend path: $frontendPath" -ForegroundColor Cyan
    
    # Store current location
    $originalLocation = Get-Location
    
    try {
        # Change to frontend directory
        Set-Location $frontendPath
        
        if ($Background) {
            Write-Host "Starting server in background..." -ForegroundColor Yellow
            Start-Job -ScriptBlock { npm run dev }
            Write-Host "Frontend server started in background. Check http://localhost:3000" -ForegroundColor Green
            Write-Host "To check status: Get-Job" -ForegroundColor Yellow
            Write-Host "To stop background jobs: Get-Job | Stop-Job" -ForegroundColor Yellow
        } else {
            Write-Host "Starting server in foreground... (Press Ctrl+C to stop)" -ForegroundColor Yellow
            npm run dev
        }
    }
    finally {
        # Restore original location
        Set-Location $originalLocation
    }
}

# Alias for convenience
Set-Alias -Name frontend -Value Start-Frontend

Write-Host "Frontend management functions loaded!" -ForegroundColor Green
Write-Host "Usage:" -ForegroundColor Cyan
Write-Host "  Start-Frontend          # Start in foreground" -ForegroundColor White
Write-Host "  Start-Frontend -Background  # Start in background" -ForegroundColor White
Write-Host "  frontend               # Short alias" -ForegroundColor White