using DeliveryAutomationPlatform.Core.Models.UserStories;
using DeliveryAutomationPlatform.Core.Services.UserStories;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace DeliveryAutomationPlatform.Core.Services.UserStories;

public class UserStoryQualityService : IUserStoryQualityService
{
    private readonly ILogger<UserStoryQualityService> _logger;
    private static readonly Dictionary<string, double> ComplexityWeights = new()
    {
        ["ui_complexity"] = 1.5,
        ["integration_points"] = 2.0,
        ["business_logic"] = 1.3,
        ["data_migration"] = 2.5,
        ["external_dependencies"] = 1.8,
        ["new_technology"] = 2.2
    };

    public UserStoryQualityService(ILogger<UserStoryQualityService> logger)
    {
        _logger = logger;
    }

    public async Task<UserStoryValidationResult> ValidateUserStoryAsync(UserStory userStory)
    {
        var errors = new List<string>();
        var warnings = new List<string>();
        
        // Basic structure validation
        if (string.IsNullOrWhiteSpace(userStory.AsA))
            errors.Add("Missing 'As a' clause - specify the user role");
        
        if (string.IsNullOrWhiteSpace(userStory.IWant))
            errors.Add("Missing 'I want' clause - specify the desired functionality");
        
        if (string.IsNullOrWhiteSpace(userStory.SoThat))
            errors.Add("Missing 'So that' clause - specify the business value");

        // Acceptance criteria validation
        if (!userStory.AcceptanceCriteria.Any())
            errors.Add("No acceptance criteria defined");
        
        var investScores = await EvaluateInvestCriteriaAsync(userStory);
        var sprintReadiness = await AssessSprintReadinessAsync(userStory);
        var suggestions = await GetImprovementSuggestionsAsync(userStory);

        // Calculate overall score
        var structureScore = errors.Count == 0 ? 1.0 : Math.Max(0, 1.0 - (errors.Count * 0.2));
        var investScore = CalculateInvestScore(investScores);
        var overallScore = (structureScore + investScore) / 2.0;

        var result = new UserStoryValidationResult(
            StoryId: userStory.Id,
            IsValid: errors.Count == 0 && overallScore >= 0.7,
            OverallScore: overallScore,
            Errors: errors,
            Warnings: warnings,
            InvestScores: investScores,
            SprintReadiness: sprintReadiness,
            Suggestions: suggestions,
            AnalyzedAt: DateTime.UtcNow
        );

        _logger.LogInformation("Validated user story {StoryId} with score {Score}", 
            userStory.Id, overallScore);

        return result;
    }

    public async Task<InvestCriteria> EvaluateInvestCriteriaAsync(UserStory userStory)
    {
        // Independent - Can this story be developed independently?
        var independentScore = await EvaluateIndependenceAsync(userStory);
        var independentFeedback = independentScore >= 0.8 
            ? "Story appears to be independent" 
            : "Story may have dependencies that affect independence";

        // Negotiable - Is the story open to discussion?
        var negotiableScore = await EvaluateNegotiabilityAsync(userStory);
        var negotiableFeedback = negotiableScore >= 0.8
            ? "Story is appropriately flexible for negotiation"
            : "Story may be too rigid or lack negotiable elements";

        // Valuable - Does it provide business value?
        var valuableScore = await EvaluateValueAsync(userStory);
        var valuableFeedback = valuableScore >= 0.8
            ? "Clear business value articulated"
            : "Business value could be more clearly defined";

        // Estimable - Can the team estimate effort?
        var estimableScore = await EvaluateEstimabilityAsync(userStory);
        var estimableFeedback = estimableScore >= 0.8
            ? "Story is clear enough for estimation"
            : "Story needs more clarity for accurate estimation";

        // Small - Is it appropriately sized?
        var smallScore = await EvaluateSizeAsync(userStory);
        var smallFeedback = smallScore >= 0.8
            ? "Story is appropriately sized"
            : "Story may be too large and should be broken down";

        // Testable - Can it be tested?
        var testableScore = await EvaluateTestabilityAsync(userStory);
        var testableFeedback = testableScore >= 0.8
            ? "Story has clear testable criteria"
            : "Acceptance criteria need to be more specific and testable";

        return new InvestCriteria(
            IndependentScore: independentScore,
            NegotiableScore: negotiableScore,
            ValuableScore: valuableScore,
            EstimableScore: estimableScore,
            SmallScore: smallScore,
            TestableScore: testableScore,
            IndependentFeedback: independentFeedback,
            NegotiableFeedback: negotiableFeedback,
            ValuableFeedback: valuableFeedback,
            EstimableFeedback: estimableFeedback,
            SmallFeedback: smallFeedback,
            TestableFeedback: testableFeedback
        );
    }

