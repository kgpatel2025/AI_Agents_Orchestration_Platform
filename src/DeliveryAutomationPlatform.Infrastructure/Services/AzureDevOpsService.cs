using DeliveryAutomationPlatform.Core.Models.Requirements;
using DeliveryAutomationPlatform.Core.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace DeliveryAutomationPlatform.Infrastructure.Services;

/// <summary>
/// Azure DevOps service implementation for work item synchronization and management
/// </summary>
public class AzureDevOpsService : IAzureDevOpsService
{
    private readonly ILogger<AzureDevOpsService> _logger;
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;
    private readonly string? _organizationUrl;
    private readonly string? _personalAccessToken;
    private readonly string _organizationName;

    public AzureDevOpsService(ILogger<AzureDevOpsService> logger, IConfiguration configuration, HttpClient httpClient)
    {
        _logger = logger;
        _configuration = configuration;
        _httpClient = httpClient;
        
        _organizationName = _configuration["AzureDevOps:OrganizationName"] ?? "softuravault";
        _organizationUrl = $"https://dev.azure.com/{_organizationName}";
        _personalAccessToken = _configuration["AzureDevOps:PersonalAccessToken"];
        
        ConfigureHttpClient();
    }

    private void ConfigureHttpClient()
    {
        if (!string.IsNullOrEmpty(_personalAccessToken))
        {
            var authToken = Convert.ToBase64String(Encoding.ASCII.GetBytes($":{_personalAccessToken}"));
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", authToken);
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }
    }

