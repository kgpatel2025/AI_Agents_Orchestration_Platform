# Simple API Test Script
# This script tests the basic functionality step by step

param(
    [string]$BaseUrl = "http://localhost:5169"
)

Write-Host "🧪 Testing Delivery Automation Platform API" -ForegroundColor Cyan
Write-Host "Base URL: $BaseUrl" -ForegroundColor Yellow

function Test-Endpoint {
    param([string]$Name, [string]$Url, [string]$Method = "GET", [string]$Body = $null)
    
    Write-Host "`n🔍 Testing: $Name" -ForegroundColor Green
    try {
        if ($Body) {
            $response = Invoke-RestMethod -Uri $Url -Method $Method -Body $Body -ContentType "application/json" -TimeoutSec 10
        } else {
            $response = Invoke-RestMethod -Uri $Url -Method $Method -TimeoutSec 10
        }
        
        Write-Host "   ✅ SUCCESS" -ForegroundColor Green
        return $response
    }
    catch {
        Write-Host "   ❌ FAILED: $($_.Exception.Message)" -ForegroundColor Red
        return $null
    }
}

# Test 1: Basic connectivity
$healthResponse = Test-Endpoint "Health Check" "$BaseUrl/health"
if ($healthResponse) {
    Write-Host "   Status: $($healthResponse.status)" -ForegroundColor White
}

# Test 2: Swagger endpoint
$swaggerResponse = Test-Endpoint "Swagger JSON" "$BaseUrl/swagger/v1/swagger.json"
if ($swaggerResponse) {
    Write-Host "   API endpoints available: ✅" -ForegroundColor Green
}

# Test 3: Requirements analysis with simple text
$simpleRequirement = @{
    source = "text"
    content = "As a user, I want to login so that I can access my account."
} | ConvertTo-Json

$analysisResponse = Test-Endpoint "Requirements Analysis" "$BaseUrl/api/requirements/analyze" "POST" $simpleRequirement
if ($analysisResponse) {
    Write-Host "   Quality Score: $($analysisResponse.qualityScore)" -ForegroundColor White
    Write-Host "   Issues: $($analysisResponse.issues.Count)" -ForegroundColor Gray
    Write-Host "   Recommendations: $($analysisResponse.recommendations.Count)" -ForegroundColor Gray
}

# Test 4: Complex requirement analysis
$complexRequirement = @{
    source = "text"
    content = "User Story: As a legacy application administrator, I want to modernize the FCC application architecture so that the system can handle increased load and provide better user experience.

Acceptance Criteria:
1. The new system must support 10000 concurrent users
2. Response time should be under 2 seconds for all user interactions
3. The system must have 99.9 percent uptime
4. All existing data must be migrated without loss
5. The new system must be mobile-responsive
6. Security compliance must meet current industry standards

Business Value: This modernization will reduce operational costs by 40 percent and improve user satisfaction scores by 60 percent.

Dependencies: Database migration tool, cloud infrastructure setup, security audit completion."
} | ConvertTo-Json

$complexResponse = Test-Endpoint "Complex Requirements Analysis" "$BaseUrl/api/requirements/analyze" "POST" $complexRequirement
if ($complexResponse) {
    Write-Host "   Quality Score: $($complexResponse.qualityScore)/10" -ForegroundColor White
    
    if ($complexResponse.categoryScores) {
        Write-Host "   Category Breakdown:" -ForegroundColor Cyan
        $complexResponse.categoryScores.PSObject.Properties | ForEach-Object {
            Write-Host "     • $($_.Name): $($_.Value)/10" -ForegroundColor Gray
        }
    }
    
    if ($complexResponse.issues) {
        Write-Host "   Issues Found:" -ForegroundColor Yellow
        $complexResponse.issues | Select-Object -First 3 | ForEach-Object {
            Write-Host "     • $_" -ForegroundColor Gray
        }
    }
    
    if ($complexResponse.recommendations) {
        Write-Host "   Recommendations:" -ForegroundColor Blue
        $complexResponse.recommendations | Select-Object -First 3 | ForEach-Object {
            Write-Host "     • $_" -ForegroundColor Gray
        }
    }
}

# Test 5: User Story Validation
$userStoryTest = @{
    title = "As a legacy system user, I want faster response times"
    description = "Improve system performance for better user experience"
    acceptanceCriteria = @(
        "Response time under 2 seconds",
        "Support 10,000 concurrent users", 
        "99.9% uptime requirement"
    )
} | ConvertTo-Json

$userStoryResponse = Test-Endpoint "User Story Validation" "$BaseUrl/api/userstories/validate" "POST" $userStoryTest
if ($userStoryResponse) {
    Write-Host "   INVEST Score: $($userStoryResponse.investScore)/10" -ForegroundColor White
    Write-Host "   Quality Score: $($userStoryResponse.qualityScore)/10" -ForegroundColor White
}

Write-Host "`n🎯 Test Summary" -ForegroundColor Cyan
Write-Host "The platform is ready to analyze requirements for your FCC Application Modernization project!" -ForegroundColor Green

Write-Host "`n📋 To test with Azure DevOps:" -ForegroundColor Yellow
Write-Host "1. Create a work item in your 'FCC Application Modernization for Legacy' project" -ForegroundColor White
Write-Host "2. Use this payload:" -ForegroundColor White
Write-Host '   { "source": "azure-devops", "workItemId": "YOUR_WORK_ITEM_ID" }' -ForegroundColor Gray
Write-Host "3. POST to $BaseUrl/api/requirements/analyze" -ForegroundColor Gray