# Delivery Automation Platform - API Testing Script
# This script tests all major API endpoints

param(
    [string]$BaseUrl = "http://localhost:5000",
    [switch]$Detailed
)

Write-Host "🚀 Testing Delivery Automation Platform API" -ForegroundColor Green
Write-Host "Base URL: $BaseUrl" -ForegroundColor Cyan

# Function to test endpoint
function Test-Endpoint {
    param(
        [string]$Method,
        [string]$Endpoint,
        [string]$Description,
        [object]$Body = $null
    )
    
    Write-Host "`n📡 Testing: $Description" -ForegroundColor Yellow
    Write-Host "   $Method $Endpoint" -ForegroundColor Gray
    
    try {
        $headers = @{ 'Content-Type' = 'application/json' }
        
        if ($Body) {
            $response = Invoke-RestMethod -Uri "$BaseUrl$Endpoint" -Method $Method -Headers $headers -Body ($Body | ConvertTo-Json) -TimeoutSec 30
        } else {
            $response = Invoke-RestMethod -Uri "$BaseUrl$Endpoint" -Method $Method -Headers $headers -TimeoutSec 30
        }
        
        Write-Host "   ✅ SUCCESS" -ForegroundColor Green
        
        if ($Detailed) {
            Write-Host "   Response:" -ForegroundColor Gray
            $response | ConvertTo-Json -Depth 3 | Write-Host
        }
        
        return $response
    }
    catch {
        Write-Host "   ❌ FAILED: $($_.Exception.Message)" -ForegroundColor Red
        return $null
    }
}

# Wait for API to be ready
Write-Host "`n⏳ Waiting for API to be ready..." -ForegroundColor Yellow
$retries = 0
do {
    try {
        $health = Invoke-RestMethod -Uri "$BaseUrl/api/platform/health" -Method GET -TimeoutSec 5
        Write-Host "✅ API is ready!" -ForegroundColor Green
        break
    }
    catch {
        $retries++
        if ($retries -gt 10) {
            Write-Host "❌ API not responding. Please start the API first:" -ForegroundColor Red
            Write-Host "   cd RequirementsQualityAnalyzer\src\DeliveryAutomationPlatform.API" -ForegroundColor Gray
            Write-Host "   dotnet run" -ForegroundColor Gray
            exit 1
        }
        Start-Sleep 2
    }
} while ($retries -le 10)

# Test Platform Endpoints
Write-Host "`n🏗️  PLATFORM ENDPOINTS" -ForegroundColor Magenta
$health = Test-Endpoint "GET" "/api/platform/health" "Platform Health Check"
$agents = Test-Endpoint "GET" "/api/platform/agents" "List Registered Agents"

# Test Requirements Analysis Endpoints
Write-Host "`n📋 REQUIREMENTS ANALYSIS ENDPOINTS" -ForegroundColor Magenta

# Test text analysis
$requirementText = @{
    InputType = "Text"
    TextContent = "As a user, I want to be able to login to the system so that I can access my dashboard."
    Configuration = @{}
}
$textAnalysis = Test-Endpoint "POST" "/api/requirements/analyze" "Analyze Text Requirement" $requirementText

# Test Azure DevOps work item analysis
$adoWorkItem = @{
    InputType = "AzureDevOpsWorkItem"
    AzureDevOpsWorkItemId = "12345"
    Configuration = @{}
}
$adoAnalysis = Test-Endpoint "POST" "/api/requirements/analyze" "Analyze Azure DevOps Work Item" $adoWorkItem

# Test document analysis (placeholder)
Write-Host "`n📄 DOCUMENT ANALYSIS ENDPOINTS" -ForegroundColor Magenta
# Note: This would require actual file upload, skipping for now
Write-Host "   📝 Document analysis requires file upload - use Swagger UI for testing" -ForegroundColor Gray

# Test Configuration Endpoints
Write-Host "`n⚙️  CONFIGURATION ENDPOINTS" -ForegroundColor Magenta
$thresholds = Test-Endpoint "GET" "/api/configuration/thresholds" "Get Quality Thresholds"
$trends = Test-Endpoint "GET" "/api/configuration/trends" "Get Trend Analysis"

# Test User Story Endpoints
Write-Host "`n📖 USER STORY ENDPOINTS" -ForegroundColor Magenta
$userStoryText = @{
    userStory = "As a customer, I want to view my order history so that I can track my purchases."
}
$userStoryAnalysis = Test-Endpoint "POST" "/api/userstories/analyze" "Analyze User Story Quality" $userStoryText

# Test Template Endpoints
Write-Host "`n📝 TEMPLATE ENDPOINTS" -ForegroundColor Magenta
$templates = Test-Endpoint "GET" "/api/templates" "List Available Templates"

# Summary
Write-Host "`n📊 TEST SUMMARY" -ForegroundColor Magenta
Write-Host "Platform API testing completed!" -ForegroundColor Green
Write-Host ""
Write-Host "🌐 Access Swagger UI: $BaseUrl/swagger" -ForegroundColor Cyan
Write-Host "📊 Platform Health: $BaseUrl/api/platform/health" -ForegroundColor Cyan
Write-Host ""
Write-Host "💡 For interactive testing, use the Swagger UI in your browser" -ForegroundColor Yellow
Write-Host "💡 For Azure DevOps integration, ensure your PAT is configured" -ForegroundColor Yellow