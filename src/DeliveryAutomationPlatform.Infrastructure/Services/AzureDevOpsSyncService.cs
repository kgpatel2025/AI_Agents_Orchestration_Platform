using DeliveryAutomationPlatform.Core.Models.AzureDevOps;
using DeliveryAutomationPlatform.Core.Services;
using DeliveryAutomationPlatform.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using AzureDevOpsWorkItemEntity = DeliveryAutomationPlatform.Core.Models.AzureDevOps.AzureDevOpsWorkItem;

namespace DeliveryAutomationPlatform.Infrastructure.Services;

/// <summary>
/// Azure DevOps synchronization service implementation
/// Handles one-time initial pull and incremental sync from Azure DevOps to local SQLite database
/// </summary>
public class AzureDevOpsSyncService : IAzureDevOpsSyncService
{
    private readonly ILogger<AzureDevOpsSyncService> _logger;
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;
    private readonly DeliveryAutomationDbContext _dbContext;
    private readonly string _organizationUrl;
    private readonly string _organizationName;
    private readonly string? _personalAccessToken;

    public AzureDevOpsSyncService(
        ILogger<AzureDevOpsSyncService> logger,
        IConfiguration configuration,
        HttpClient httpClient,
        DeliveryAutomationDbContext dbContext)
    {
        _logger = logger;
        _configuration = configuration;
        _httpClient = httpClient;
        _dbContext = dbContext;
        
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

    public async Task<AzureDevOpsSyncSession> PerformInitialSyncAsync(CancellationToken cancellationToken = default)
    {
        var session = CreateSyncSession("Initial");
        _logger.LogInformation("Starting initial Azure DevOps sync for organization {Organization}", _organizationName);

        try
        {
            // Check if we already have an initial sync
            var hasInitialSync = await HasPerformedInitialSyncAsync();
            if (hasInitialSync)
            {
                _logger.LogWarning("Initial sync has already been performed. Use incremental sync instead.");
                session.Status = "Failed";
                session.ErrorMessage = "Initial sync has already been performed";
                await SaveSyncSessionAsync(session);
                return session;
            }

            // Step 1: Sync all projects
            session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Starting project synchronization");
            var projects = await SyncAllProjectsAsync(session, cancellationToken);
            
            // Step 2: Sync work items for each project
            foreach (var project in projects)
            {
                session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Syncing work items for project: {project.Name}");
                await SyncProjectWorkItemsAsync(project.Id, session, cancellationToken);
            }

            // Complete the sync session
            session.EndTime = DateTime.UtcNow;
            session.Status = "Completed";
            session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Initial sync completed successfully");
            
            _logger.LogInformation("Initial sync completed. Total items: {Total}, Successful: {Successful}, Failed: {Failed}",
                session.TotalItems, session.SuccessfulItems, session.FailedItems);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during initial Azure DevOps sync");
            session.EndTime = DateTime.UtcNow;
            session.Status = "Failed";
            session.ErrorMessage = ex.Message;
            session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] ERROR: {ex.Message}");
        }

        await SaveSyncSessionAsync(session);
        return session;
    }

