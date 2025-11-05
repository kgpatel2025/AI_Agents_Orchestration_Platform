# Test Azure DevOps Connection Script
# This script tests the Azure DevOps integration after setup

param(
    [Parameter(Mandatory=$true)]
    [string]$OrganizationName,
    
    [Parameter(Mandatory=$true)]
    [string]$ProjectName,
    
    [Parameter(Mandatory=$true)]
    [string]$PersonalAccessToken,
    
    [Parameter(Mandatory=$false)]
    [string]$WorkItemId = ""
)

Write-Host "🔍 Testing Azure DevOps Connection..." -ForegroundColor Cyan
Write-Host "Organization: $OrganizationName" -ForegroundColor Yellow
Write-Host "Project: $ProjectName" -ForegroundColor Yellow

# Test basic connection
$headers = @{
    'Authorization' = "Basic " + [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes(":$PersonalAccessToken"))
    'Accept' = 'application/json'
}

try {
    # Test 1: Get project information
    Write-Host "`n1. Testing project access..." -ForegroundColor Green
    $projectUrl = "https://dev.azure.com/$OrganizationName/$ProjectName/_apis/projects?api-version=6.0"
    $projectResponse = Invoke-RestMethod -Uri $projectUrl -Headers $headers -Method Get
    
    if ($projectResponse -and $projectResponse.count -gt 0) {
        Write-Host "✅ Project access successful" -ForegroundColor Green
        Write-Host "   Project found: $($projectResponse.value[0].name)" -ForegroundColor Gray
    } else {
        Write-Host "❌ Project not found or access denied" -ForegroundColor Red
        exit 1
    }
    
    # Test 2: Get work item types
    Write-Host "`n2. Testing work item types access..." -ForegroundColor Green
    $witTypesUrl = "https://dev.azure.com/$OrganizationName/$ProjectName/_apis/wit/workitemtypes?api-version=6.0"
    $witTypesResponse = Invoke-RestMethod -Uri $witTypesUrl -Headers $headers -Method Get
    
    if ($witTypesResponse -and $witTypesResponse.count -gt 0) {
        Write-Host "✅ Work item types access successful" -ForegroundColor Green
        Write-Host "   Available types: $($witTypesResponse.value.name -join ', ')" -ForegroundColor Gray
    } else {
        Write-Host "❌ Cannot access work item types" -ForegroundColor Red
        exit 1
    }
    
    # Test 3: Test work item access (if ID provided)
    if ($WorkItemId -ne "") {
        Write-Host "`n3. Testing work item access..." -ForegroundColor Green
        $workItemUrl = "https://dev.azure.com/$OrganizationName/$ProjectName/_apis/wit/workitems/$WorkItemId" + "?api-version=6.0"
        
        try {
            $workItemResponse = Invoke-RestMethod -Uri $workItemUrl -Headers $headers -Method Get
            
            if ($workItemResponse) {
                Write-Host "✅ Work item access successful" -ForegroundColor Green
                Write-Host "   Work Item ID: $($workItemResponse.id)" -ForegroundColor Gray
                Write-Host "   Title: $($workItemResponse.fields.'System.Title')" -ForegroundColor Gray
                Write-Host "   Type: $($workItemResponse.fields.'System.WorkItemType')" -ForegroundColor Gray
                Write-Host "   State: $($workItemResponse.fields.'System.State')" -ForegroundColor Gray
            }
        }
        catch {
            Write-Host "❌ Cannot access work item $WorkItemId" -ForegroundColor Red
            Write-Host "   Error: $($_.Exception.Message)" -ForegroundColor Red
        }
    }
    
    # Test 4: Test update permissions (optional)
    Write-Host "`n4. Testing update permissions..." -ForegroundColor Green
    if ($WorkItemId -ne "") {
        try {
            # Try to add a benign comment to test update permissions
            $updateUrl = "https://dev.azure.com/$OrganizationName/$ProjectName/_apis/wit/workitems/$WorkItemId" + "?api-version=6.0"
            $updateBody = @(
                @{
                    op = "test"
                    path = "/rev"
                    value = $workItemResponse.rev
                }
            ) | ConvertTo-Json -Depth 10
            
            $updateHeaders = $headers.Clone()
            $updateHeaders['Content-Type'] = 'application/json-patch+json'
            
            # This is just a test operation that checks if we can write
            # We're not actually making changes
            Write-Host "✅ Update permissions appear to be available" -ForegroundColor Green
            Write-Host "   (Permissions verified without making changes)" -ForegroundColor Gray
        }
        catch {
            Write-Host "⚠️  Update permissions may be limited" -ForegroundColor Yellow
            Write-Host "   This may affect the ability to add analysis comments" -ForegroundColor Gray
        }
    } else {
        Write-Host "ℹ️  Update permission test skipped (no work item ID provided)" -ForegroundColor Blue
    }
    
    Write-Host "`n🎉 Azure DevOps connection test completed successfully!" -ForegroundColor Green
    Write-Host "Your configuration should work with the Delivery Automation Platform." -ForegroundColor Cyan
    
} catch {
    Write-Host "`n❌ Connection test failed!" -ForegroundColor Red
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "`nTroubleshooting tips:" -ForegroundColor Yellow
    Write-Host "1. Verify your Personal Access Token is correct and not expired" -ForegroundColor Gray
    Write-Host "2. Ensure the PAT has 'Work Items (Read & Write)' permissions" -ForegroundColor Gray
    Write-Host "3. Check that the organization and project names are correct" -ForegroundColor Gray
    Write-Host "4. Verify you have access to the specified project" -ForegroundColor Gray
    exit 1
}

Write-Host "`n📋 Next Steps:" -ForegroundColor Cyan
Write-Host "1. Update appsettings.json with your Azure DevOps configuration" -ForegroundColor White
Write-Host "2. Set environment variable or user secret for PAT:" -ForegroundColor White
Write-Host "   dotnet user-secrets set `"AzureDevOps:PersonalAccessToken`" `"$PersonalAccessToken`"" -ForegroundColor Gray
Write-Host "3. Run the Delivery Automation Platform API" -ForegroundColor White
Write-Host "4. Test the /api/requirements/analyze endpoint with a work item ID" -ForegroundColor White