using Microsoft.EntityFrameworkCore;
using DeliveryAutomationPlatform.Core.Models.Requirements;
using DeliveryAutomationPlatform.Core.Repositories;
using DeliveryAutomationPlatform.Infrastructure.Data;

namespace DeliveryAutomationPlatform.Infrastructure.Repositories;

/// <summary>
/// Entity Framework implementation of the Requirement repository
/// </summary>
public class RequirementRepository : IRequirementRepository
{
    private readonly DeliveryAutomationDbContext _context;

    public RequirementRepository(DeliveryAutomationDbContext context)
    {
        _context = context;
    }

    public async Task<Requirement?> GetByIdAsync(string id)
    {
        return await _context.Requirements
            .Include(r => r.AcceptanceCriteria)
            .Include(r => r.BusinessRules)
            .Include(r => r.Dependencies)
            .Include(r => r.AnalysisHistory)
                .ThenInclude(ah => ah.IssuesFound)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<Requirement?> GetByAzureDevOpsWorkItemIdAsync(string workItemId)
    {
        return await _context.Requirements
            .Include(r => r.AcceptanceCriteria)
            .Include(r => r.BusinessRules)
            .Include(r => r.Dependencies)
            .FirstOrDefaultAsync(r => r.AzureDevOpsWorkItemId == workItemId);
    }

    public async Task<IEnumerable<Requirement>> GetByProjectIdAsync(string projectId)
    {
        return await _context.Requirements
            .Include(r => r.AcceptanceCriteria)
            .Include(r => r.BusinessRules)
            .Where(r => r.ProjectId == projectId)
            .OrderBy(r => r.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Requirement>> GetAllAsync()
    {
        return await _context.Requirements
            .Include(r => r.AcceptanceCriteria)
            .Include(r => r.BusinessRules)
            .OrderBy(r => r.CreatedAt)
            .ToListAsync();
    }

    public async Task<string> CreateAsync(Requirement requirement)
    {
        _context.Requirements.Add(requirement);
        await _context.SaveChangesAsync();
        return requirement.Id;
    }

    public async Task UpdateAsync(Requirement requirement)
    {
        requirement.LastModifiedAt = DateTime.UtcNow;
        _context.Requirements.Update(requirement);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(string id)
    {
        var requirement = await _context.Requirements.FindAsync(id);
        if (requirement != null)
        {
            _context.Requirements.Remove(requirement);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<IEnumerable<Requirement>> FindByStatusAsync(RequirementStatus status)
    {
        return await _context.Requirements
            .Include(r => r.AcceptanceCriteria)
            .Include(r => r.BusinessRules)
            .Where(r => r.Status == status)
            .OrderBy(r => r.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Requirement>> FindByTypeAsync(RequirementType type)
    {
        return await _context.Requirements
            .Include(r => r.AcceptanceCriteria)
            .Include(r => r.BusinessRules)
            .Where(r => r.Type == type)
            .OrderBy(r => r.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Requirement>> FindByPriorityAsync(RequirementPriority priority)
    {
        return await _context.Requirements
            .Include(r => r.AcceptanceCriteria)
            .Include(r => r.BusinessRules)
            .Where(r => r.Priority == priority)
            .OrderBy(r => r.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Requirement>> SearchAsync(string searchTerm)
    {
        var term = searchTerm.ToLower();
        return await _context.Requirements
            .Include(r => r.AcceptanceCriteria)
            .Include(r => r.BusinessRules)
            .Where(r => r.Title.ToLower().Contains(term) || 
                       r.Description.ToLower().Contains(term))
            .OrderBy(r => r.Title)
            .ToListAsync();
    }

    public async Task<IEnumerable<Requirement>> GetRequirementsWithQualityIssuesAsync(QualityIssueSeverity? minSeverity = null)
    {
        var query = _context.Requirements
            .Include(r => r.AcceptanceCriteria)
            .Include(r => r.BusinessRules)
            .Include(r => r.AnalysisHistory)
                .ThenInclude(ah => ah.IssuesFound)
            .Where(r => r.AnalysisHistory.Any(ah => ah.IssuesFound.Any()));

        if (minSeverity.HasValue)
        {
            query = query.Where(r => r.AnalysisHistory
                .Any(ah => ah.IssuesFound.Any(issue => issue.Severity >= minSeverity.Value)));
        }

        return await query.ToListAsync();
    }

    public async Task<IEnumerable<Requirement>> GetRequirementsNeedingReviewAsync()
    {
        return await _context.Requirements
            .Include(r => r.AcceptanceCriteria)
            .Include(r => r.BusinessRules)
            .Where(r => r.Status == RequirementStatus.Draft || 
                       r.Status == RequirementStatus.UnderReview ||
                       (r.LatestQualityMetrics != null && r.LatestQualityMetrics.OverallScore < 75))
            .OrderBy(r => r.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<RequirementDependency>> GetDependenciesAsync(string requirementId)
    {
        return await _context.RequirementDependencies
            .Where(rd => rd.SourceRequirementId == requirementId)
            .ToListAsync();
    }

    public async Task<IEnumerable<RequirementDependency>> GetDependentsAsync(string requirementId)
    {
        return await _context.RequirementDependencies
            .Where(rd => rd.TargetRequirementId == requirementId)
            .ToListAsync();
    }

    public async Task<bool> HasCircularDependencyAsync(string sourceId, string targetId)
    {
        // Simple check - in production would implement more sophisticated graph traversal
        var reverseDependency = await _context.RequirementDependencies
            .AnyAsync(rd => rd.SourceRequirementId == targetId && rd.TargetRequirementId == sourceId);
        
        return reverseDependency;
    }

    public async Task<IEnumerable<RequirementAnalysisHistory>> GetAnalysisHistoryAsync(string requirementId)
    {
        return await _context.RequirementAnalysisHistory
            .Include(rah => rah.IssuesFound)
            .Where(rah => rah.RequirementId == requirementId)
            .OrderByDescending(rah => rah.AnalyzedAt)
            .ToListAsync();
    }

    public async Task<RequirementAnalysisHistory?> GetLatestAnalysisAsync(string requirementId)
    {
        return await _context.RequirementAnalysisHistory
            .Include(rah => rah.IssuesFound)
            .Where(rah => rah.RequirementId == requirementId)
            .OrderByDescending(rah => rah.AnalyzedAt)
            .FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<string>> CreateBatchAsync(IEnumerable<Requirement> requirements)
    {
        var ids = new List<string>();
        
        foreach (var requirement in requirements)
        {
            _context.Requirements.Add(requirement);
            ids.Add(requirement.Id);
        }
        
        await _context.SaveChangesAsync();
        return ids;
    }

    public async Task UpdateBatchAsync(IEnumerable<Requirement> requirements)
    {
        foreach (var requirement in requirements)
        {
            requirement.LastModifiedAt = DateTime.UtcNow;
            _context.Requirements.Update(requirement);
        }
        
        await _context.SaveChangesAsync();
    }

    public async Task<int> GetCountByStatusAsync(RequirementStatus status)
    {
        return await _context.Requirements
            .CountAsync(r => r.Status == status);
    }

    public async Task<int> GetCountByProjectAsync(string projectId)
    {
        return await _context.Requirements
            .CountAsync(r => r.ProjectId == projectId);
    }

    public async Task<double> GetAverageQualityScoreAsync(string? projectId = null)
    {
        var query = _context.Requirements
            .Where(r => r.LatestQualityMetrics != null);

        if (!string.IsNullOrEmpty(projectId))
        {
            query = query.Where(r => r.ProjectId == projectId);
        }

        if (!await query.AnyAsync())
            return 0;

        return await query.AverageAsync(r => r.LatestQualityMetrics!.OverallScore);
    }
}

/// <summary>
/// Entity Framework implementation of the Analysis Session repository
/// </summary>
public class RequirementAnalysisSessionRepository : IRequirementAnalysisSessionRepository
{
    private readonly DeliveryAutomationDbContext _context;

    public RequirementAnalysisSessionRepository(DeliveryAutomationDbContext context)
    {
        _context = context;
    }

    public async Task<RequirementAnalysisSession?> GetByIdAsync(string id)
    {
        return await _context.RequirementAnalysisSessions.FindAsync(id);
    }

    public async Task<RequirementAnalysisSession?> GetByWorkflowIdAsync(string workflowId)
    {
        return await _context.RequirementAnalysisSessions
            .FirstOrDefaultAsync(ras => ras.WorkflowId == workflowId);
    }

    public async Task<IEnumerable<RequirementAnalysisSession>> GetByProjectIdAsync(string projectId)
    {
        return await _context.RequirementAnalysisSessions
            .Where(ras => ras.ProjectId == projectId)
            .OrderByDescending(ras => ras.StartedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<RequirementAnalysisSession>> GetAllAsync()
    {
        return await _context.RequirementAnalysisSessions
            .OrderByDescending(ras => ras.StartedAt)
            .ToListAsync();
    }

    public async Task<string> CreateAsync(RequirementAnalysisSession session)
    {
        _context.RequirementAnalysisSessions.Add(session);
        await _context.SaveChangesAsync();
        return session.Id;
    }

    public async Task UpdateAsync(RequirementAnalysisSession session)
    {
        _context.RequirementAnalysisSessions.Update(session);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(string id)
    {
        var session = await _context.RequirementAnalysisSessions.FindAsync(id);
        if (session != null)
        {
            _context.RequirementAnalysisSessions.Remove(session);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<IEnumerable<RequirementAnalysisSession>> FindByStatusAsync(AnalysisSessionStatus status)
    {
        return await _context.RequirementAnalysisSessions
            .Where(ras => ras.Status == status)
            .OrderByDescending(ras => ras.StartedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<RequirementAnalysisSession>> GetActiveSessionsAsync()
    {
        return await _context.RequirementAnalysisSessions
            .Where(ras => ras.Status == AnalysisSessionStatus.Pending || 
                         ras.Status == AnalysisSessionStatus.InProgress)
            .OrderBy(ras => ras.StartedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<RequirementAnalysisSession>> GetRecentSessionsAsync(int count = 10)
    {
        return await _context.RequirementAnalysisSessions
            .OrderByDescending(ras => ras.StartedAt)
            .Take(count)
            .ToListAsync();
    }

    public async Task<IEnumerable<RequirementAnalysisSession>> GetSessionsByInitiatorAsync(string initiatedBy)
    {
        return await _context.RequirementAnalysisSessions
            .Where(ras => ras.InitiatedBy == initiatedBy)
            .OrderByDescending(ras => ras.StartedAt)
            .ToListAsync();
    }

    public async Task<int> GetSessionCountByStatusAsync(AnalysisSessionStatus status)
    {
        return await _context.RequirementAnalysisSessions
            .CountAsync(ras => ras.Status == status);
    }

    public async Task<TimeSpan> GetAverageSessionDurationAsync()
    {
        var completedSessions = await _context.RequirementAnalysisSessions
            .Where(ras => ras.Status == AnalysisSessionStatus.Completed && 
                         ras.CompletedAt.HasValue)
            .Select(ras => new { ras.StartedAt, ras.CompletedAt })
            .ToListAsync();

        if (!completedSessions.Any())
            return TimeSpan.Zero;

        var totalTicks = completedSessions
            .Sum(s => (s.CompletedAt!.Value - s.StartedAt).Ticks);

        return new TimeSpan(totalTicks / completedSessions.Count);
    }

    public async Task<IEnumerable<RequirementAnalysisSession>> GetFailedSessionsAsync(DateTime? since = null)
    {
        var query = _context.RequirementAnalysisSessions
            .Where(ras => ras.Status == AnalysisSessionStatus.Failed);

        if (since.HasValue)
        {
            query = query.Where(ras => ras.StartedAt >= since.Value);
        }

        return await query
            .OrderByDescending(ras => ras.StartedAt)
            .ToListAsync();
    }
}

/// <summary>
/// Entity Framework implementation of the Analysis Result repository
/// </summary>
public class RequirementAnalysisResultRepository : IRequirementAnalysisResultRepository
{
    private readonly DeliveryAutomationDbContext _context;

    public RequirementAnalysisResultRepository(DeliveryAutomationDbContext context)
    {
        _context = context;
    }

    public async Task<RequirementAnalysisResult?> GetByIdAsync(string analysisId)
    {
        return await _context.RequirementAnalysisResults.FindAsync(analysisId);
    }

    public async Task<IEnumerable<RequirementAnalysisResult>> GetByWorkflowIdAsync(string workflowId)
    {
        return await _context.RequirementAnalysisResults
            .Where(rar => rar.WorkflowId == workflowId)
            .OrderByDescending(rar => rar.Timestamp)
            .ToListAsync();
    }

    public async Task<IEnumerable<RequirementAnalysisResult>> GetByProjectIdAsync(string projectId)
    {
        // Note: ProjectId would need to be added to RequirementAnalysisResult or derived from requirements
        return await _context.RequirementAnalysisResults
            .OrderByDescending(rar => rar.Timestamp)
            .ToListAsync();
    }

    public async Task<IEnumerable<RequirementAnalysisResult>> GetAllAsync()
    {
        return await _context.RequirementAnalysisResults
            .OrderByDescending(rar => rar.Timestamp)
            .ToListAsync();
    }

    public async Task<string> CreateAsync(RequirementAnalysisResult result)
    {
        _context.RequirementAnalysisResults.Add(result);
        await _context.SaveChangesAsync();
        return result.AnalysisId;
    }

    public async Task UpdateAsync(RequirementAnalysisResult result)
    {
        _context.RequirementAnalysisResults.Update(result);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(string analysisId)
    {
        var result = await _context.RequirementAnalysisResults.FindAsync(analysisId);
        if (result != null)
        {
            _context.RequirementAnalysisResults.Remove(result);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<IEnumerable<RequirementAnalysisResult>> FindByStatusAsync(AnalysisStatus status)
    {
        return await _context.RequirementAnalysisResults
            .Where(rar => rar.Status == status)
            .OrderByDescending(rar => rar.Timestamp)
            .ToListAsync();
    }

    public async Task<IEnumerable<RequirementAnalysisResult>> FindByQualityScoreRangeAsync(double minScore, double maxScore)
    {
        return await _context.RequirementAnalysisResults
            .Where(rar => rar.OverallQualityScore >= minScore && rar.OverallQualityScore <= maxScore)
            .OrderByDescending(rar => rar.OverallQualityScore)
            .ToListAsync();
    }

    public async Task<IEnumerable<RequirementAnalysisResult>> GetResultsWithIssuesAsync(QualityIssueSeverity? minSeverity = null)
    {
        var query = _context.RequirementAnalysisResults
            .Where(rar => rar.Issues.Any());

        // Note: For more sophisticated filtering by severity, we'd need to store issues as separate entities
        return await query
            .OrderByDescending(rar => rar.Timestamp)
            .ToListAsync();
    }

    public async Task<IEnumerable<RequirementAnalysisResult>> GetRecentAnalysesAsync(int count = 50)
    {
        return await _context.RequirementAnalysisResults
            .OrderByDescending(rar => rar.Timestamp)
            .Take(count)
            .ToListAsync();
    }

    public async Task<double> GetAverageQualityScoreAsync(string? projectId = null, DateTime? since = null)
    {
        var query = _context.RequirementAnalysisResults
            .Where(rar => rar.Status == AnalysisStatus.Completed);

        if (since.HasValue)
        {
            query = query.Where(rar => rar.Timestamp >= since.Value);
        }

        if (!await query.AnyAsync())
            return 0;

        return await query.AverageAsync(rar => rar.OverallQualityScore);
    }

    public async Task<Dictionary<QualityIssueType, int>> GetIssueTypeCountsAsync(string? projectId = null)
    {
        // This would require more sophisticated querying if issues were stored as separate entities
        // For now, return empty dictionary
        return new Dictionary<QualityIssueType, int>();
    }

    public async Task<int> GetAnalysisCountAsync(DateTime? since = null)
    {
        var query = _context.RequirementAnalysisResults.AsQueryable();

        if (since.HasValue)
        {
            query = query.Where(rar => rar.Timestamp >= since.Value);
        }

        return await query.CountAsync();
    }

    public async Task<IEnumerable<RequirementAnalysisResult>> GetTrendDataAsync(string projectId, DateTime fromDate, DateTime toDate)
    {
        return await _context.RequirementAnalysisResults
            .Where(rar => rar.Timestamp >= fromDate && rar.Timestamp <= toDate)
            .OrderBy(rar => rar.Timestamp)
            .ToListAsync();
    }
}