    public async Task<AzureDevOpsSyncSession> PerformIncrementalSyncAsync(CancellationToken cancellationToken = default)
    {
        var session = CreateSyncSession("Incremental");
        _logger.LogInformation("Starting incremental Azure DevOps sync for organization {Organization}", _organizationName);

        try
        {
            // Check if initial sync has been performed
            var hasInitialSync = await HasPerformedInitialSyncAsync();
            if (!hasInitialSync)
            {
                _logger.LogWarning("Initial sync has not been performed. Running initial sync first.");
                return await PerformInitialSyncAsync(cancellationToken);
            }

            // Get the last sync time
            var lastSyncSession = await _dbContext.AzureDevOpsSyncSessions
                .Where(s => s.Status == "Completed")
                .OrderByDescending(s => s.EndTime)
                .FirstOrDefaultAsync(cancellationToken);

            var lastSyncTime = lastSyncSession?.EndTime ?? DateTime.UtcNow.AddDays(-7);
            session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Incremental sync since: {lastSyncTime:yyyy-MM-dd HH:mm:ss} UTC");

            // Step 1: Check for new or updated projects
            await SyncUpdatedProjectsAsync(session, lastSyncTime, cancellationToken);

            // Step 2: Check for updated work items in each project
            var projects = await _dbContext.AzureDevOpsProjects.ToListAsync(cancellationToken);
            foreach (var project in projects)
            {
                session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Checking for updated work items in project: {project.Name}");
                await SyncUpdatedWorkItemsAsync(project.Id, session, lastSyncTime, cancellationToken);
            }

            // Complete the sync session
            session.EndTime = DateTime.UtcNow;
            session.Status = "Completed";
            session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Incremental sync completed successfully");
            
            _logger.LogInformation("Incremental sync completed. Total items: {Total}, Successful: {Successful}, Failed: {Failed}",
                session.TotalItems, session.SuccessfulItems, session.FailedItems);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during incremental Azure DevOps sync");
            session.EndTime = DateTime.UtcNow;
            session.Status = "Failed";
            session.ErrorMessage = ex.Message;
            session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] ERROR: {ex.Message}");
        }

