using DeliveryAutomationPlatform.Core.Models.Requirements;
using DeliveryAutomationPlatform.Core.Repositories;

namespace DeliveryAutomationPlatform.Core.Services.Requirements;

/// <summary>
/// Enhanced domain service for advanced requirement quality analysis
/// Implements sophisticated algorithms for analyzing requirement quality
/// </summary>
public interface IAdvancedRequirementsAnalyzer
{
    /// <summary>
    /// Performs comprehensive analysis of a single requirement
    /// </summary>
    Task<RequirementAnalysisResult> AnalyzeRequirementAsync(
        Requirement requirement, 
        AnalysisConfiguration? configuration = null);
    
    /// <summary>
    /// Performs batch analysis of multiple requirements
    /// </summary>
    Task<RequirementAnalysisSession> AnalyzeRequirementsBatchAsync(
        IEnumerable<string> requirementIds, 
        string projectId,
        string initiatedBy,
        AnalysisConfiguration? configuration = null);
    
    /// <summary>
    /// Analyzes business value of a requirement
    /// </summary>
    Task<QualityMetrics> AnalyzeBusinessValueAsync(Requirement requirement);
    
    /// <summary>
    /// Analyzes clarity and readability of requirement text
    /// </summary>
    Task<QualityMetrics> AnalyzeClarityAsync(Requirement requirement);
    
    /// <summary>
    /// Analyzes testability based on acceptance criteria
    /// </summary>
    Task<QualityMetrics> AnalyzeTestabilityAsync(Requirement requirement);
    
    /// <summary>
    /// Analyzes dependency quality within requirement and across related requirements
    /// </summary>
    Task<QualityMetrics> AnalyzeDependencyQualityAsync(Requirement requirement, IEnumerable<Requirement>? relatedRequirements = null);
    
    /// <summary>
    /// Analyzes traceability connections
    /// </summary>
    Task<QualityMetrics> AnalyzeTraceabilityAsync(Requirement requirement);
    
    /// <summary>
    /// Performs dependency analysis
    /// </summary>
    Task<DependencyAnalysis> AnalyzeDependenciesAsync(Requirement requirement);
    
    /// <summary>
    /// Identifies quality issues in a requirement
    /// </summary>
    Task<IEnumerable<QualityIssue>> IdentifyQualityIssuesAsync(Requirement requirement);
    
    /// <summary>
    /// Generates actionable recommendations
    /// </summary>
    Task<IEnumerable<string>> GenerateRecommendationsAsync(Requirement requirement, QualityMetrics metrics);
    
    /// <summary>
    /// Calculates overall quality score using weighted metrics
    /// </summary>
    Task<double> CalculateOverallQualityScoreAsync(QualityMetrics metrics, AnalysisConfiguration? configuration = null);
    
    /// <summary>
    /// Validates acceptance criteria using Gherkin syntax rules
    /// </summary>
    Task<bool> ValidateAcceptanceCriteriaAsync(IEnumerable<AcceptanceCriterion> criteria);
    
    /// <summary>
    /// Analyzes requirement readiness for development
    /// </summary>
    Task<bool> IsRequirementReadyForDevelopmentAsync(Requirement requirement, double qualityThreshold = 75.0);
}

/// <summary>
/// Domain service for managing requirement analysis workflows
/// </summary>
public interface IRequirementAnalysisWorkflowService
{
    /// <summary>
    /// Starts a new analysis workflow
    /// </summary>
    Task<string> StartAnalysisWorkflowAsync(
        IEnumerable<string> requirementIds,
        string projectId,
        string initiatedBy,
        AnalysisConfiguration configuration);
    
    /// <summary>
    /// Monitors and updates workflow progress
    /// </summary>
    Task UpdateWorkflowProgressAsync(string workflowId, AnalysisSessionStatus status, string? errorMessage = null);
    
    /// <summary>
    /// Completes analysis workflow with summary
    /// </summary>
    Task CompleteWorkflowAsync(string workflowId, AnalysisSessionSummary summary);
    
    /// <summary>
    /// Cancels running workflow
    /// </summary>
    Task CancelWorkflowAsync(string workflowId, string reason);
    
    /// <summary>
    /// Gets workflow status and progress
    /// </summary>
    Task<RequirementAnalysisSession?> GetWorkflowStatusAsync(string workflowId);
    
    /// <summary>
    /// Processes analysis results and updates requirements
    /// </summary>
    Task ProcessAnalysisResultsAsync(RequirementAnalysisResult analysisResult);
}

/// <summary>
/// Domain service for requirement quality validation and rules engine
/// </summary>
public interface IRequirementQualityValidationService
{
    /// <summary>
    /// Validates requirement against quality rules
    /// </summary>
    Task<ValidationResult> ValidateRequirementAsync(Requirement requirement);
    
    /// <summary>
    /// Validates acceptance criteria format and completeness
    /// </summary>
    Task<ValidationResult> ValidateAcceptanceCriteriaAsync(IEnumerable<AcceptanceCriterion> criteria);
    
