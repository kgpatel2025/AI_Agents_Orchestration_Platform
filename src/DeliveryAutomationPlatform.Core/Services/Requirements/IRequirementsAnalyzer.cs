using DeliveryAutomationPlatform.Core.Models.Requirements;

namespace DeliveryAutomationPlatform.Core.Services.Requirements;

// Azure DevOps models for project and work item listing
public class AzureDevOpsProject
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

public class AzureDevOpsWorkItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string WorkItemType { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string AssignedTo { get; set; } = string.Empty;
    public DateTime? CreatedDate { get; set; }
    public string Url { get; set; } = string.Empty;
}

public interface IRequirementsAnalyzer
{
    Task<RequirementAnalysisResult> AnalyzeAsync(RequirementAnalysisRequest request);
    Task<List<string>> GenerateRecommendationsAsync(ExtractedContent content, CategoryScores scores);
    Task<double> CalculateOverallScoreAsync(CategoryScores categoryScores);
}

public interface IDocumentProcessor
{
    Task<ExtractedContent> ProcessDocumentAsync(byte[] documentContent, string documentType);
    Task<bool> SupportedDocumentTypeAsync(string documentType);
}

public interface IConfluenceService
{
    Task<ExtractedContent> ExtractPageContentAsync(string pageId);
    Task<bool> IsConnectedAsync();
}