    public async Task<SprintReadinessAssessment> AssessSprintReadinessAsync(UserStory userStory)
    {
        var blockingIssues = new List<string>();
        var minorIssues = new List<string>();
        var refinements = new List<string>();

        // Check for blocking issues
        if (userStory.StoryPoints == null || userStory.StoryPoints <= 0)
        {
            blockingIssues.Add("Story is not estimated");
        }

        if (!userStory.AcceptanceCriteria.Any())
        {
            blockingIssues.Add("No acceptance criteria defined");
        }

        if (userStory.Dependencies.Any())
        {
            blockingIssues.Add($"Has {userStory.Dependencies.Count} dependencies that may not be resolved");
        }

        // Check acceptance criteria quality
        var invalidCriteria = userStory.AcceptanceCriteria.Where(ac => !ac.IsTestable).ToList();
        if (invalidCriteria.Any())
        {
            minorIssues.Add($"{invalidCriteria.Count} acceptance criteria are not clearly testable");
        }

        // Estimate guidance
        var estimationGuidance = userStory.StoryPoints switch
        {
            null => "Story needs estimation",
            > 8 => "Story is too large (>8 points) - consider breaking down",
            > 5 => "Story is large - ensure it can be completed in one sprint",
            _ => "Story size is appropriate"
        };

        var readinessScore = CalculateReadinessScore(blockingIssues.Count, minorIssues.Count);
        var isSprintReady = blockingIssues.Count == 0 && readinessScore >= 0.8;

        return new SprintReadinessAssessment(
            IsSprintReady: isSprintReady,
            ReadinessScore: readinessScore,
            BlockingIssues: blockingIssues,
            MinorIssues: minorIssues,
            EstimationGuidance: estimationGuidance,
            RequiredRefinements: refinements
        );
    }

    public async Task<List<UserStoryImprovement>> GetImprovementSuggestionsAsync(UserStory userStory)
    {
        var suggestions = new List<UserStoryImprovement>();

        // Check user role specificity
        if (userStory.AsA?.ToLower().Contains("user") == true)
        {
            suggestions.Add(new UserStoryImprovement(
                Category: "Role Clarity",
                Issue: "Generic 'user' role",
                Suggestion: "Specify the specific type of user (e.g., 'customer', 'admin', 'manager')",
                Priority: ImprovementPriority.Medium,
                Example: "Instead of 'As a user', use 'As a customer service representative'"
            ));
        }

        // Check for passive voice
        if (ContainsPassiveVoice(userStory.IWant))
        {
            suggestions.Add(new UserStoryImprovement(
                Category: "Language Clarity",
                Issue: "Passive voice detected",
                Suggestion: "Use active voice to make the story clearer",
                Priority: ImprovementPriority.Medium,
                Example: "Change 'data should be processed' to 'I can process data'"
            ));
        }

        // Check acceptance criteria format
        var incompleteCriteria = userStory.AcceptanceCriteria
            .Where(criteria => string.IsNullOrWhiteSpace(criteria.Given) || 
                              string.IsNullOrWhiteSpace(criteria.When) || 
                              string.IsNullOrWhiteSpace(criteria.Then))
            .ToList();

        if (incompleteCriteria.Any())
        {
            suggestions.Add(new UserStoryImprovement(
                Category: "Acceptance Criteria",
                Issue: "Incomplete Given-When-Then format",
                Suggestion: "Use complete Given-When-Then format for all acceptance criteria",
                Priority: ImprovementPriority.High,
                Example: "Given [context], When [action], Then [outcome]"
            ));
        }

        return suggestions;
    }

