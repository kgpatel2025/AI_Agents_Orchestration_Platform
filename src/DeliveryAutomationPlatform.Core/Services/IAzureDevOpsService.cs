using DeliveryAutomationPlatform.Core.Models.Requirements;

namespace DeliveryAutomationPlatform.Core.Services;

/// <summary>
/// Azure DevOps service interface for work item management
/// </summary>
public interface IAzureDevOpsService : IDisposable
{
    /// <summary>
    /// Create a new work item from a requirement
    /// </summary>
    Task<string> CreateWorkItemAsync(Requirement requirement, string projectName, string workItemType = "User Story");

    /// <summary>
    /// Update an existing work item with requirement changes
    /// </summary>
    Task UpdateWorkItemAsync(string workItemId, Requirement requirement);

    /// <summary>
    /// Get a work item by ID
    /// </summary>
    Task<AzureDevOpsWorkItem?> GetWorkItemAsync(string workItemId);

    /// <summary>
    /// Get work items by project
    /// </summary>
    Task<IEnumerable<AzureDevOpsWorkItem>> GetWorkItemsByProjectAsync(string projectName, string workItemType = "User Story");

    /// <summary>
    /// Add a comment to a work item
    /// </summary>
    Task AddWorkItemCommentAsync(string workItemId, string comment);

    /// <summary>
    /// Sync analysis results to work item
    /// </summary>
    Task SyncWorkItemUpdatesAsync(string workItemId, RequirementAnalysisResult analysisResult);

    /// <summary>
    /// Get available project names
    /// </summary>
    Task<IEnumerable<string>> GetProjectNamesAsync();

    /// <summary>
    /// Create a link between work items
    /// </summary>
    Task CreateWorkItemLinkAsync(string sourceWorkItemId, string targetWorkItemId, string linkType = "System.LinkTypes.Related");

    /// <summary>
    /// Validate Azure DevOps connection
    /// </summary>
    Task<bool> ValidateConnectionAsync();
}

/// <summary>
/// Document processing service interface
/// </summary>
public interface IDocumentProcessingService
{
    /// <summary>
    /// Extract requirements from plain text
    /// </summary>
    Task<IEnumerable<Requirement>> ExtractRequirementsFromTextAsync(string content, string projectId, string source);

    /// <summary>
    /// Extract requirements from PDF content
    /// </summary>
    Task<IEnumerable<Requirement>> ExtractRequirementsFromPdfAsync(byte[] pdfContent, string projectId, string fileName);

    /// <summary>
    /// Extract requirements from Word document
    /// </summary>
    Task<IEnumerable<Requirement>> ExtractRequirementsFromWordAsync(byte[] wordContent, string projectId, string fileName);

    /// <summary>
    /// Extract requirements from Markdown content
    /// </summary>
    Task<IEnumerable<Requirement>> ExtractRequirementsFromMarkdownAsync(string markdownContent, string projectId, string fileName);

    /// <summary>
    /// Validate file format support
    /// </summary>
    Task<bool> ValidateFileFormatAsync(string fileName, byte[] content);

    /// <summary>
    /// Analyze document structure and quality
    /// </summary>
    Task<DocumentAnalysisResult> AnalyzeDocumentStructureAsync(string content, string fileName);
}

/// <summary>
/// Azure DevOps work item representation
/// </summary>
public class AzureDevOpsWorkItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string WorkItemType { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string AssignedTo { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public string Url { get; set; } = string.Empty;
    public Dictionary<string, object> Fields { get; set; } = new();
}

/// <summary>
/// Document analysis result
/// </summary>
public class DocumentAnalysisResult
{
    public string FileName { get; set; } = string.Empty;
    public DateTime AnalyzedAt { get; set; }
    public int TotalSections { get; set; }
    public int PotentialRequirements { get; set; }
    public bool HasAcceptanceCriteria { get; set; }
    public bool HasBusinessRules { get; set; }
    public double StructureScore { get; set; }
    public List<string> RecommendedImprovements { get; set; } = new();
}