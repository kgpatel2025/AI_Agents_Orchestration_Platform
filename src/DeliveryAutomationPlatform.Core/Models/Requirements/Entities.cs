using System.ComponentModel.DataAnnotations;

namespace DeliveryAutomationPlatform.Core.Models.Requirements;

/// <summary>
/// Core domain entity representing a requirement in the system
/// </summary>
public class Requirement
{
    public string Id { get; init; } = Guid.NewGuid().ToString();
    public string ProjectId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public RequirementType Type { get; set; } = RequirementType.Functional;
    public RequirementPriority Priority { get; set; } = RequirementPriority.Medium;
    public RequirementStatus Status { get; set; } = RequirementStatus.Draft;
    public string Version { get; set; } = "1.0";
    public string? AzureDevOpsWorkItemId { get; set; }
    public string? SourceDocumentId { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime LastModifiedAt { get; set; } = DateTime.UtcNow;
    
    // Collections
    public List<AcceptanceCriterion> AcceptanceCriteria { get; init; } = new();
    public List<BusinessRule> BusinessRules { get; init; } = new();
    public List<RequirementDependency> Dependencies { get; init; } = new();
    public List<RequirementAnalysisHistory> AnalysisHistory { get; init; } = new();
    public Dictionary<string, object> Metadata { get; init; } = new();
    
    // Quality metrics
    public QualityMetrics? LatestQualityMetrics { get; set; }
}

public enum RequirementType
{
    Functional,
    NonFunctional,
    BusinessRule,
    Constraint,
    Assumption
}

public enum RequirementPriority
{
    Critical,
    High, 
    Medium,
    Low
}

public enum RequirementStatus
{
    Draft,
    UnderReview,
    Approved,
    Rejected,
    Archived
}

/// <summary>
/// Value object representing acceptance criteria for a requirement
/// </summary>
public class AcceptanceCriterion
{
    public string Id { get; init; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Given { get; set; } = string.Empty;
    public string When { get; set; } = string.Empty;
    public string Then { get; set; } = string.Empty;
    public AcceptanceCriteriaStatus Status { get; set; } = AcceptanceCriteriaStatus.Draft;
    public int Priority { get; set; } = 1;
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}

public enum AcceptanceCriteriaStatus
{
    Draft,
    Approved,
    TestsWritten,
    TestsPassing,
    Completed
}

/// <summary>
/// Value object representing business rules associated with requirements
/// </summary>
public class BusinessRule
{
    public string Id { get; init; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public BusinessRuleType Type { get; set; } = BusinessRuleType.Validation;
    public string Condition { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public BusinessRulePriority Priority { get; set; } = BusinessRulePriority.Medium;
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}

public enum BusinessRuleType
{
    Validation,
    Calculation,
    Authorization,
    Workflow,
    DataIntegrity
}

public enum BusinessRulePriority
{
    Critical,
    High,
    Medium,
    Low
}

/// <summary>
/// Entity representing dependencies between requirements
/// </summary>
public class RequirementDependency
{
    public string Id { get; init; } = Guid.NewGuid().ToString();
    public string SourceRequirementId { get; set; } = string.Empty;
    public string TargetRequirementId { get; set; } = string.Empty;
    public DependencyType Type { get; set; } = DependencyType.DependsOn;
    public string Description { get; set; } = string.Empty;
    public DependencyStatus Status { get; set; } = DependencyStatus.Active;
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}

public enum DependencyType
{
    DependsOn,
    Blocks,
    RelatedTo,
    ConflictsWith,
    Duplicates
}

public enum DependencyStatus
{
    Active,
    Resolved,
    Ignored
}

/// <summary>
/// Entity tracking analysis history for requirements
/// </summary>
public class RequirementAnalysisHistory
{
    public string Id { get; init; } = Guid.NewGuid().ToString();
    public string RequirementId { get; set; } = string.Empty;
    public string AnalysisId { get; set; } = string.Empty;
    public DateTime AnalyzedAt { get; init; } = DateTime.UtcNow;
    public string AnalyzedBy { get; set; } = string.Empty;
    public double QualityScore { get; set; }
    public QualityMetrics Metrics { get; set; } = new();
    public List<QualityIssue> IssuesFound { get; init; } = new();
    public List<string> Recommendations { get; init; } = new();
    public string Version { get; set; } = string.Empty;
    public Dictionary<string, object> AnalysisConfiguration { get; init; } = new();
}

/// <summary>
/// Value object for quality metrics
/// </summary>
public class QualityMetrics
{
    public double OverallScore { get; set; }
    public double BusinessValueScore { get; set; }
    public double ClarityScore { get; set; }
    public double TestabilityScore { get; set; }
    public double DependenciesScore { get; set; }
    public double TraceabilityScore { get; set; }
    public double AcceptanceReadinessScore { get; set; }
    public DateTime CalculatedAt { get; init; } = DateTime.UtcNow;
    public Dictionary<string, double> CustomMetrics { get; init; } = new();
}

/// <summary>
/// Value object representing quality issues found during analysis
/// </summary>
public class QualityIssue
{
    public string Id { get; init; } = Guid.NewGuid().ToString();
    public QualityIssueType Type { get; set; }
    public QualityIssueSeverity Severity { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty; // Where in the requirement the issue was found
    public string Recommendation { get; set; } = string.Empty;
    public bool IsBlocking { get; set; } = false;
    public DateTime DetectedAt { get; init; } = DateTime.UtcNow;
}

public enum QualityIssueType
{
    MissingInformation,
    AmbiguousLanguage,
    InconsistentTerminology,
    UnverifiableCriteria,
    MissingAcceptanceCriteria,
    CircularDependency,
    ConflictingRequirements,
    IncompleteBusinessRules,
    PoorTraceability
}

public enum QualityIssueSeverity
{
    Critical,
    High,
    Medium,
    Low,
    Info
}

/// <summary>
/// Entity representing analysis sessions and workflows
/// </summary>
public class RequirementAnalysisSession
{
    public string Id { get; init; } = Guid.NewGuid().ToString();
    public string WorkflowId { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public List<string> RequirementIds { get; init; } = new();
    public AnalysisSessionStatus Status { get; set; } = AnalysisSessionStatus.Pending;
    public string InitiatedBy { get; set; } = string.Empty;
    public DateTime StartedAt { get; init; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public AnalysisConfiguration Configuration { get; set; } = new();
    public List<string> AnalysisIds { get; init; } = new();
    public AnalysisSessionSummary? Summary { get; set; }
    public string? ErrorMessage { get; set; }
}

public enum AnalysisSessionStatus
{
    Pending,
    InProgress,
    Completed,
    Failed,
    Cancelled
}

/// <summary>
/// Value object for analysis configuration
/// </summary>
public class AnalysisConfiguration
{
    public bool IncludeCompletenessCheck { get; set; } = true;
    public bool IncludeClarityCheck { get; set; } = true;
    public bool IncludeTestabilityCheck { get; set; } = true;
    public bool IncludeConsistencyCheck { get; set; } = true;
    public bool IncludeTraceabilityCheck { get; set; } = true;
    public bool IncludeDependencyAnalysis { get; set; } = true;
    public double QualityThreshold { get; set; } = 75.0;
    public bool AutoGenerateRecommendations { get; set; } = true;
    public bool UpdateAzureDevOps { get; set; } = false;
    public Dictionary<string, object> CustomSettings { get; init; } = new();
}

/// <summary>
/// Value object for analysis session summary
/// </summary>
public class AnalysisSessionSummary
{
    public int TotalRequirementsAnalyzed { get; set; }
    public double AverageQualityScore { get; set; }
    public int TotalIssuesFound { get; set; }
    public int CriticalIssuesCount { get; set; }
    public int HighIssuesCount { get; set; }
    public int MediumIssuesCount { get; set; }
    public int LowIssuesCount { get; set; }
    public TimeSpan AnalysisDuration { get; set; }
    public Dictionary<QualityIssueType, int> IssueTypeCounts { get; init; } = new();
    public List<string> TopRecommendations { get; init; } = new();
}