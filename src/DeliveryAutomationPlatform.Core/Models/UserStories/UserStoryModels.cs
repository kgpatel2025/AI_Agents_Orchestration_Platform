namespace DeliveryAutomationPlatform.Core.Models.UserStories;

public record UserStoryValidationResult(
    string StoryId,
    bool IsValid,
    double OverallScore,
    List<string> Errors,
    List<string> Warnings,
    InvestCriteria InvestScores,
    SprintReadinessAssessment SprintReadiness,
    List<UserStoryImprovement> Suggestions,
    DateTime AnalyzedAt
);

public record InvestCriteria(
    double IndependentScore,
    double NegotiableScore,
    double ValuableScore,
    double EstimableScore,
    double SmallScore,
    double TestableScore,
    string IndependentFeedback,
    string NegotiableFeedback,
    string ValuableFeedback,
    string EstimableFeedback,
    string SmallFeedback,
    string TestableFeedback
);

public record SprintReadinessAssessment(
    bool IsSprintReady,
    double ReadinessScore,
    List<string> BlockingIssues,
    List<string> MinorIssues,
    string EstimationGuidance,
    List<string> RequiredRefinements
);

public record UserStoryImprovement(
    string Category,
    string Issue,
    string Suggestion,
    ImprovementPriority Priority,
    string Example
);

public enum ImprovementPriority
{
    Critical,
    High,
    Medium,
    Low
}

public record UserStory(
    string Id,
    string Title,
    string Description,
    string AsA,
    string IWant,
    string SoThat,
    List<AcceptanceCriterion> AcceptanceCriteria,
    int? StoryPoints,
    string Priority,
    List<string> Dependencies,
    Dictionary<string, object> Metadata
);

public record AcceptanceCriterion(
    string Id,
    string Given,
    string When,
    string Then,
    bool IsTestable
);

public record StoryEstimationGuidance(
    int SuggestedPoints,
    string Reasoning,
    List<string> ComplexityFactors,
    List<string> UncertaintyFactors,
    string RecommendedApproach
);