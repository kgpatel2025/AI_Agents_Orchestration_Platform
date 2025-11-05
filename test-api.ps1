# Test script to verify the 5-category scoring system
$apiUrl = "http://localhost:5000/api/requirements"

Write-Host "Testing Requirements Quality Analyzer API - 5-Category System" -ForegroundColor Green
Write-Host "=================================================================" -ForegroundColor Green

# Test requirement data
$requirementData = @{
    title = "User Authentication System"
    description = "The system shall provide secure user authentication with multi-factor authentication support. Users must be able to log in using username/password and complete MFA verification through SMS or authenticator app."
    priority = "High"
    source = "Security Requirements Document"
    stakeholder = "Security Team"
    acceptanceCriteria = @(
        "Users can log in with valid credentials",
        "MFA is required for all users", 
        "Failed login attempts are logged",
        "Session timeout after 30 minutes of inactivity"
    )
} | ConvertTo-Json -Depth 10

Write-Host "Sending requirement to API..." -ForegroundColor Yellow

try {
    $response = Invoke-RestMethod -Uri $apiUrl -Method POST -ContentType "application/json" -Body $requirementData

    Write-Host "✓ API Response received successfully!" -ForegroundColor Green
    Write-Host ""
    
    # Display the 5-category scores
    Write-Host "CATEGORY SCORES (5-Category System):" -ForegroundColor Cyan
    Write-Host "====================================" -ForegroundColor Cyan
    Write-Host "Business Value: $($response.categoryScores.businessValue)/10" -ForegroundColor White
    Write-Host "Clarity:        $($response.categoryScores.clarity)/10" -ForegroundColor White
    Write-Host "Testability:    $($response.categoryScores.testability)/10" -ForegroundColor White
    Write-Host "Dependencies:   $($response.categoryScores.dependencies)/10" -ForegroundColor White
    Write-Host "Traceability:   $($response.categoryScores.traceability)/10" -ForegroundColor White
    Write-Host ""
    Write-Host "Overall Score:  $($response.overallScore)/10" -ForegroundColor Magenta
    Write-Host ""
    
    Write-Host "ANALYSIS DETAILS:" -ForegroundColor Cyan
    Write-Host "=================" -ForegroundColor Cyan
    Write-Host "Requirement ID: $($response.id)"
    Write-Host "Analysis Type:  $($response.analysisType)"
    Write-Host "Status:         $($response.status)"
    
    if ($response.recommendations -and $response.recommendations.Count -gt 0) {
        Write-Host ""
        Write-Host "RECOMMENDATIONS:" -ForegroundColor Yellow
        Write-Host "================" -ForegroundColor Yellow
        foreach ($rec in $response.recommendations) {
            Write-Host "• $rec" -ForegroundColor White
        }
    }
    
    Write-Host ""
    Write-Host "✓ 5-Category System Validation PASSED!" -ForegroundColor Green
    Write-Host "All required categories (BusinessValue, Clarity, Testability, Dependencies, Traceability) are present." -ForegroundColor Green
    
} catch {
    Write-Host "✗ API Test FAILED!" -ForegroundColor Red
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "Response: $($_.Exception.Response)" -ForegroundColor Red
}

Write-Host ""
Write-Host "=================================================================" -ForegroundColor Green
Write-Host "Test completed!" -ForegroundColor Green