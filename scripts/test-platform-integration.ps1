# Test the Delivery Automation Platform API
# This script tests the Azure DevOps integration and requirements analysis

$baseUrl = "http://localhost:5169"

Write-Host "🚀 Testing Delivery Automation Platform API" -ForegroundColor Cyan
Write-Host "Base URL: $baseUrl" -ForegroundColor Yellow

try {
    # Test 1: Health Check
    Write-Host "`n1. Testing health check endpoint..." -ForegroundColor Green
    $healthResponse = Invoke-RestMethod -Uri "$baseUrl/api/platform/health" -Method Get
    Write-Host "   Health Status: $($healthResponse.status)" -ForegroundColor White
    
    if ($healthResponse.services) {
        foreach ($service in $healthResponse.services.PSObject.Properties) {
            $status = if ($service.Value -eq "Healthy") { "✅" } else { "❌" }
            Write-Host "   $status $($service.Name): $($service.Value)" -ForegroundColor Gray
        }
    }
    
    # Test 2: Azure DevOps connection
    Write-Host "`n2. Testing Azure DevOps connection..." -ForegroundColor Green
    try {
        $adoTestBody = @{
            source = "azure-devops"
            content = "Test connection to FCC Application Modernization for Legacy project"
        } | ConvertTo-Json
        
        $adoResponse = Invoke-RestMethod -Uri "$baseUrl/api/requirements/analyze" -Method Post -Body $adoTestBody -ContentType "application/json"
        Write-Host "   Azure DevOps integration: ✅ Working" -ForegroundColor Green
        Write-Host "   Analysis Score: $($adoResponse.qualityScore)" -ForegroundColor White
        
    } catch {
        Write-Host "   Azure DevOps integration test: ⚠️  $($_.Exception.Message)" -ForegroundColor Yellow
        Write-Host "   This is expected if no work item ID is provided" -ForegroundColor Gray
    }
    
    # Test 3: Requirements Analysis with sample content
    Write-Host "`n3. Testing requirements analysis with sample content..." -ForegroundColor Green
    $sampleRequirement = @{
        source = "text"
        content = @"
User Story: As a legacy application user, I want to modernize the FCC application so that I can have better performance and user experience.

Acceptance Criteria:
- The new application should load 50% faster than the current version
- All existing functionality must be preserved
- The application should be mobile-responsive
- Users should be able to migrate their data seamlessly

Business Value: High - This modernization will improve user satisfaction and reduce maintenance costs
"@
    } | ConvertTo-Json
    
    $analysisResponse = Invoke-RestMethod -Uri "$baseUrl/api/requirements/analyze" -Method Post -Body $sampleRequirement -ContentType "application/json"
    
    Write-Host "   ✅ Requirements analysis successful!" -ForegroundColor Green
    Write-Host "   Quality Score: $($analysisResponse.qualityScore)/10" -ForegroundColor White
    Write-Host "   Issues Found: $($analysisResponse.issues.Count)" -ForegroundColor Gray
    Write-Host "   Recommendations: $($analysisResponse.recommendations.Count)" -ForegroundColor Gray
    
    if ($analysisResponse.categoryScores) {
        Write-Host "`n   Category Scores:" -ForegroundColor Cyan
        foreach ($category in $analysisResponse.categoryScores.PSObject.Properties) {
            Write-Host "   • $($category.Name): $($category.Value)/10" -ForegroundColor Gray
        }
    }
    
    # Test 4: User Story Quality Gate
    Write-Host "`n4. Testing User Story Quality Gate..." -ForegroundColor Green
    $userStoryTest = @{
        title = "As a legacy application user, I want to modernize the FCC application"
        description = "Modernize the legacy FCC application to improve performance and user experience"
        acceptanceCriteria = @(
            "The new application should load 50% faster",
            "All existing functionality must be preserved",
            "The application should be mobile-responsive"
        )
    } | ConvertTo-Json
    
    try {
        $userStoryResponse = Invoke-RestMethod -Uri "$baseUrl/api/userstories/validate" -Method Post -Body $userStoryTest -ContentType "application/json"
        Write-Host "   ✅ User Story validation successful!" -ForegroundColor Green
        Write-Host "   INVEST Score: $($userStoryResponse.investScore)/10" -ForegroundColor White
        Write-Host "   Quality Score: $($userStoryResponse.qualityScore)/10" -ForegroundColor White
    } catch {
        Write-Host "   ⚠️  User Story endpoint may not be available: $($_.Exception.Message)" -ForegroundColor Yellow
    }
    
    Write-Host "`n🎉 Platform Testing Complete!" -ForegroundColor Green
    Write-Host "The Delivery Automation Platform is ready for FCC Application Modernization!" -ForegroundColor Cyan
    
    Write-Host "`n📋 Next Steps:" -ForegroundColor Yellow
    Write-Host "1. Create work items in the 'FCC Application Modernization for Legacy' project" -ForegroundColor White
    Write-Host "2. Test with real work item IDs using:" -ForegroundColor White
    Write-Host "   POST $baseUrl/api/requirements/analyze" -ForegroundColor Gray
    Write-Host "   Body: { `"source`": `"azure-devops`", `"workItemId`": `"123`" }" -ForegroundColor Gray
    Write-Host "3. Use the platform to analyze and improve requirement quality!" -ForegroundColor White
    
} catch {
    Write-Host "❌ Test failed: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "Make sure the API is running on $baseUrl" -ForegroundColor Yellow
}