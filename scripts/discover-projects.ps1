# Discover Projects in SofturaVault Organization
param(
    [Parameter(Mandatory=$true)]
    [string]$PersonalAccessToken
)

$OrganizationName = "softuravault"

Write-Host "🔍 Discovering Projects in SofturaVault Organization" -ForegroundColor Cyan
Write-Host "Organization: https://dev.azure.com/$OrganizationName" -ForegroundColor Yellow

# Test basic connection
$headers = @{
    'Authorization' = "Basic " + [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes(":$PersonalAccessToken"))
    'Accept' = 'application/json'
}

try {
    # Get all projects in the organization
    Write-Host "`nFetching available projects..." -ForegroundColor Green
    $projectsUrl = "https://dev.azure.com/$OrganizationName/_apis/projects?api-version=6.0"
    $projectsResponse = Invoke-RestMethod -Uri $projectsUrl -Headers $headers -Method Get
    
    if ($projectsResponse -and $projectsResponse.count -gt 0) {
        Write-Host "✅ Successfully connected to SofturaVault organization" -ForegroundColor Green
        Write-Host "`n📋 Available Projects:" -ForegroundColor Cyan
        
        $projects = $projectsResponse.value | Sort-Object name
        for ($i = 0; $i -lt $projects.Length; $i++) {
            $project = $projects[$i]
            Write-Host "   $($i + 1). $($project.name)" -ForegroundColor White
            Write-Host "      Description: $($project.description)" -ForegroundColor Gray
            Write-Host "      State: $($project.state)" -ForegroundColor Gray
            Write-Host "      Visibility: $($project.visibility)" -ForegroundColor Gray
            Write-Host ""
        }
        
        Write-Host "🎯 Next Steps:" -ForegroundColor Cyan
        Write-Host "Choose one of the projects above and run:" -ForegroundColor White
        Write-Host ".\setup-softuravault-devops.ps1 -ProjectName 'PROJECT_NAME_HERE' -PersonalAccessToken 'your-pat' -ReadOnlyMode" -ForegroundColor Gray
        Write-Host ""
        Write-Host "Example:" -ForegroundColor Yellow
        if ($projects.Length -gt 0) {
            Write-Host ".\setup-softuravault-devops.ps1 -ProjectName '$($projects[0].name)' -PersonalAccessToken 'your-pat' -ReadOnlyMode" -ForegroundColor Gray
        }
        
    } else {
        Write-Host "❌ No projects found or access denied" -ForegroundColor Red
        Write-Host "This could mean:" -ForegroundColor Yellow
        Write-Host "1. Your PAT doesn't have 'Project and Team (Read)' permissions" -ForegroundColor Gray
        Write-Host "2. You don't have access to any projects in this organization" -ForegroundColor Gray
        Write-Host "3. The organization name is incorrect" -ForegroundColor Gray
        exit 1
    }
    
} catch {
    Write-Host "❌ Failed to connect to SofturaVault organization!" -ForegroundColor Red
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "`nTroubleshooting:" -ForegroundColor Yellow
    Write-Host "1. Verify your Personal Access Token is correct and not expired" -ForegroundColor Gray
    Write-Host "2. Ensure the PAT has 'Project and Team (Read)' permissions" -ForegroundColor Gray
    Write-Host "3. Check that you have access to the SofturaVault organization" -ForegroundColor Gray
    Write-Host "4. Verify the organization URL: https://dev.azure.com/softuravault" -ForegroundColor Gray
    exit 1
}