    public async Task<StoryEstimationGuidance> ProvideEstimationGuidanceAsync(UserStory userStory)
    {
        var complexityFactors = new List<string>();
        var uncertaintyFactors = new List<string>();
        
        var complexity = await CalculateStoryComplexityAsync(userStory);
        
        // Analyze complexity factors
        if (userStory.Description.ToLower().Contains("integration"))
            complexityFactors.Add("External system integration required");
        
        if (userStory.Description.ToLower().Contains("migration"))
            complexityFactors.Add("Data migration involved");
        
        if (userStory.Dependencies.Count > 0)
            complexityFactors.Add($"Has {userStory.Dependencies.Count} dependencies");

        // Analyze uncertainty factors
        if (userStory.Description.ToLower().Contains("research") || 
            userStory.Description.ToLower().Contains("investigate"))
            uncertaintyFactors.Add("Contains research/investigation work");

        var suggestedPoints = complexity switch
        {
            < 2.0 => 2,
            < 4.0 => 3,
            < 6.0 => 5,
            < 8.0 => 8,
            _ => 13
        };

        var approach = suggestedPoints > 8 
            ? "Consider breaking this story into smaller, more manageable pieces"
            : "Story size is manageable for a single sprint";

        return new StoryEstimationGuidance(
            SuggestedPoints: suggestedPoints,
            Reasoning: $"Based on complexity score of {complexity:F1}",
            ComplexityFactors: complexityFactors,
            UncertaintyFactors: uncertaintyFactors,
            RecommendedApproach: approach
        );
    }

    public async Task<bool> ValidateAcceptanceCriteriaAsync(List<AcceptanceCriterion> criteria)
    {
        if (!criteria.Any()) return false;

        return criteria.All(c => 
            !string.IsNullOrWhiteSpace(c.Given) &&
            !string.IsNullOrWhiteSpace(c.When) &&
            !string.IsNullOrWhiteSpace(c.Then) &&
            c.IsTestable);
    }

    public async Task<List<string>> DetectDependencyIssuesAsync(UserStory userStory, List<UserStory> relatedStories)
    {
        var issues = new List<string>();
        
        foreach (var dependency in userStory.Dependencies)
        {
            var dependentStory = relatedStories.FirstOrDefault(s => s.Id == dependency);
            if (dependentStory == null)
            {
                issues.Add($"Dependency '{dependency}' not found in current scope");
                continue;
            }

            // Check if dependent story has higher priority but is not ready
            if (dependentStory.Priority == "High" && dependentStory.StoryPoints == null)
            {
                issues.Add($"High priority dependency '{dependency}' is not estimated");
            }
        }

        return issues;
    }

    public async Task<double> CalculateStoryComplexityAsync(UserStory userStory)
    {
        var baseComplexity = 1.0;
        
        // Factor in description complexity
        var wordCount = userStory.Description.Split(' ').Length;
        var lengthFactor = Math.Min(wordCount / 50.0, 2.0); // Cap at 2x
        
        // Factor in acceptance criteria count
        var criteriaFactor = Math.Min(userStory.AcceptanceCriteria.Count / 3.0, 2.0);
        
        // Factor in dependencies
        var dependencyFactor = userStory.Dependencies.Count * 0.3;
        
        // Factor in metadata complexity indicators
        var metadataFactor = ComplexityWeights
            .Where(weight => userStory.Description.ToLower().Contains(weight.Key.Replace("_", " ")))
            .Sum(weight => weight.Value);

        var totalComplexity = baseComplexity + lengthFactor + criteriaFactor + dependencyFactor + metadataFactor;
        return Math.Min(totalComplexity, 10.0); // Cap at 10
    }

