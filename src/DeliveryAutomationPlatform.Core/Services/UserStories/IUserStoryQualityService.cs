using DeliveryAutomationPlatform.Core.Models.UserStories;

namespace DeliveryAutomationPlatform.Core.Services.UserStories;

public interface IUserStoryQualityService
{
    Task<UserStoryValidationResult> ValidateUserStoryAsync(UserStory userStory);
    Task<InvestCriteria> EvaluateInvestCriteriaAsync(UserStory userStory);
    Task<SprintReadinessAssessment> AssessSprintReadinessAsync(UserStory userStory);
    Task<List<UserStoryImprovement>> GetImprovementSuggestionsAsync(UserStory userStory);
    Task<StoryEstimationGuidance> ProvideEstimationGuidanceAsync(UserStory userStory);
    Task<bool> ValidateAcceptanceCriteriaAsync(List<AcceptanceCriterion> criteria);
    Task<List<string>> DetectDependencyIssuesAsync(UserStory userStory, List<UserStory> relatedStories);
    Task<double> CalculateStoryComplexityAsync(UserStory userStory);
}

public interface ISprintPlanningService
{
    Task<List<UserStory>> GetStoriesForSprintAsync(string sprintId);
    Task<SprintCapacityAnalysis> AnalyzeSprintCapacityAsync(string sprintId, List<UserStory> stories);
    Task<List<UserStory>> SuggestSprintCompositionAsync(int teamVelocity, List<UserStory> candidateStories);
    Task<SprintRiskAssessment> AssessSprintRisksAsync(List<UserStory> stories);
    Task<bool> ValidateSprintGoalAlignmentAsync(string sprintGoal, List<UserStory> stories);
}

public record SprintCapacityAnalysis(
    int TeamVelocity,
    int TotalStoryPoints,
    double CapacityUtilization,
    bool IsOvercommitted,
    List<string> CapacityWarnings,
    Dictionary<string, int> SkillRequirements
);

public record SprintRiskAssessment(
    double OverallRiskScore,
    List<SprintRisk> IdentifiedRisks,
    List<string> MitigationSuggestions,
    bool RequiresStakeholderReview
);

public record SprintRisk(
    string Type,
    string Description,
    double Impact,
    double Probability,
    string MitigationStrategy
);