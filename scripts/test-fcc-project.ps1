param([string]$PersonalAccessToken)

$OrganizationName = "softuravault"
$ProjectName = "FCC Application Modernization for Legacy"
$EncodedProjectName = [System.Web.HttpUtility]::UrlEncode($ProjectName)

$headers = @{
    'Authorization' = "Basic " + [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes(":$PersonalAccessToken"))
    'Accept' = 'application/json'
}

Write-Host "Testing FCC Application Modernization for Legacy Project..." -ForegroundColor Cyan

try {
    # Test project access
    Write-Host "1. Testing project access..." -ForegroundColor Green
    $projectUrl = "https://dev.azure.com/$OrganizationName/$EncodedProjectName/_apis/projects?api-version=6.0"
    $projectResponse = Invoke-RestMethod -Uri $projectUrl -Headers $headers -Method Get
    Write-Host "   Project access: SUCCESS" -ForegroundColor Green
    
    # Test work item types
    Write-Host "2. Testing work item types..." -ForegroundColor Green
    $witTypesUrl = "https://dev.azure.com/$OrganizationName/$EncodedProjectName/_apis/wit/workitemtypes?api-version=6.0"
    $witTypesResponse = Invoke-RestMethod -Uri $witTypesUrl -Headers $headers -Method Get
    Write-Host "   Available work item types: $($witTypesResponse.value.name -join ', ')" -ForegroundColor Gray
    
    # Get a sample work item to test with
    Write-Host "3. Finding sample work items..." -ForegroundColor Green
    $workItemsUrl = "https://dev.azure.com/$OrganizationName/$EncodedProjectName/_apis/wit/workitems?ids=1,2,3,4,5&api-version=6.0"
    try {
        $workItemsResponse = Invoke-RestMethod -Uri $workItemsUrl -Headers $headers -Method Get
        if ($workItemsResponse.value -and $workItemsResponse.value.Length -gt 0) {
            $sampleWorkItem = $workItemsResponse.value[0]
            Write-Host "   Sample work item found: ID $($sampleWorkItem.id)" -ForegroundColor Gray
            Write-Host "   Title: $($sampleWorkItem.fields.'System.Title')" -ForegroundColor Gray
            Write-Host "   Type: $($sampleWorkItem.fields.'System.WorkItemType')" -ForegroundColor Gray
            
            Write-Host "`nTo test requirements analysis, use work item ID: $($sampleWorkItem.id)" -ForegroundColor Yellow
        }
    } catch {
        Write-Host "   No accessible work items found (this is normal for new projects)" -ForegroundColor Gray
    }
    
    Write-Host "`nConfiguration Complete!" -ForegroundColor Green
    Write-Host "Project: $ProjectName" -ForegroundColor White
    Write-Host "Organization: $OrganizationName" -ForegroundColor White
    Write-Host "Mode: Read-Only" -ForegroundColor Blue
    
} catch {
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
}