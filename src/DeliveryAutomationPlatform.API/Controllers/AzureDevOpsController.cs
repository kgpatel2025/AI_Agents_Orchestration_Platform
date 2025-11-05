using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DeliveryAutomationPlatform.Core.Services;
using DeliveryAutomationPlatform.Infrastructure.Data;

namespace DeliveryAutomationPlatform.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AzureDevOpsController : ControllerBase
{
    private readonly IAzureDevOpsService _azureDevOpsService;
    private readonly IAzureDevOpsSyncService _syncService;
    private readonly DeliveryAutomationDbContext _dbContext;
    private readonly ILogger<AzureDevOpsController> _logger;

    public AzureDevOpsController(
        IAzureDevOpsService azureDevOpsService,
        IAzureDevOpsSyncService syncService,
        DeliveryAutomationDbContext dbContext,
        ILogger<AzureDevOpsController> logger)
    {
        _azureDevOpsService = azureDevOpsService;
        _syncService = syncService;
        _dbContext = dbContext;
        _logger = logger;
    }

    /// <summary>
    /// Test Azure DevOps connection
    /// </summary>
    /// <returns>Connection status</returns>
    [HttpGet("connection/test")]
    public async Task<IActionResult> TestConnection()
    {
        try
        {
            var isConnected = await _azureDevOpsService.ValidateConnectionAsync();
            return Ok(new { isConnected, message = isConnected ? "Connected successfully" : "Connection failed" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to test Azure DevOps connection");
            return StatusCode(500, new { error = "Failed to test connection", details = ex.Message });
        }
    }

    /// <summary>
    /// Get all available projects from local database (synced from Azure DevOps)
    /// </summary>
    /// <returns>List of projects</returns>
    [HttpGet("projects")]
    public async Task<IActionResult> GetProjects()
    {
        try
        {
            // Check if we have synced data in the database
            var projectsFromDb = await _dbContext.AzureDevOpsProjects
                .Where(p => !string.IsNullOrEmpty(p.Name))
                .OrderBy(p => p.Name)
                .Select(p => new 
                { 
                    id = p.Id,
                    name = p.Name, 
                    description = p.Description,
                    state = p.State,
                    visibility = p.Visibility,
                    url = p.Url,
                    lastUpdated = p.LastUpdated,
                    syncedAt = p.SyncedAt
                })
                .ToListAsync();

            if (projectsFromDb.Any())
            {
                _logger.LogInformation("Retrieved {Count} projects from local database", projectsFromDb.Count);
                return Ok(new { 
                    projects = projectsFromDb, 
                    count = projectsFromDb.Count,
                    source = "database",
                    lastSync = projectsFromDb.Max(p => p.syncedAt)
                });
            }

            // If no data in database, check if we need to perform initial sync
            var hasInitialSync = await _syncService.HasPerformedInitialSyncAsync();
            if (!hasInitialSync)
            {
                _logger.LogWarning("No projects found in database and no initial sync performed. Suggesting initial sync.");
                return Ok(new { 
                    projects = new List<object>(), 
                    count = 0,
                    source = "database",
                    message = "No projects found. Please perform initial sync from Azure DevOps.",
                    suggestion = "POST /api/azuredevops/sync/initial to perform initial sync"
                });
            }

            // If initial sync was performed but no data, return empty result
            return Ok(new { 
                projects = new List<object>(), 
                count = 0,
                source = "database",
                message = "No projects found in database"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve projects from database");
            return StatusCode(500, new { error = "Failed to retrieve projects", details = ex.Message });
        }
    }

    /// <summary>
    /// Get work items from a specific project (from local database)
    /// </summary>
    /// <param name="projectName">Name of the project</param>
    /// <param name="workItemType">Optional work item type filter</param>
    /// <returns>List of work items</returns>
    [HttpGet("projects/{projectName}/workitems")]
    public async Task<IActionResult> GetWorkItems(string projectName, [FromQuery] string? workItemType = null)
    {
        try
        {
            // First find the project by name
            var project = await _dbContext.AzureDevOpsProjects
                .FirstOrDefaultAsync(p => p.Name == projectName);
                
            if (project == null)
            {
                return NotFound(new { error = $"Project '{projectName}' not found. Please ensure the project has been synced." });
            }

            // Query work items from database
            var workItemsQuery = _dbContext.AzureDevOpsWorkItems
                .Where(wi => wi.ProjectId == project.Id && !wi.IsDeleted);

            if (!string.IsNullOrEmpty(workItemType))
            {
                workItemsQuery = workItemsQuery.Where(wi => wi.WorkItemType == workItemType);
            }

            var workItems = await workItemsQuery
                .OrderByDescending(wi => wi.ChangedDate)
                .Select(wi => new 
                {
                    id = wi.Id,
                    title = wi.Title,
                    workItemType = wi.WorkItemType,
                    state = wi.State,
                    assignedTo = wi.AssignedTo,
                    description = wi.Description,
                    acceptanceCriteria = wi.AcceptanceCriteria,
                    createdDate = wi.CreatedDate,
                    changedDate = wi.ChangedDate,
                    createdBy = wi.CreatedBy,
                    changedBy = wi.ChangedBy,
                    url = wi.Url,
                    tags = wi.Tags,
                    storyPoints = wi.StoryPoints,
                    priority = wi.Priority,
                    severity = wi.Severity,
                    areaPath = wi.AreaPath,
                    iterationPath = wi.IterationPath,
                    syncedAt = wi.SyncedAt
                })
                .ToListAsync();

            return Ok(new { 
                workItems, 
                count = workItems.Count, 
                projectName,
                projectId = project.Id,
                workItemType,
                source = "database",
                lastSync = workItems.Any() ? workItems.Max(wi => wi.syncedAt) : (DateTime?)null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve work items from project {ProjectName}", projectName);
            return StatusCode(500, new { error = $"Failed to retrieve work items from project {projectName}", details = ex.Message });
        }
    }

    /// <summary>
    /// Extract content from a specific work item (from local database)
    /// </summary>
    /// <param name="projectName">Name of the project</param>
    /// <param name="workItemId">ID of the work item</param>
    /// <returns>Extracted content</returns>
    [HttpGet("projects/{projectName}/workitems/{workItemId}")]
    public async Task<IActionResult> GetWorkItemContent(string projectName, string workItemId)
    {
        try
        {
            // First find the project by name
            var project = await _dbContext.AzureDevOpsProjects
                .FirstOrDefaultAsync(p => p.Name == projectName);
                
            if (project == null)
            {
                return NotFound(new { error = $"Project '{projectName}' not found" });
            }

            if (!int.TryParse(workItemId, out var workItemIdInt))
            {
                return BadRequest(new { error = "Invalid work item ID format" });
            }

            var workItem = await _dbContext.AzureDevOpsWorkItems
                .FirstOrDefaultAsync(wi => wi.Id == workItemIdInt && wi.ProjectId == project.Id && !wi.IsDeleted);
                
            if (workItem == null)
            {
                return NotFound(new { error = $"Work item {workItemId} not found in project {projectName}" });
            }

            return Ok(new 
            {
                id = workItem.Id,
                title = workItem.Title,
                workItemType = workItem.WorkItemType,
                state = workItem.State,
                assignedTo = workItem.AssignedTo,
                description = workItem.Description,
                acceptanceCriteria = workItem.AcceptanceCriteria,
                createdDate = workItem.CreatedDate,
                changedDate = workItem.ChangedDate,
                createdBy = workItem.CreatedBy,
                changedBy = workItem.ChangedBy,
                url = workItem.Url,
                tags = workItem.Tags,
                storyPoints = workItem.StoryPoints,
                priority = workItem.Priority,
                severity = workItem.Severity,
                areaPath = workItem.AreaPath,
                iterationPath = workItem.IterationPath,
                additionalFields = workItem.AdditionalFields,
                projectName,
                projectId = project.Id,
                source = "database",
                syncedAt = workItem.SyncedAt
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to extract content from work item {WorkItemId} in project {ProjectName}", workItemId, projectName);
            return StatusCode(500, new { error = $"Failed to extract work item {workItemId} content", details = ex.Message });
        }
    }

    /// <summary>
    /// Get work item types supported by the platform
    /// </summary>
    /// <returns>List of supported work item types</returns>
    [HttpGet("supported-work-item-types")]
    public IActionResult GetSupportedWorkItemTypes()
    {
        try
        {
            // Get from configuration - for now return the standard types
            var supportedTypes = new[] { "User Story", "Bug", "Feature", "Epic", "Task" };
            return Ok(new { supportedTypes });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get supported work item types");
            return StatusCode(500, new { error = "Failed to get supported work item types", details = ex.Message });
        }
    }

    /// <summary>
    /// Get organization information
    /// </summary>
    /// <returns>Organization details</returns>
    [HttpGet("organization")]
    public IActionResult GetOrganization()
    {
        try
        {
            // This would typically get from configuration
            return Ok(new { 
                organizationName = "softuravault", 
                url = "https://dev.azure.com/softuravault",
                readOnlyMode = true,
                description = "Connected to Azure DevOps organization for requirements analysis"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get organization information");
            return StatusCode(500, new { error = "Failed to get organization information", details = ex.Message });
        }
    }

    #region Sync Endpoints

    /// <summary>
    /// Perform initial sync from Azure DevOps to local database
    /// </summary>
    /// <returns>Sync session details</returns>
    [HttpPost("sync/initial")]
    public async Task<IActionResult> PerformInitialSync()
    {
        try
        {
            _logger.LogInformation("Starting initial Azure DevOps sync via API request");
            var syncSession = await _syncService.PerformInitialSyncAsync();
            
            return Ok(new 
            { 
                sessionId = syncSession.Id,
                status = syncSession.Status,
                startTime = syncSession.StartTime,
                endTime = syncSession.EndTime,
                totalItems = syncSession.TotalItems,
                processedItems = syncSession.ProcessedItems,
                successfulItems = syncSession.SuccessfulItems,
                failedItems = syncSession.FailedItems,
                errorMessage = syncSession.ErrorMessage,
                processingLog = syncSession.ProcessingLog.TakeLast(10) // Show last 10 log entries
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to perform initial sync");
            return StatusCode(500, new { error = "Failed to perform initial sync", details = ex.Message });
        }
    }

    /// <summary>
    /// Perform incremental sync from Azure DevOps to local database
    /// </summary>
    /// <returns>Sync session details</returns>
    [HttpPost("sync/incremental")]
    public async Task<IActionResult> PerformIncrementalSync()
    {
        try
        {
            _logger.LogInformation("Starting incremental Azure DevOps sync via API request");
            var syncSession = await _syncService.PerformIncrementalSyncAsync();
            
            return Ok(new 
            { 
                sessionId = syncSession.Id,
                status = syncSession.Status,
                startTime = syncSession.StartTime,
                endTime = syncSession.EndTime,
                totalItems = syncSession.TotalItems,
                processedItems = syncSession.ProcessedItems,
                successfulItems = syncSession.SuccessfulItems,
                failedItems = syncSession.FailedItems,
                errorMessage = syncSession.ErrorMessage,
                processingLog = syncSession.ProcessingLog.TakeLast(10) // Show last 10 log entries
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to perform incremental sync");
            return StatusCode(500, new { error = "Failed to perform incremental sync", details = ex.Message });
        }
    }

    /// <summary>
    /// Sync a specific project from Azure DevOps
    /// </summary>
    /// <param name="projectId">Azure DevOps project ID</param>
    /// <returns>Sync session details</returns>
    [HttpPost("sync/project/{projectId}")]
    public async Task<IActionResult> SyncProject(string projectId)
    {
        try
        {
            _logger.LogInformation("Starting project sync for {ProjectId} via API request", projectId);
            var syncSession = await _syncService.SyncProjectAsync(projectId);
            
            return Ok(new 
            { 
                sessionId = syncSession.Id,
                projectId,
                status = syncSession.Status,
                startTime = syncSession.StartTime,
                endTime = syncSession.EndTime,
                totalItems = syncSession.TotalItems,
                processedItems = syncSession.ProcessedItems,
                successfulItems = syncSession.SuccessfulItems,
                failedItems = syncSession.FailedItems,
                errorMessage = syncSession.ErrorMessage,
                processingLog = syncSession.ProcessingLog.TakeLast(10) // Show last 10 log entries
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to sync project {ProjectId}", projectId);
            return StatusCode(500, new { error = $"Failed to sync project {projectId}", details = ex.Message });
        }
    }

    /// <summary>
    /// Get sync status and history
    /// </summary>
    /// <param name="limit">Maximum number of sync sessions to return</param>
    /// <returns>Sync history</returns>
    [HttpGet("sync/status")]
    public async Task<IActionResult> GetSyncStatus([FromQuery] int limit = 10)
    {
        try
        {
            var lastSync = await _syncService.GetLastSyncStatusAsync();
            var syncHistory = await _syncService.GetSyncHistoryAsync(limit: limit);
            var hasInitialSync = await _syncService.HasPerformedInitialSyncAsync();
            
            return Ok(new 
            { 
                hasPerformedInitialSync = hasInitialSync,
                lastSync = lastSync != null ? new 
                {
                    sessionId = lastSync.Id,
                    syncType = lastSync.SyncType,
                    status = lastSync.Status,
                    startTime = lastSync.StartTime,
                    endTime = lastSync.EndTime,
                    totalItems = lastSync.TotalItems,
                    successfulItems = lastSync.SuccessfulItems,
                    failedItems = lastSync.FailedItems,
                    errorMessage = lastSync.ErrorMessage
                } : null,
                recentSessions = syncHistory.Select(s => new 
                {
                    sessionId = s.Id,
                    syncType = s.SyncType,
                    status = s.Status,
                    startTime = s.StartTime,
                    endTime = s.EndTime,
                    totalItems = s.TotalItems,
                    successfulItems = s.SuccessfulItems,
                    failedItems = s.FailedItems
                }).ToList()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get sync status");
            return StatusCode(500, new { error = "Failed to get sync status", details = ex.Message });
        }
    }

    /// <summary>
    /// Get detailed sync session information
    /// </summary>
    /// <param name="sessionId">Sync session ID</param>
    /// <returns>Detailed sync session</returns>
    [HttpGet("sync/sessions/{sessionId}")]
    public async Task<IActionResult> GetSyncSession(string sessionId)
    {
        try
        {
            var session = await _dbContext.AzureDevOpsSyncSessions
                .FirstOrDefaultAsync(s => s.Id == sessionId);
                
            if (session == null)
            {
                return NotFound(new { error = $"Sync session {sessionId} not found" });
            }
            
            return Ok(new 
            { 
                sessionId = session.Id,
                syncType = session.SyncType,
                status = session.Status,
                startTime = session.StartTime,
                endTime = session.EndTime,
                totalItems = session.TotalItems,
                processedItems = session.ProcessedItems,
                successfulItems = session.SuccessfulItems,
                failedItems = session.FailedItems,
                errorMessage = session.ErrorMessage,
                configuration = session.Configuration,
                processingLog = session.ProcessingLog
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get sync session {SessionId}", sessionId);
            return StatusCode(500, new { error = $"Failed to get sync session {sessionId}", details = ex.Message });
        }
    }

    #endregion
}