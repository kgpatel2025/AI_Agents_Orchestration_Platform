# SofturaVault Azure DevOps Setup Script
# Customized for organization: https://dev.azure.com/softuravault

param(
    [Parameter(Mandatory=$true)]
    [string]$ProjectName,
    
    [Parameter(Mandatory=$true)]
    [string]$PersonalAccessToken,
    
    [Parameter(Mandatory=$false)]
    [string]$WorkItemId = "",
    
    [Parameter(Mandatory=$false)]
    [switch]$ReadOnlyMode
)

$OrganizationName = "softuravault"
$AccessLevel = if ($ReadOnlyMode) { "READ-ONLY" } else { "READ-WRITE" }

Write-Host "🏢 SofturaVault Azure DevOps Setup" -ForegroundColor Cyan
Write-Host "Organization: https://dev.azure.com/$OrganizationName" -ForegroundColor Yellow
Write-Host "Project: $ProjectName" -ForegroundColor Yellow
Write-Host "Access Mode: $AccessLevel" -ForegroundColor $(if ($ReadOnlyMode) { "Blue" } else { "Green" })

# Test basic connection
$headers = @{
    'Authorization' = "Basic " + [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes(":$PersonalAccessToken"))
    'Accept' = 'application/json'
}

try {
    # Test 1: List all projects in the organization
    Write-Host "`n1. Discovering projects in SofturaVault organization..." -ForegroundColor Green
    $projectsUrl = "https://dev.azure.com/$OrganizationName/_apis/projects?api-version=6.0"
    $projectsResponse = Invoke-RestMethod -Uri $projectsUrl -Headers $headers -Method Get
    
    if ($projectsResponse -and $projectsResponse.count -gt 0) {
        Write-Host "✅ Organization access successful" -ForegroundColor Green
        Write-Host "   Available projects:" -ForegroundColor Gray
        foreach ($project in $projectsResponse.value) {
            if ($project.name -eq $ProjectName) {
                Write-Host "   ✅ $($project.name) (TARGET PROJECT)" -ForegroundColor Green
            } else {
                Write-Host "   • $($project.name)" -ForegroundColor Gray
            }
        }
        
        # Check if the specified project exists
        $targetProject = $projectsResponse.value | Where-Object { $_.name -eq $ProjectName }
        if (-not $targetProject) {
            Write-Host "`n❌ Project '$ProjectName' not found in SofturaVault organization" -ForegroundColor Red
            Write-Host "Available projects: $($projectsResponse.value.name -join ', ')" -ForegroundColor Yellow
            exit 1
        }
    } else {
        Write-Host "❌ Cannot access SofturaVault organization or no projects found" -ForegroundColor Red
        exit 1
    }
    
    # Test 2: Get work item types for the specific project
    Write-Host "`n2. Testing work item types for project '$ProjectName'..." -ForegroundColor Green
    $witTypesUrl = "https://dev.azure.com/$OrganizationName/$ProjectName/_apis/wit/workitemtypes?api-version=6.0"
    $witTypesResponse = Invoke-RestMethod -Uri $witTypesUrl -Headers $headers -Method Get
    
    if ($witTypesResponse -and $witTypesResponse.count -gt 0) {
        Write-Host "✅ Work item types access successful" -ForegroundColor Green
        Write-Host "   Available types: $($witTypesResponse.value.name -join ', ')" -ForegroundColor Gray
    } else {
        Write-Host "❌ Cannot access work item types for project '$ProjectName'" -ForegroundColor Red
        exit 1
    }
    
    # Test 3: Test work item access (if ID provided)
    if ($WorkItemId -ne "") {
        Write-Host "`n3. Testing work item access for ID $WorkItemId..." -ForegroundColor Green
        $workItemUrl = "https://dev.azure.com/$OrganizationName/$ProjectName/_apis/wit/workitems/$WorkItemId" + "?api-version=6.0"
        
        try {
            $workItemResponse = Invoke-RestMethod -Uri $workItemUrl -Headers $headers -Method Get
            
            if ($workItemResponse) {
                Write-Host "✅ Work item access successful" -ForegroundColor Green
                Write-Host "   Work Item ID: $($workItemResponse.id)" -ForegroundColor Gray
                Write-Host "   Title: $($workItemResponse.fields.'System.Title')" -ForegroundColor Gray
                Write-Host "   Type: $($workItemResponse.fields.'System.WorkItemType')" -ForegroundColor Gray
                Write-Host "   State: $($workItemResponse.fields.'System.State')" -ForegroundColor Gray
                Write-Host "   Assigned To: $($workItemResponse.fields.'System.AssignedTo'.displayName)" -ForegroundColor Gray
            }
        }
        catch {
            Write-Host "❌ Cannot access work item $WorkItemId" -ForegroundColor Red
            Write-Host "   Error: $($_.Exception.Message)" -ForegroundColor Red
            Write-Host "   Make sure the work item exists in project '$ProjectName'" -ForegroundColor Yellow
        }
    } else {
        Write-Host "`n3. Work item test skipped (no ID provided)" -ForegroundColor Blue
        Write-Host "   To test work item access, run with -WorkItemId parameter" -ForegroundColor Gray
    }
    
    Write-Host "`n🎉 SofturaVault Azure DevOps connection test completed successfully!" -ForegroundColor Green
    
    # Generate the exact configuration
    Write-Host "`n📋 Your Configuration:" -ForegroundColor Cyan
    Write-Host "appsettings.json:" -ForegroundColor White
    
    $enableAutoUpdates = if ($ReadOnlyMode) { "false" } else { "true" }
    $readOnlyModeValue = if ($ReadOnlyMode) { "true" } else { "false" }
    
    Write-Host @"
{
  "AzureDevOps": {
    "OrganizationName": "$OrganizationName",
    "ProjectName": "$ProjectName",
    "PersonalAccessToken": "",
    "QualityScoreFieldName": "Custom.QualityScore",
    "TimeoutSeconds": 30,
    "EnableAutoUpdates": $enableAutoUpdates,
    "ReadOnlyMode": $readOnlyModeValue,
    "SupportedWorkItemTypes": ["User Story", "Bug", "Feature", "Epic", "Task"]
  }
}
"@ -ForegroundColor Gray
    
    Write-Host "`nSecure PAT Configuration:" -ForegroundColor White
    Write-Host "cd `"c:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\DeliveryAutomationPlatform.API`"" -ForegroundColor Gray
    Write-Host "dotnet user-secrets set `"AzureDevOps:PersonalAccessToken`" `"$PersonalAccessToken`"" -ForegroundColor Gray
    
} catch {
    Write-Host "`n❌ Connection test failed!" -ForegroundColor Red
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "`nTroubleshooting for SofturaVault:" -ForegroundColor Yellow
    Write-Host "1. Verify your Personal Access Token is correct and not expired" -ForegroundColor Gray
    Write-Host "2. Ensure the PAT has 'Work Items (Read & Write)' permissions" -ForegroundColor Gray
    Write-Host "3. Check that you have access to the '$ProjectName' project in SofturaVault" -ForegroundColor Gray
    Write-Host "4. Verify the project name matches exactly (case-sensitive)" -ForegroundColor Gray
    exit 1
}

Write-Host "`n🚀 Next Steps:" -ForegroundColor Cyan
Write-Host "1. Update appsettings.json ProjectName to: '$ProjectName'" -ForegroundColor White
Write-Host "2. Set your PAT as a user secret (shown above)" -ForegroundColor White
Write-Host "3. Run: dotnet run --project src/DeliveryAutomationPlatform.API" -ForegroundColor White
Write-Host "4. Test endpoint: POST /api/requirements/analyze" -ForegroundColor White
Write-Host "   Example payload: { `"source`": `"azure-devops`", `"workItemId`": `"$WorkItemId`" }" -ForegroundColor Gray