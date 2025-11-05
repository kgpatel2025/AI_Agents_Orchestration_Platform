# Simple API Testing Examples for Delivery Automation Platform

# Example 1: Test a requirement analysis
$requirementData = @{
    "inputType" = "Text"
    "textContent" = "As a user, I want to be able to login to the system with my email and password so that I can access my personal dashboard and view my account information."
    "configuration" = @{}
} | ConvertTo-Json

# Example 2: Test user story analysis  
$userStoryData = @{
    "userStory" = "As a customer, I want to view my order history so that I can track my purchases and delivery status."
} | ConvertTo-Json

Write-Host "🧪 Delivery Automation Platform - API Examples" -ForegroundColor Green
Write-Host ""

# Test 1: Platform Health
Write-Host "1️⃣ Testing Platform Health..." -ForegroundColor Yellow
try {
    $health = Invoke-RestMethod -Uri "http://localhost:5000/api/platform/health" -Method GET
    Write-Host "   ✅ Platform is healthy!" -ForegroundColor Green
    $health | ConvertTo-Json | Write-Host
} catch {
    Write-Host "   ❌ Health check failed: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host ""

# Test 2: Requirements Analysis
Write-Host "2️⃣ Testing Requirements Analysis..." -ForegroundColor Yellow
try {
    $analysisResult = Invoke-RestMethod -Uri "http://localhost:5000/api/requirements/analyze" -Method POST -Body $requirementData -ContentType "application/json"
    Write-Host "   ✅ Requirements analysis completed!" -ForegroundColor Green
    Write-Host "   Quality Score: $($analysisResult.overallQualityScore)" -ForegroundColor Cyan
} catch {
    Write-Host "   ❌ Requirements analysis failed: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host ""

# Test 3: User Story Analysis
Write-Host "3️⃣ Testing User Story Analysis..." -ForegroundColor Yellow
try {
    $userStoryResult = Invoke-RestMethod -Uri "http://localhost:5000/api/userstories/analyze" -Method POST -Body $userStoryData -ContentType "application/json"
    Write-Host "   ✅ User story analysis completed!" -ForegroundColor Green
    Write-Host "   Quality Score: $($userStoryResult.overallScore)" -ForegroundColor Cyan
} catch {
    Write-Host "   ❌ User story analysis failed: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host ""
Write-Host "🌐 For interactive testing, open: http://localhost:5000/swagger" -ForegroundColor Cyan
Write-Host "📚 API Documentation available in Swagger UI" -ForegroundColor Gray