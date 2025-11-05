using DeliveryAutomationPlatform.Core.Models.Requirements;

namespace DeliveryAutomationPlatform.Core.Repositories;

/// <summary>
/// Repository interface for requirement management
/// </summary>
public interface IRequirementRepository
{
    // Basic CRUD operations
    Task<Requirement?> GetByIdAsync(string id);
    Task<Requirement?> GetByAzureDevOpsWorkItemIdAsync(string workItemId);
    Task<IEnumerable<Requirement>> GetByProjectIdAsync(string projectId);
    Task<IEnumerable<Requirement>> GetAllAsync();
    Task<string> CreateAsync(Requirement requirement);
    Task UpdateAsync(Requirement requirement);
    Task DeleteAsync(string id);
    
    // Query operations
    Task<IEnumerable<Requirement>> FindByStatusAsync(RequirementStatus status);
    Task<IEnumerable<Requirement>> FindByTypeAsync(RequirementType type);
    Task<IEnumerable<Requirement>> FindByPriorityAsync(RequirementPriority priority);
    Task<IEnumerable<Requirement>> SearchAsync(string searchTerm);
    Task<IEnumerable<Requirement>> GetRequirementsWithQualityIssuesAsync(QualityIssueSeverity? minSeverity = null);
    Task<IEnumerable<Requirement>> GetRequirementsNeedingReviewAsync();
    
    // Dependency operations
    Task<IEnumerable<RequirementDependency>> GetDependenciesAsync(string requirementId);
    Task<IEnumerable<RequirementDependency>> GetDependentsAsync(string requirementId);
    Task<bool> HasCircularDependencyAsync(string sourceId, string targetId);
    
    // Analysis history operations
    Task<IEnumerable<RequirementAnalysisHistory>> GetAnalysisHistoryAsync(string requirementId);
    Task<RequirementAnalysisHistory?> GetLatestAnalysisAsync(string requirementId);
    
    // Bulk operations
    Task<IEnumerable<string>> CreateBatchAsync(IEnumerable<Requirement> requirements);
    Task UpdateBatchAsync(IEnumerable<Requirement> requirements);
    
    // Statistics and metrics
    Task<int> GetCountByStatusAsync(RequirementStatus status);
    Task<int> GetCountByProjectAsync(string projectId);
    Task<double> GetAverageQualityScoreAsync(string? projectId = null);
}

/// <summary>
/// Repository interface for requirement analysis sessions
/// </summary>
public interface IRequirementAnalysisSessionRepository
{
    // Basic CRUD operations
    Task<RequirementAnalysisSession?> GetByIdAsync(string id);
    Task<RequirementAnalysisSession?> GetByWorkflowIdAsync(string workflowId);
    Task<IEnumerable<RequirementAnalysisSession>> GetByProjectIdAsync(string projectId);
    Task<IEnumerable<RequirementAnalysisSession>> GetAllAsync();
    Task<string> CreateAsync(RequirementAnalysisSession session);
    Task UpdateAsync(RequirementAnalysisSession session);
    Task DeleteAsync(string id);
    
    // Query operations
    Task<IEnumerable<RequirementAnalysisSession>> FindByStatusAsync(AnalysisSessionStatus status);
    Task<IEnumerable<RequirementAnalysisSession>> GetActiveSessionsAsync();
    Task<IEnumerable<RequirementAnalysisSession>> GetRecentSessionsAsync(int count = 10);
    Task<IEnumerable<RequirementAnalysisSession>> GetSessionsByInitiatorAsync(string initiatedBy);
    
    // Statistics
    Task<int> GetSessionCountByStatusAsync(AnalysisSessionStatus status);
    Task<TimeSpan> GetAverageSessionDurationAsync();
    Task<IEnumerable<RequirementAnalysisSession>> GetFailedSessionsAsync(DateTime? since = null);
}

/// <summary>
/// Repository interface for requirement analysis results
/// </summary>
public interface IRequirementAnalysisResultRepository
{
    // Basic CRUD operations
    Task<RequirementAnalysisResult?> GetByIdAsync(string analysisId);
    Task<IEnumerable<RequirementAnalysisResult>> GetByWorkflowIdAsync(string workflowId);
    Task<IEnumerable<RequirementAnalysisResult>> GetByProjectIdAsync(string projectId);
    Task<IEnumerable<RequirementAnalysisResult>> GetAllAsync();
    Task<string> CreateAsync(RequirementAnalysisResult result);
    Task UpdateAsync(RequirementAnalysisResult result);
    Task DeleteAsync(string analysisId);
    
    // Query operations
    Task<IEnumerable<RequirementAnalysisResult>> FindByStatusAsync(AnalysisStatus status);
    Task<IEnumerable<RequirementAnalysisResult>> FindByQualityScoreRangeAsync(double minScore, double maxScore);
    Task<IEnumerable<RequirementAnalysisResult>> GetResultsWithIssuesAsync(QualityIssueSeverity? minSeverity = null);
    Task<IEnumerable<RequirementAnalysisResult>> GetRecentAnalysesAsync(int count = 50);
    