    private async Task<double> EvaluateIndependenceAsync(UserStory userStory)
    {
        var score = 1.0;
        
        // Reduce score based on dependencies
        score -= userStory.Dependencies.Count * 0.2;
        
        // Check for coupling indicators in description
        var couplingKeywords = new[] { "depends on", "requires", "after", "once", "when other" };
        foreach (var keyword in couplingKeywords)
        {
            if (userStory.Description.ToLower().Contains(keyword))
                score -= 0.15;
        }

        return Math.Max(0, score);
    }

    private async Task<double> EvaluateNegotiabilityAsync(UserStory userStory)
    {
        var score = 1.0;
        
        // Check for inflexible language
        var rigidKeywords = new[] { "must", "shall", "required", "mandatory", "exactly" };
        var rigidCount = rigidKeywords.Count(keyword => 
            userStory.Description.ToLower().Contains(keyword));
        
        score -= rigidCount * 0.1;
        
        // Positive indicators of negotiability
        var flexibleKeywords = new[] { "should", "could", "prefer", "ideally", "option" };
        var flexibleCount = flexibleKeywords.Count(keyword => 
            userStory.Description.ToLower().Contains(keyword));
        
        score += flexibleCount * 0.05;

        return Math.Max(0, Math.Min(1.0, score));
    }

    private async Task<double> EvaluateValueAsync(UserStory userStory)
    {
        var score = 0.5; // Base score
        
        // Check if 'So that' clause exists and is meaningful
        if (!string.IsNullOrWhiteSpace(userStory.SoThat))
        {
            score += 0.3;
            
            // Look for value indicators
            var valueKeywords = new[] { "increase", "improve", "reduce", "save", "enable", "enhance" };
            if (valueKeywords.Any(keyword => userStory.SoThat.ToLower().Contains(keyword)))
                score += 0.2;
        }

        return Math.Min(1.0, score);
    }

    private async Task<double> EvaluateEstimabilityAsync(UserStory userStory)
    {
        var score = 1.0;
        
        // Reduce score for vague terms
        var vageTerms = new[] { "some", "various", "multiple", "several", "many", "complex" };
        var vagueCount = vageTerms.Count(term => 
            userStory.Description.ToLower().Contains(term));
        
        score -= vagueCount * 0.15;
        
        // Reduce score if no acceptance criteria
        if (!userStory.AcceptanceCriteria.Any())
            score -= 0.3;

        return Math.Max(0, score);
    }

    private async Task<double> EvaluateSizeAsync(UserStory userStory)
    {
        if (userStory.StoryPoints == null) return 0.5;
        
        return userStory.StoryPoints.Value switch
        {
            <= 8 => 1.0,
            <= 13 => 0.7,
            <= 21 => 0.4,
            _ => 0.1
        };
    }

    private async Task<double> EvaluateTestabilityAsync(UserStory userStory)
    {
        if (!userStory.AcceptanceCriteria.Any()) return 0.0;
        
        var testableCount = userStory.AcceptanceCriteria.Count(ac => ac.IsTestable);
        return (double)testableCount / userStory.AcceptanceCriteria.Count;
    }

    private static double CalculateInvestScore(InvestCriteria invest)
    {
        return (invest.IndependentScore + invest.NegotiableScore + invest.ValuableScore + 
                invest.EstimableScore + invest.SmallScore + invest.TestableScore) / 6.0;
    }

    private static double CalculateReadinessScore(int blockingIssues, int minorIssues)
    {
        if (blockingIssues > 0) return 0.0;
        return Math.Max(0, 1.0 - (minorIssues * 0.1));
    }

    private static bool ContainsPassiveVoice(string text)
    {
        var passivePattern = @"\b(is|was|are|were|been|being)\s+\w+ed\b";
        return Regex.IsMatch(text, passivePattern, RegexOptions.IgnoreCase);
    }
}