#!/usr/bin/env pwsh
# Debug Platform Script

Write-Host "🔍 Debugging Platform Issues" -ForegroundColor Cyan

# Test basic connectivity
Write-Host "`n1. Testing basic connectivity..." -ForegroundColor Yellow

try {
    $apiHealth = Invoke-RestMethod -Uri "http://localhost:5000/api/requirements/health" -Method Get -TimeoutSec 5
    Write-Host "✅ API Health: $($apiHealth.status)" -ForegroundColor Green
}
catch {
    Write-Host "❌ API Health: FAILED - $($_.Exception.Message)" -ForegroundColor Red
}

try {
    $webHome = Invoke-WebRequest -Uri "http://localhost:5025/" -UseBasicParsing -TimeoutSec 5
    Write-Host "✅ Web Home: $($webHome.StatusCode)" -ForegroundColor Green
}
catch {
    Write-Host "❌ Web Home: FAILED - $($_.Exception.Message)" -ForegroundColor Red
}

# Test specific routes that were problematic
Write-Host "`n2. Testing Azure DevOps routes..." -ForegroundColor Yellow

$routes = @(
    "/Requirements/ConnectToAdo",
    "/Requirements/Analyze", 
    "/Requirements/Projects",
    "/Requirements/Workflows"
)

foreach ($route in $routes) {
    try {
        $url = "http://localhost:5025$route"
        $response = Invoke-WebRequest -Uri $url -UseBasicParsing -TimeoutSec 10
        
        if ($response.StatusCode -eq 200) {
            # Check if the content looks empty (might indicate blank page)
            $contentLength = $response.Content.Length
            $hasContent = $response.Content.Contains("<title>") -and $response.Content.Contains("</body>")
            
            if ($hasContent -and $contentLength -gt 1000) {
                Write-Host "OK $route : Good content ($contentLength chars)" -ForegroundColor Green
            } elseif ($hasContent) {
                Write-Host "WARN $route : Short content ($contentLength chars)" -ForegroundColor Yellow
            } else {
                Write-Host "ERROR $route : Blank or malformed ($contentLength chars)" -ForegroundColor Red
            }
        } else {
            Write-Host "❌ $route : HTTP $($response.StatusCode)" -ForegroundColor Red
        }
    }
    catch {
        Write-Host "❌ $route : FAILED - $($_.Exception.Message)" -ForegroundColor Red
    }
}

# Test content inspection for ConnectToAdo page
Write-Host "`n3. Inspecting ConnectToAdo page content..." -ForegroundColor Yellow

try {
    $adoPage = Invoke-WebRequest -Uri "http://localhost:5025/Requirements/ConnectToAdo" -UseBasicParsing -TimeoutSec 10
    
    if ($adoPage.Content.Contains("Connect to Azure DevOps")) {
        Write-Host "✅ ConnectToAdo page has expected content" -ForegroundColor Green
    } else {
        Write-Host "❌ ConnectToAdo page missing expected content" -ForegroundColor Red
        Write-Host "First 500 chars:" -ForegroundColor Gray
        Write-Host $adoPage.Content.Substring(0, [Math]::Min(500, $adoPage.Content.Length)) -ForegroundColor Gray
    }
}
catch {
    Write-Host "❌ ConnectToAdo content inspection failed: $($_.Exception.Message)" -ForegroundColor Red
}

# Check for JavaScript errors or missing resources
Write-Host "`n4. Checking for common issues..." -ForegroundColor Yellow

try {
    $homePage = Invoke-WebRequest -Uri "http://localhost:5025/" -UseBasicParsing -TimeoutSec 10
    
    # Check for Bootstrap CSS
    if ($homePage.Content.Contains("bootstrap")) {
        Write-Host "✅ Bootstrap CSS detected" -ForegroundColor Green
    } else {
        Write-Host "⚠️ Bootstrap CSS not detected" -ForegroundColor Yellow
    }
    
    # Check for jQuery
    if ($homePage.Content.Contains("jquery")) {
        Write-Host "✅ jQuery detected" -ForegroundColor Green
    } else {
        Write-Host "⚠️ jQuery not detected" -ForegroundColor Yellow
    }
    
    # Check for navigation links
    if ($homePage.Content.Contains("ConnectToAdo") -and $homePage.Content.Contains("Analyze")) {
        Write-Host "✅ Navigation links detected" -ForegroundColor Green
    } else {
        Write-Host "❌ Navigation links missing" -ForegroundColor Red
    }
}
catch {
    Write-Host "❌ Resource check failed: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host "`n🔍 Debug complete!" -ForegroundColor Cyan