    // Statistics and reporting
    Task<double> GetAverageQualityScoreAsync(string? projectId = null, DateTime? since = null);
    Task<Dictionary<QualityIssueType, int>> GetIssueTypeCountsAsync(string? projectId = null);
    Task<int> GetAnalysisCountAsync(DateTime? since = null);
    Task<IEnumerable<RequirementAnalysisResult>> GetTrendDataAsync(string projectId, DateTime fromDate, DateTime toDate);
}

/// <summary>
/// Repository interface for business rules
/// </summary>
public interface IBusinessRuleRepository
{
    // Basic CRUD operations
    Task<BusinessRule?> GetByIdAsync(string id);
    Task<IEnumerable<BusinessRule>> GetByRequirementIdAsync(string requirementId);
    Task<IEnumerable<BusinessRule>> GetAllAsync();
    Task<string> CreateAsync(BusinessRule businessRule);
    Task UpdateAsync(BusinessRule businessRule);
    Task DeleteAsync(string id);
    
    // Query operations
    Task<IEnumerable<BusinessRule>> FindByTypeAsync(BusinessRuleType type);
    Task<IEnumerable<BusinessRule>> FindByPriorityAsync(BusinessRulePriority priority);
    Task<IEnumerable<BusinessRule>> SearchAsync(string searchTerm);
    
    // Validation and conflict detection
    Task<IEnumerable<BusinessRule>> FindConflictingRulesAsync(BusinessRule rule);
    Task<bool> ValidateRuleConsistencyAsync(string requirementId);
}

/// <summary>
/// Repository interface for acceptance criteria
/// </summary>
public interface IAcceptanceCriteriaRepository
{
    // Basic CRUD operations
    Task<AcceptanceCriterion?> GetByIdAsync(string id);
    Task<IEnumerable<AcceptanceCriterion>> GetByRequirementIdAsync(string requirementId);
    Task<IEnumerable<AcceptanceCriterion>> GetAllAsync();
    Task<string> CreateAsync(AcceptanceCriterion criteria);
    Task UpdateAsync(AcceptanceCriterion criteria);
    Task DeleteAsync(string id);
    
    // Query operations
    Task<IEnumerable<AcceptanceCriterion>> FindByStatusAsync(AcceptanceCriteriaStatus status);
    Task<IEnumerable<AcceptanceCriterion>> GetIncompleteAcceptanceCriteriaAsync();
    Task<IEnumerable<AcceptanceCriterion>> GetCriteriaReadyForTestingAsync();
    
    // Validation
    Task<bool> ValidateGherkinSyntaxAsync(string id);
    Task<IEnumerable<AcceptanceCriterion>> FindIncompleteGherkinCriteriaAsync();
}

/// <summary>
/// Repository interface for requirement dependencies
/// </summary>
public interface IRequirementDependencyRepository
{
    // Basic CRUD operations
    Task<RequirementDependency?> GetByIdAsync(string id);
    Task<IEnumerable<RequirementDependency>> GetBySourceRequirementIdAsync(string sourceId);
    Task<IEnumerable<RequirementDependency>> GetByTargetRequirementIdAsync(string targetId);
    Task<IEnumerable<RequirementDependency>> GetAllAsync();
    Task<string> CreateAsync(RequirementDependency dependency);
    Task UpdateAsync(RequirementDependency dependency);
    Task DeleteAsync(string id);
    
    // Dependency analysis
    Task<IEnumerable<RequirementDependency>> GetDependencyChainAsync(string requirementId);
    Task<IEnumerable<RequirementDependency>> FindCircularDependenciesAsync();
    Task<IEnumerable<RequirementDependency>> GetBlockingDependenciesAsync(string requirementId);
    Task<bool> WouldCreateCircularDependencyAsync(string sourceId, string targetId);
    
    // Dependency graph operations
    Task<Dictionary<string, List<string>>> GetDependencyGraphAsync(string? projectId = null);
    Task<int> GetDependencyDepthAsync(string requirementId);
    Task<IEnumerable<string>> GetRootRequirementsAsync(string projectId);
    Task<IEnumerable<string>> GetLeafRequirementsAsync(string projectId);
}

/// <summary>
/// Unit of work pattern for coordinating repository operations
/// </summary>
public interface IRequirementUnitOfWork : IDisposable
{
    IRequirementRepository Requirements { get; }
    IRequirementAnalysisSessionRepository AnalysisSessions { get; }
    IRequirementAnalysisResultRepository AnalysisResults { get; }
    IBusinessRuleRepository BusinessRules { get; }
    IAcceptanceCriteriaRepository AcceptanceCriteria { get; }
    IRequirementDependencyRepository Dependencies { get; }
    
    Task<int> SaveChangesAsync();
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
}