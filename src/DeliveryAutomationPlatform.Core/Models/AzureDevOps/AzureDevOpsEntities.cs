namespace DeliveryAutomationPlatform.Core.Models.AzureDevOps;

/// <summary>
/// Azure DevOps project entity for local storage
/// </summary>
public class AzureDevOpsProject
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Visibility { get; set; } = string.Empty;
    public DateTime LastUpdated { get; set; }
    public DateTime SyncedAt { get; set; }
    
    // Navigation properties
    public ICollection<AzureDevOpsWorkItem> WorkItems { get; set; } = new List<AzureDevOpsWorkItem>();
}

/// <summary>
/// Azure DevOps work item entity for local storage
/// </summary>
public class AzureDevOpsWorkItem
{
    public int Id { get; set; }
    public string ProjectId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string WorkItemType { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string AssignedTo { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string AcceptanceCriteria { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public DateTime ChangedDate { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public string ChangedBy { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Tags { get; set; } = string.Empty;
    public int? StoryPoints { get; set; }
    public string Priority { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string AreaPath { get; set; } = string.Empty;
    public string IterationPath { get; set; } = string.Empty;
    public DateTime SyncedAt { get; set; }
    public bool IsDeleted { get; set; }
    
    // JSON field for storing all other fields from Azure DevOps
    public Dictionary<string, object> AdditionalFields { get; set; } = new();
    
    // Navigation properties
    public AzureDevOpsProject Project { get; set; } = null!;
}

/// <summary>
/// Sync metadata for tracking synchronization status
/// </summary>
public class AzureDevOpsSyncMetadata
{
    public string Id { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty; // "Projects" or "WorkItems"
    public string EntityId { get; set; } = string.Empty;   // Project ID or Work Item ID
    public DateTime LastSyncTime { get; set; }
    public DateTime LastModifiedTime { get; set; }
    public string SyncStatus { get; set; } = string.Empty; // "Success", "Failed", "Pending"
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; }
    public Dictionary<string, object> SyncConfiguration { get; set; } = new();
}

/// <summary>
/// Sync session for tracking batch synchronization operations
/// </summary>
public class AzureDevOpsSyncSession
{
    public string Id { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public string SyncType { get; set; } = string.Empty; // "Initial", "Incremental", "Manual"
    public string Status { get; set; } = string.Empty;   // "Running", "Completed", "Failed"
    public int TotalItems { get; set; }
    public int ProcessedItems { get; set; }
    public int SuccessfulItems { get; set; }
    public int FailedItems { get; set; }
    public string? ErrorMessage { get; set; }
    public Dictionary<string, object> Configuration { get; set; } = new();
    public List<string> ProcessingLog { get; set; } = new();
}