    /// <summary>
    /// Validates business rules for conflicts and completeness
    /// </summary>
    Task<ValidationResult> ValidateBusinessRulesAsync(IEnumerable<BusinessRule> businessRules);
    
    /// <summary>
    /// Validates requirement dependencies for circular references
    /// </summary>
    Task<ValidationResult> ValidateDependenciesAsync(IEnumerable<RequirementDependency> dependencies);
    
    /// <summary>
    /// Checks if requirement meets minimum quality standards
    /// </summary>
    Task<bool> MeetsQualityStandardsAsync(Requirement requirement, double threshold = 75.0);
    
    /// <summary>
    /// Suggests improvements for failing validations
    /// </summary>
    Task<IEnumerable<string>> GetImprovementSuggestionsAsync(ValidationResult validationResult);
    
    /// <summary>
    /// Gets quality thresholds for a specific project type
    /// </summary>
    Task<QualityThresholds?> GetQualityThresholdsAsync(string projectType);
}

/// <summary>
/// Domain service for requirement metrics and reporting
/// </summary>
public interface IRequirementMetricsService
{
    /// <summary>
    /// Calculates project-level quality metrics
    /// </summary>
    Task<ProjectQualityMetrics> CalculateProjectMetricsAsync(string projectId);
    
    /// <summary>
    /// Generates quality trend analysis
    /// </summary>
    Task<QualityTrendAnalysis> GetQualityTrendsAsync(string projectId, DateTime fromDate, DateTime toDate);
    
    /// <summary>
    /// Generates quality trend analysis with grouping
    /// </summary>
    Task<QualityTrendAnalysis> GetQualityTrendsAsync(string projectId, DateTime startDate, DateTime endDate, string groupBy);
    
    /// <summary>
    /// Calculates quality improvement recommendations at project level
    /// </summary>
    Task<IEnumerable<string>> GetProjectQualityRecommendationsAsync(string projectId);
    
    /// <summary>
    /// Gets quality benchmarks and comparisons
    /// </summary>
    Task<QualityBenchmark> GetQualityBenchmarkAsync(string projectId);
    
    /// <summary>
    /// Generates quality dashboard data
    /// </summary>
    Task<QualityDashboardData> GetQualityDashboardDataAsync(string projectId);
}

/// <summary>
/// Supporting types for validation results
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; init; }
    public List<ValidationError> Errors { get; init; } = new();
    public List<ValidationWarning> Warnings { get; init; } = new();
    public string? Summary { get; init; }
}

public class ValidationError
{
    public string Code { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string Property { get; init; } = string.Empty;
    public ValidationSeverity Severity { get; init; } = ValidationSeverity.Error;
}

public class ValidationWarning
{
    public string Code { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string Property { get; init; } = string.Empty;
    public string Suggestion { get; init; } = string.Empty;
}

public enum ValidationSeverity
{
    Error,
    Warning,
    Info
}

/// <summary>
/// Supporting types for metrics and reporting
/// </summary>
public class ProjectQualityMetrics
{
    public string ProjectId { get; init; } = string.Empty;
    public int TotalRequirements { get; init; }
    public double AverageQualityScore { get; init; }
    public int RequirementsAboveThreshold { get; init; }
    public int RequirementsBelowThreshold { get; init; }
    public Dictionary<RequirementStatus, int> StatusDistribution { get; init; } = new();
    public Dictionary<QualityIssueType, int> IssueTypeDistribution { get; init; } = new();
    public DateTime CalculatedAt { get; init; } = DateTime.UtcNow;
}

public class QualityTrendAnalysis
{
    public string ProjectId { get; init; } = string.Empty;
    public DateTime FromDate { get; init; }
    public DateTime ToDate { get; init; }
    public List<QualityTrendPoint> TrendPoints { get; init; } = new();
    public double QualityImprovement { get; init; }
    public TrendDirection Direction { get; init; }
}

public class QualityTrendPoint
{
    public DateTime Date { get; init; }
    public double AverageQualityScore { get; init; }
    public int RequirementsAnalyzed { get; init; }
    public int IssuesFound { get; init; }
}

public enum TrendDirection
{
    Improving,
    Declining,
    Stable
}

public class QualityBenchmark
{
    public string ProjectId { get; init; } = string.Empty;
    public double CurrentScore { get; init; }
    public double IndustryAverage { get; init; }
    public double OrganizationAverage { get; init; }
    public BenchmarkRating Rating { get; init; }
    public Dictionary<string, double> CategoryComparisons { get; init; } = new();
}

public enum BenchmarkRating
{
    Excellent,
    Good,
    Average,
    BelowAverage,
    Poor
}

public class QualityDashboardData
{
    public ProjectQualityMetrics ProjectMetrics { get; init; } = new();
    public QualityTrendAnalysis RecentTrends { get; init; } = new();
    public List<RequirementAnalysisResult> RecentAnalyses { get; init; } = new();
    public List<QualityIssue> TopIssues { get; init; } = new();
    public List<string> RecommendedActions { get; init; } = new();
    public DateTime LastUpdated { get; init; } = DateTime.UtcNow;
}