        await SaveSyncSessionAsync(session);
        return session;
    }

    public async Task<AzureDevOpsSyncSession> SyncProjectAsync(string projectId, CancellationToken cancellationToken = default)
    {
        var session = CreateSyncSession("Manual");
        session.Configuration["ProjectId"] = projectId;
        
        _logger.LogInformation("Starting manual sync for project {ProjectId}", projectId);

        try
        {
            // Sync the specific project
            session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Syncing project: {projectId}");
            var project = await SyncSingleProjectAsync(projectId, session, cancellationToken);
            
            if (project != null)
            {
                // Sync work items for the project
                session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Syncing work items for project: {project.Name}");
                await SyncProjectWorkItemsAsync(projectId, session, cancellationToken);
            }

            session.EndTime = DateTime.UtcNow;
            session.Status = "Completed";
            session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Project sync completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during project sync for {ProjectId}", projectId);
            session.EndTime = DateTime.UtcNow;
            session.Status = "Failed";
            session.ErrorMessage = ex.Message;
            session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] ERROR: {ex.Message}");
        }

        await SaveSyncSessionAsync(session);
        return session;
    }

    public async Task<AzureDevOpsSyncSession?> GetLastSyncStatusAsync()
    {
        return await _dbContext.AzureDevOpsSyncSessions
            .OrderByDescending(s => s.StartTime)
            .FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<AzureDevOpsSyncSession>> GetSyncHistoryAsync(string? syncType = null, string? status = null, int limit = 50)
    {
        var query = _dbContext.AzureDevOpsSyncSessions.AsQueryable();

        if (!string.IsNullOrEmpty(syncType))
        {
            query = query.Where(s => s.SyncType == syncType);
        }

        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(s => s.Status == status);
        }

        return await query
            .OrderByDescending(s => s.StartTime)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<bool> HasPerformedInitialSyncAsync()
    {
        return await _dbContext.AzureDevOpsSyncSessions
            .AnyAsync(s => s.SyncType == "Initial" && s.Status == "Completed");
    }

    public async Task<AzureDevOpsSyncMetadata?> GetSyncMetadataAsync(string entityType, string entityId)
    {
        return await _dbContext.AzureDevOpsSyncMetadata
            .FirstOrDefaultAsync(sm => sm.EntityType == entityType && sm.EntityId == entityId);
    }

    public async Task UpdateSyncMetadataAsync(AzureDevOpsSyncMetadata metadata)
    {
        var existing = await GetSyncMetadataAsync(metadata.EntityType, metadata.EntityId);
        
        if (existing != null)
        {
            existing.LastSyncTime = metadata.LastSyncTime;
            existing.LastModifiedTime = metadata.LastModifiedTime;
            existing.SyncStatus = metadata.SyncStatus;
            existing.ErrorMessage = metadata.ErrorMessage;
            existing.RetryCount = metadata.RetryCount;
            existing.SyncConfiguration = metadata.SyncConfiguration;
            
            _dbContext.AzureDevOpsSyncMetadata.Update(existing);
        }
        else
        {
            await _dbContext.AzureDevOpsSyncMetadata.AddAsync(metadata);
        }

        await _dbContext.SaveChangesAsync();
    }

    private async Task<List<AzureDevOpsProject>> SyncAllProjectsAsync(AzureDevOpsSyncSession session, CancellationToken cancellationToken)
    {
        var projects = new List<AzureDevOpsProject>();
        
        try
        {
            var url = $"{_organizationUrl}/_apis/projects?api-version=7.0";
            var response = await _httpClient.GetAsync(url, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                var jsonResponse = JsonSerializer.Deserialize<JsonElement>(content);
                
                if (jsonResponse.TryGetProperty("value", out var projectsArray))
                {
                    foreach (var projectJson in projectsArray.EnumerateArray())
                    {
                        try
                        {
                            var project = await ParseAndSaveProjectAsync(projectJson, session, cancellationToken);
                            if (project != null)
                            {
                                projects.Add(project);
                                session.SuccessfulItems++;
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error parsing project data");
                            session.FailedItems++;
                        }
                        
                        session.ProcessedItems++;
                    }
                    
                    session.TotalItems += projectsArray.GetArrayLength();
                }
            }
            else
            {
                throw new HttpRequestException($"Failed to fetch projects: {response.StatusCode} - {response.ReasonPhrase}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error syncing projects from Azure DevOps");
            throw;
        }

        return projects;
    }

    private async Task<AzureDevOpsProject?> ParseAndSaveProjectAsync(JsonElement projectJson, AzureDevOpsSyncSession session, CancellationToken cancellationToken)
    {
        try
        {
            var id = projectJson.GetProperty("id").GetString() ?? string.Empty;
            var name = projectJson.GetProperty("name").GetString() ?? string.Empty;
            var description = projectJson.TryGetProperty("description", out var descProp) ? descProp.GetString() ?? string.Empty : string.Empty;
            var url = projectJson.TryGetProperty("url", out var urlProp) ? urlProp.GetString() ?? string.Empty : string.Empty;
            var state = projectJson.TryGetProperty("state", out var stateProp) ? stateProp.GetString() ?? string.Empty : string.Empty;
            var visibility = projectJson.TryGetProperty("visibility", out var visProp) ? visProp.GetString() ?? string.Empty : string.Empty;
            
            var lastUpdated = DateTime.UtcNow;
            if (projectJson.TryGetProperty("lastUpdateTime", out var lastUpdateProp) && 
                DateTime.TryParse(lastUpdateProp.GetString(), out var parsedDate))
            {
                lastUpdated = parsedDate.ToUniversalTime();
            }

            var project = new AzureDevOpsProject
            {
                Id = id,
                Name = name,
                Description = description,
                Url = url,
                State = state,
                Visibility = visibility,
                LastUpdated = lastUpdated,
                SyncedAt = DateTime.UtcNow
            };

            // Check if project already exists
            var existingProject = await _dbContext.AzureDevOpsProjects
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

            if (existingProject != null)
            {
                // Update existing project
                existingProject.Name = name;
                existingProject.Description = description;
                existingProject.Url = url;
                existingProject.State = state;
                existingProject.Visibility = visibility;
                existingProject.LastUpdated = lastUpdated;
                existingProject.SyncedAt = DateTime.UtcNow;
                
                _dbContext.AzureDevOpsProjects.Update(existingProject);
                session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Updated project: {name}");
                
                project = existingProject;
            }
            else
            {
                // Add new project
                await _dbContext.AzureDevOpsProjects.AddAsync(project, cancellationToken);
                session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Added new project: {name}");
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            // Update sync metadata
            await UpdateSyncMetadataAsync(new AzureDevOpsSyncMetadata
            {
                Id = $"Project_{id}",
                EntityType = "Projects",
                EntityId = id,
                LastSyncTime = DateTime.UtcNow,
                LastModifiedTime = lastUpdated,
                SyncStatus = "Success",
                ErrorMessage = null,
                RetryCount = 0,
                SyncConfiguration = new Dictionary<string, object>
                {
                    ["ProjectName"] = name,
                    ["SyncMethod"] = "API"
                }
            });

            return project;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing project JSON");
            throw;
        }
    }

    private async Task SyncProjectWorkItemsAsync(string projectId, AzureDevOpsSyncSession session, CancellationToken cancellationToken)
    {
        try
        {
            // Get all work items for the project using Azure DevOps WIQL (Work Item Query Language)
            var wiqlQuery = new
            {
                query = "SELECT [System.Id], [System.Title], [System.WorkItemType], [System.State], [System.AssignedTo], [System.ChangedDate] FROM WorkItems WHERE [System.TeamProject] = @project ORDER BY [System.ChangedDate] DESC"
            };

            var wiqlUrl = $"{_organizationUrl}/{projectId}/_apis/wit/wiql?api-version=7.0";
            var wiqlContent = new StringContent(JsonSerializer.Serialize(wiqlQuery), Encoding.UTF8, "application/json");
            var wiqlResponse = await _httpClient.PostAsync(wiqlUrl, wiqlContent, cancellationToken);

            if (wiqlResponse.IsSuccessStatusCode)
            {
                var wiqlResult = await wiqlResponse.Content.ReadAsStringAsync(cancellationToken);
                var wiqlJson = JsonSerializer.Deserialize<JsonElement>(wiqlResult);

                if (wiqlJson.TryGetProperty("workItems", out var workItemsArray))
                {
                    var workItemIds = new List<int>();
                    foreach (var workItem in workItemsArray.EnumerateArray())
                    {
                        if (workItem.TryGetProperty("id", out var idProp))
                        {
                            workItemIds.Add(idProp.GetInt32());
                        }
                    }

                    // Fetch detailed work item data in batches
                    const int batchSize = 200; // Azure DevOps API limit
                    for (int i = 0; i < workItemIds.Count; i += batchSize)
                    {
                        var batch = workItemIds.Skip(i).Take(batchSize);
                        await SyncWorkItemBatchAsync(projectId, batch.ToList(), session, cancellationToken);
                    }
                }
            }
            else
            {
                session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Warning: Failed to query work items for project {projectId}: {wiqlResponse.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error syncing work items for project {ProjectId}", projectId);
            session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Error syncing work items for project {projectId}: {ex.Message}");
        }
    }

    private async Task SyncWorkItemBatchAsync(string projectId, List<int> workItemIds, AzureDevOpsSyncSession session, CancellationToken cancellationToken)
    {
        if (!workItemIds.Any()) return;

        try
        {
            var idsString = string.Join(",", workItemIds);
            var url = $"{_organizationUrl}/_apis/wit/workitems?ids={idsString}&$expand=All&api-version=7.0";
            
            var response = await _httpClient.GetAsync(url, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                var jsonResponse = JsonSerializer.Deserialize<JsonElement>(content);
                
                if (jsonResponse.TryGetProperty("value", out var workItemsArray))
                {
                    foreach (var workItemJson in workItemsArray.EnumerateArray())
                    {
                        try
                        {
                            await ParseAndSaveWorkItemAsync(projectId, workItemJson, session, cancellationToken);
                            session.SuccessfulItems++;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error parsing work item data");
                            session.FailedItems++;
                        }
                        
                        session.ProcessedItems++;
                    }
                    
                    session.TotalItems += workItemsArray.GetArrayLength();
                }
            }
            else
            {
                session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Warning: Failed to fetch work item batch: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error syncing work item batch for project {ProjectId}", projectId);
            session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Error syncing work item batch: {ex.Message}");
        }
    }

    private async Task ParseAndSaveWorkItemAsync(string projectId, JsonElement workItemJson, AzureDevOpsSyncSession session, CancellationToken cancellationToken)
    {
        try
        {
            var id = workItemJson.GetProperty("id").GetInt32();
            var fields = workItemJson.GetProperty("fields");
            
            var workItem = new AzureDevOpsWorkItemEntity
            {
                Id = id,
                ProjectId = projectId,
                Title = GetFieldValue(fields, "System.Title") ?? string.Empty,
                WorkItemType = GetFieldValue(fields, "System.WorkItemType") ?? string.Empty,
                State = GetFieldValue(fields, "System.State") ?? string.Empty,
                AssignedTo = GetFieldValue(fields, "System.AssignedTo") ?? string.Empty,
                Description = GetFieldValue(fields, "System.Description") ?? string.Empty,
                AcceptanceCriteria = GetFieldValue(fields, "Microsoft.VSTS.Common.AcceptanceCriteria") ?? string.Empty,
                CreatedBy = GetFieldValue(fields, "System.CreatedBy") ?? string.Empty,
                ChangedBy = GetFieldValue(fields, "System.ChangedBy") ?? string.Empty,
                Tags = GetFieldValue(fields, "System.Tags") ?? string.Empty,
                Priority = GetFieldValue(fields, "Microsoft.VSTS.Common.Priority") ?? string.Empty,
                Severity = GetFieldValue(fields, "Microsoft.VSTS.Common.Severity") ?? string.Empty,
                AreaPath = GetFieldValue(fields, "System.AreaPath") ?? string.Empty,
                IterationPath = GetFieldValue(fields, "System.IterationPath") ?? string.Empty,
                SyncedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            // Parse dates
            if (DateTime.TryParse(GetFieldValue(fields, "System.CreatedDate"), out var createdDate))
                workItem.CreatedDate = createdDate.ToUniversalTime();
            
            if (DateTime.TryParse(GetFieldValue(fields, "System.ChangedDate"), out var changedDate))
                workItem.ChangedDate = changedDate.ToUniversalTime();

            // Parse story points
            if (int.TryParse(GetFieldValue(fields, "Microsoft.VSTS.Scheduling.StoryPoints"), out var storyPoints))
                workItem.StoryPoints = storyPoints;

            // Get URL from the main object
            if (workItemJson.TryGetProperty("url", out var urlProp))
                workItem.Url = urlProp.GetString() ?? string.Empty;

            // Store all additional fields in AdditionalFields
            workItem.AdditionalFields = new Dictionary<string, object>();
            foreach (var field in fields.EnumerateObject())
            {
                if (!IsStandardField(field.Name))
                {
                    workItem.AdditionalFields[field.Name] = field.Value.ToString();
                }
            }

            // Check if work item already exists
            var existingWorkItem = await _dbContext.AzureDevOpsWorkItems
                .FirstOrDefaultAsync(wi => wi.Id == id, cancellationToken);

            if (existingWorkItem != null)
            {
                // Update existing work item
                UpdateWorkItemProperties(existingWorkItem, workItem);
                _dbContext.AzureDevOpsWorkItems.Update(existingWorkItem);
                session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Updated work item {id}: {workItem.Title}");
            }
            else
            {
                // Add new work item
                await _dbContext.AzureDevOpsWorkItems.AddAsync(workItem, cancellationToken);
                session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Added new work item {id}: {workItem.Title}");
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            // Update sync metadata
            await UpdateSyncMetadataAsync(new AzureDevOpsSyncMetadata
            {
                Id = $"WorkItem_{id}",
                EntityType = "WorkItems",
                EntityId = id.ToString(),
                LastSyncTime = DateTime.UtcNow,
                LastModifiedTime = workItem.ChangedDate,
                SyncStatus = "Success",
                ErrorMessage = null,
                RetryCount = 0,
                SyncConfiguration = new Dictionary<string, object>
                {
                    ["ProjectId"] = projectId,
                    ["WorkItemType"] = workItem.WorkItemType,
                    ["SyncMethod"] = "API"
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing work item JSON");
            throw;
        }
    }

    private static string? GetFieldValue(JsonElement fields, string fieldName)
    {
        if (fields.TryGetProperty(fieldName, out var fieldValue))
        {
            return fieldValue.GetString();
        }
        return null;
    }

    private static bool IsStandardField(string fieldName)
    {
        var standardFields = new[]
        {
            "System.Id", "System.Title", "System.WorkItemType", "System.State", "System.AssignedTo",
            "System.Description", "System.CreatedDate", "System.ChangedDate", "System.CreatedBy",
            "System.ChangedBy", "System.Tags", "System.AreaPath", "System.IterationPath",
            "Microsoft.VSTS.Common.AcceptanceCriteria", "Microsoft.VSTS.Common.Priority",
            "Microsoft.VSTS.Common.Severity", "Microsoft.VSTS.Scheduling.StoryPoints"
        };
        
        return standardFields.Contains(fieldName);
    }

    private static void UpdateWorkItemProperties(AzureDevOpsWorkItemEntity existing, AzureDevOpsWorkItemEntity updated)
    {
        existing.Title = updated.Title;
        existing.WorkItemType = updated.WorkItemType;
        existing.State = updated.State;
        existing.AssignedTo = updated.AssignedTo;
        existing.Description = updated.Description;
        existing.AcceptanceCriteria = updated.AcceptanceCriteria;
        existing.ChangedDate = updated.ChangedDate;
        existing.ChangedBy = updated.ChangedBy;
        existing.Tags = updated.Tags;
        existing.Priority = updated.Priority;
        existing.Severity = updated.Severity;
        existing.AreaPath = updated.AreaPath;
        existing.IterationPath = updated.IterationPath;
        existing.StoryPoints = updated.StoryPoints;
        existing.Url = updated.Url;
        existing.AdditionalFields = updated.AdditionalFields;
        existing.SyncedAt = DateTime.UtcNow;
        existing.IsDeleted = false;
    }

    private async Task SyncUpdatedProjectsAsync(AzureDevOpsSyncSession session, DateTime lastSyncTime, CancellationToken cancellationToken)
    {
        // For incremental sync, we'll refresh all projects since Azure DevOps doesn't provide
        // a direct way to query projects by last modified date
        session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Checking for project updates");
        await SyncAllProjectsAsync(session, cancellationToken);
    }

    private async Task SyncUpdatedWorkItemsAsync(string projectId, AzureDevOpsSyncSession session, DateTime lastSyncTime, CancellationToken cancellationToken)
    {
        try
        {
            // Query work items that have been changed since the last sync
            var wiqlQuery = new
            {
                query = $"SELECT [System.Id] FROM WorkItems WHERE [System.TeamProject] = @project AND [System.ChangedDate] >= '{lastSyncTime:yyyy-MM-ddTHH:mm:ssZ}' ORDER BY [System.ChangedDate] DESC"
            };

            var wiqlUrl = $"{_organizationUrl}/{projectId}/_apis/wit/wiql?api-version=7.0";
            var wiqlContent = new StringContent(JsonSerializer.Serialize(wiqlQuery), Encoding.UTF8, "application/json");
            var wiqlResponse = await _httpClient.PostAsync(wiqlUrl, wiqlContent, cancellationToken);

            if (wiqlResponse.IsSuccessStatusCode)
            {
                var wiqlResult = await wiqlResponse.Content.ReadAsStringAsync(cancellationToken);
                var wiqlJson = JsonSerializer.Deserialize<JsonElement>(wiqlResult);

                if (wiqlJson.TryGetProperty("workItems", out var workItemsArray))
                {
                    var workItemIds = new List<int>();
                    foreach (var workItem in workItemsArray.EnumerateArray())
                    {
                        if (workItem.TryGetProperty("id", out var idProp))
                        {
                            workItemIds.Add(idProp.GetInt32());
                        }
                    }

                    if (workItemIds.Any())
                    {
                        session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Found {workItemIds.Count} updated work items in project {projectId}");
                        
                        // Fetch detailed work item data in batches
                        const int batchSize = 200;
                        for (int i = 0; i < workItemIds.Count; i += batchSize)
                        {
                            var batch = workItemIds.Skip(i).Take(batchSize);
                            await SyncWorkItemBatchAsync(projectId, batch.ToList(), session, cancellationToken);
                        }
                    }
                    else
                    {
                        session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] No updated work items found in project {projectId}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error syncing updated work items for project {ProjectId}", projectId);
            session.ProcessingLog.Add($"[{DateTime.UtcNow:HH:mm:ss}] Error syncing updated work items for project {projectId}: {ex.Message}");
        }
    }

    private async Task<AzureDevOpsProject?> SyncSingleProjectAsync(string projectId, AzureDevOpsSyncSession session, CancellationToken cancellationToken)
    {
        try
        {
            var url = $"{_organizationUrl}/_apis/projects/{projectId}?api-version=7.0";
            var response = await _httpClient.GetAsync(url, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                var projectJson = JsonSerializer.Deserialize<JsonElement>(content);
                
                var project = await ParseAndSaveProjectAsync(projectJson, session, cancellationToken);
                session.SuccessfulItems++;
                session.ProcessedItems++;
                session.TotalItems++;
                
                return project;
            }
            else
            {
                throw new HttpRequestException($"Failed to fetch project {projectId}: {response.StatusCode} - {response.ReasonPhrase}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error syncing single project {ProjectId}", projectId);
            session.FailedItems++;
            session.ProcessedItems++;
            session.TotalItems++;
            throw;
        }
    }

    private AzureDevOpsSyncSession CreateSyncSession(string syncType)
    {
        return new AzureDevOpsSyncSession
        {
            Id = Guid.NewGuid().ToString(),
            StartTime = DateTime.UtcNow,
            SyncType = syncType,
            Status = "Running",
            TotalItems = 0,
            ProcessedItems = 0,
            SuccessfulItems = 0,
            FailedItems = 0,
            Configuration = new Dictionary<string, object>
            {
                ["OrganizationName"] = _organizationName,
                ["OrganizationUrl"] = _organizationUrl,
                ["SyncTimestamp"] = DateTime.UtcNow
            },
            ProcessingLog = new List<string>
            {
                $"[{DateTime.UtcNow:HH:mm:ss}] Starting {syncType} sync for organization: {_organizationName}"
            }
        };
    }

    private async Task SaveSyncSessionAsync(AzureDevOpsSyncSession session)
    {
        var existingSession = await _dbContext.AzureDevOpsSyncSessions
            .FirstOrDefaultAsync(s => s.Id == session.Id);

        if (existingSession != null)
        {
            // Update existing session
            existingSession.EndTime = session.EndTime;
            existingSession.Status = session.Status;
            existingSession.TotalItems = session.TotalItems;
            existingSession.ProcessedItems = session.ProcessedItems;
            existingSession.SuccessfulItems = session.SuccessfulItems;
            existingSession.FailedItems = session.FailedItems;
            existingSession.ErrorMessage = session.ErrorMessage;
            existingSession.ProcessingLog = session.ProcessingLog;
            
            _dbContext.AzureDevOpsSyncSessions.Update(existingSession);
        }
        else
        {
            await _dbContext.AzureDevOpsSyncSessions.AddAsync(session);
        }

        await _dbContext.SaveChangesAsync();
    }
}