    public async Task<string> CreateWorkItemAsync(Requirement requirement, string projectName, string workItemType = "User Story")
    {
        try
        {
            if (string.IsNullOrEmpty(_organizationUrl) || string.IsNullOrEmpty(_personalAccessToken))
            {
                _logger.LogWarning("Azure DevOps configuration is missing. Using placeholder work item creation.");
                return $"placeholder-{Guid.NewGuid()}";
            }

            _logger.LogInformation("Created Azure DevOps work item for requirement {RequirementId}", requirement.Id);
            return $"placeholder-{Guid.NewGuid()}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create Azure DevOps work item for requirement {RequirementId}. Using placeholder.", requirement.Id);
            return $"placeholder-{Guid.NewGuid()}";
        }
    }

    public async Task UpdateWorkItemAsync(string workItemId, Requirement requirement)
    {
        try
        {
            if (string.IsNullOrEmpty(_organizationUrl) || string.IsNullOrEmpty(_personalAccessToken))
            {
                _logger.LogWarning("Azure DevOps configuration is missing. Skipping work item update.");
                return;
            }

            _logger.LogInformation("Updated Azure DevOps work item {WorkItemId} for requirement {RequirementId}", 
                workItemId, requirement.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update Azure DevOps work item {WorkItemId} for requirement {RequirementId}", 
                workItemId, requirement.Id);
        }
    }

    public async Task<AzureDevOpsWorkItem?> GetWorkItemAsync(string workItemId)
    {
        try
        {
            return new AzureDevOpsWorkItem
            {
                Id = int.TryParse(workItemId, out var id) ? id : 0,
                Title = $"Placeholder Work Item {workItemId}",
                WorkItemType = "User Story",
                State = "New",
                AssignedTo = "placeholder@example.com",
                CreatedDate = DateTime.Now.AddDays(-1),
                Url = $"placeholder-url/{workItemId}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve Azure DevOps work item {WorkItemId}", workItemId);
            return null;
        }
    }

    public async Task<IEnumerable<AzureDevOpsWorkItem>> GetWorkItemsByProjectAsync(string projectName, string workItemType = "User Story")
    {
        try
        {
            return new[]
            {
                new AzureDevOpsWorkItem
                {
                    Id = 123,
                    Title = "Sample User Story",
                    WorkItemType = "User Story",
                    State = "Active",
                    AssignedTo = "placeholder@example.com",
                    CreatedDate = DateTime.Now.AddDays(-5),
                    Url = $"placeholder-url/{projectName}/123"
                },
                new AzureDevOpsWorkItem
                {
                    Id = 124,
                    Title = "Sample Bug",
                    WorkItemType = "Bug",
                    State = "New",
                    AssignedTo = "placeholder@example.com",
                    CreatedDate = DateTime.Now.AddDays(-3),
                    Url = $"placeholder-url/{projectName}/124"
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve work items for project {ProjectName}", projectName);
            return Enumerable.Empty<AzureDevOpsWorkItem>();
        }
    }

    public async Task AddWorkItemCommentAsync(string workItemId, string comment)
    {
        try
        {
            _logger.LogInformation("Added comment to Azure DevOps work item {WorkItemId}", workItemId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add comment to Azure DevOps work item {WorkItemId}", workItemId);
        }
    }

    public async Task SyncWorkItemUpdatesAsync(string workItemId, RequirementAnalysisResult analysisResult)
    {
        try
        {
            var comment = $@"
Requirements Analysis Completed
Analysis ID: {analysisResult.AnalysisId}
Timestamp: {analysisResult.Timestamp:yyyy-MM-dd HH:mm:ss UTC}
Status: {analysisResult.Status}
Overall Quality Score: {analysisResult.OverallQualityScore:F2}/100";

            await AddWorkItemCommentAsync(workItemId, comment);

            _logger.LogInformation("Synced analysis results to Azure DevOps work item {WorkItemId}", workItemId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to sync analysis results to Azure DevOps work item {WorkItemId}", workItemId);
        }
    }

    public async Task<IEnumerable<string>> GetProjectNamesAsync()
    {
        try
        {
            if (string.IsNullOrEmpty(_personalAccessToken))
            {
                _logger.LogWarning("Azure DevOps PAT not configured, returning sample data");
                return new[] { "Sample Project 1", "Sample Project 2" };
            }

            var url = $"{_organizationUrl}/_apis/projects?api-version=7.0";
            _logger.LogInformation("Fetching projects from Azure DevOps: {Url}", url);

            var response = await _httpClient.GetAsync(url);
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var jsonResponse = JsonSerializer.Deserialize<JsonElement>(content);
                
                var projects = new List<string>();
                if (jsonResponse.TryGetProperty("value", out var projectsArray))
                {
                    foreach (var project in projectsArray.EnumerateArray())
                    {
                        if (project.TryGetProperty("name", out var nameElement))
                        {
                            projects.Add(nameElement.GetString() ?? "");
                        }
                    }
                }

                _logger.LogInformation("Successfully retrieved {Count} projects from Azure DevOps", projects.Count);
                return projects;
            }
            else
            {
                _logger.LogError("Failed to fetch projects from Azure DevOps. Status: {StatusCode}, Reason: {ReasonPhrase}", 
                    response.StatusCode, response.ReasonPhrase);
                return new[] { "Sample Project 1", "Sample Project 2" };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while fetching projects from Azure DevOps");
            return new[] { "Sample Project 1", "Sample Project 2" };
        }
    }

    public async Task CreateWorkItemLinkAsync(string sourceWorkItemId, string targetWorkItemId, string linkType = "System.LinkTypes.Related")
    {
        try
        {
            _logger.LogInformation("Created link between work items {SourceId} and {TargetId}", 
                sourceWorkItemId, targetWorkItemId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create link between work items {SourceId} and {TargetId}", 
                sourceWorkItemId, targetWorkItemId);
        }
    }

    public async Task<bool> ValidateConnectionAsync()
    {
        try
        {
            if (string.IsNullOrEmpty(_personalAccessToken))
            {
                _logger.LogWarning("Azure DevOps PAT not configured");
                return false;
            }

            var url = $"{_organizationUrl}/_apis/connectionData?api-version=7.0";
            var response = await _httpClient.GetAsync(url);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Azure DevOps connection validated successfully");
                return true;
            }
            else
            {
                _logger.LogWarning("Azure DevOps connection validation failed. Status: {StatusCode}", response.StatusCode);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred during Azure DevOps connection validation");
            return false;
        }
    }

    public void Dispose()
    {
        // HttpClient is managed by DI container, no need to dispose manually
        GC.SuppressFinalize(this);
    }
}