param([string]$PersonalAccessToken)

$OrganizationName = "softuravault"
$ProjectName = "FCC Application Modernization for Legacy"

$headers = @{
    'Authorization' = "Basic " + [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes(":$PersonalAccessToken"))
    'Accept' = 'application/json'
}

Write-Host "Finding FCC Project Details..." -ForegroundColor Cyan

try {
    # Get all projects and find the FCC one
    $projectsUrl = "https://dev.azure.com/$OrganizationName/_apis/projects?api-version=6.0"
    $response = Invoke-RestMethod -Uri $projectsUrl -Headers $headers -Method Get
    
    $fccProject = $response.value | Where-Object { $_.name -eq $ProjectName }
    
    if ($fccProject) {
        Write-Host "Found FCC Project!" -ForegroundColor Green
        Write-Host "  ID: $($fccProject.id)" -ForegroundColor Gray
        Write-Host "  Name: $($fccProject.name)" -ForegroundColor Gray
        Write-Host "  State: $($fccProject.state)" -ForegroundColor Gray
        Write-Host "  URL: $($fccProject.url)" -ForegroundColor Gray
        
        # Test work item types using project ID
        $witTypesUrl = "https://dev.azure.com/$OrganizationName/$($fccProject.id)/_apis/wit/workitemtypes?api-version=6.0"
        $witTypesResponse = Invoke-RestMethod -Uri $witTypesUrl -Headers $headers -Method Get
        
        Write-Host "`nWork Item Types:" -ForegroundColor Green
        foreach ($wit in $witTypesResponse.value) {
            Write-Host "  - $($wit.name)" -ForegroundColor White
        }
        
        # Search for work items in this project
        $wiqlUrl = "https://dev.azure.com/$OrganizationName/$($fccProject.id)/_apis/wit/wiql?api-version=6.0"
        $wiqlQuery = @{
            query = "SELECT [System.Id], [System.Title], [System.WorkItemType] FROM WorkItems WHERE [System.TeamProject] = '$($fccProject.name)' ORDER BY [System.Id] DESC"
        } | ConvertTo-Json
        
        try {
            $wiqlResponse = Invoke-RestMethod -Uri $wiqlUrl -Headers $headers -Method Post -Body $wiqlQuery -ContentType "application/json"
            
            if ($wiqlResponse.workItems -and $wiqlResponse.workItems.Length -gt 0) {
                Write-Host "`nSample Work Items:" -ForegroundColor Green
                $sampleItems = $wiqlResponse.workItems | Select-Object -First 5
                
                foreach ($item in $sampleItems) {
                    Write-Host "  - ID: $($item.id)" -ForegroundColor White
                }
                
                Write-Host "`nYou can test the API with any of these work item IDs!" -ForegroundColor Yellow
            } else {
                Write-Host "`nNo work items found in this project yet." -ForegroundColor Blue
            }
        } catch {
            Write-Host "`nCannot query work items (may need different permissions)" -ForegroundColor Yellow
        }
        
        Write-Host "`nConfiguration Ready!" -ForegroundColor Green
        Write-Host "Project configured successfully for requirements analysis." -ForegroundColor White
        
    } else {
        Write-Host "Project '$ProjectName' not found!" -ForegroundColor Red
    }
    
} catch {
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
}