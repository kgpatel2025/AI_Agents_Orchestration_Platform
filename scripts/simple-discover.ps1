param([string]$PersonalAccessToken)

$OrganizationName = "softuravault"
$headers = @{
    'Authorization' = "Basic " + [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes(":$PersonalAccessToken"))
    'Accept' = 'application/json'
}

Write-Host "Discovering Projects in SofturaVault..." -ForegroundColor Cyan

try {
    $projectsUrl = "https://dev.azure.com/$OrganizationName/_apis/projects?api-version=6.0"
    $response = Invoke-RestMethod -Uri $projectsUrl -Headers $headers -Method Get
    
    Write-Host "Available Projects:" -ForegroundColor Green
    foreach ($project in $response.value) {
        Write-Host "  - $($project.name)" -ForegroundColor White
    }
    
    Write-Host "`nNext: Run setup with one of these project names" -ForegroundColor Yellow
    
} catch {
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
}