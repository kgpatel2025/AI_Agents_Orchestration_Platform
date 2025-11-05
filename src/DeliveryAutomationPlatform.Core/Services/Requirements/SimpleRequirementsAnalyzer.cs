using DeliveryAutomationPlatform.Core.Models.Requirements;
using DeliveryAutomationPlatform.Core.Services;
using Microsoft.Extensions.Logging;

namespace DeliveryAutomationPlatform.Core.Services.Requirements;

/// <summary>
/// Simple requirements analyzer implementation for testing - follows specification with 5 categories
/// </summary>
public class SimpleRequirementsAnalyzer : IRequirementsAnalyzer
{
    private readonly ILogger<SimpleRequirementsAnalyzer> _logger;

    public SimpleRequirementsAnalyzer(ILogger<SimpleRequirementsAnalyzer> logger)
    {
        _logger = logger;
    }

    public async Task<RequirementAnalysisResult> AnalyzeAsync(RequirementAnalysisRequest request)
    {
        _logger.LogInformation("Analyzing requirement request: {RequestId}", request.RequestId);

        try
        {
            // Extract content from the request
            string content = string.Empty;
            if (!string.IsNullOrWhiteSpace(request.TextContent))
            {
                content = request.TextContent;
            }
            else if (request.DocumentContent != null)
            {
                // For simplicity, we'll assume document processing returns basic text
                content = "Document content processed";
            }

            if (string.IsNullOrWhiteSpace(content))
            {
                return new RequirementAnalysisResult
                {
                    AnalysisId = Guid.NewGuid().ToString(),
                    WorkflowId = request.RequestId,
                    Timestamp = DateTime.UtcNow,
                    OverallQualityScore = 0,
                    CategoryScores = new CategoryScores(),
                    Issues = new List<string> { "No content provided for analysis" },
                    Recommendations = new List<string> { "Provide requirement content for analysis" },
                    Status = AnalysisStatus.Failed,
                    ErrorMessage = "No content provided for analysis",
                    Metadata = new Dictionary<string, object>()
                };
            }

            // Simple analysis for all 5 categories per specification
            var issues = new List<string>();
            var recommendations = new List<string>();
            
            // Initialize scores
            double businessValueScore = 100;
            double clarityScore = 100;
            double testabilityScore = 100;
            double dependenciesScore = 100;
            double traceabilityScore = 100;

            // Basic content analysis
            var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            var wordCount = content.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

            // Business Value Analysis
            if (!content.ToLower().Contains("business") && !content.ToLower().Contains("value") && !content.ToLower().Contains("benefit"))
            {
                issues.Add("Business value not clearly defined");
                businessValueScore -= 30;
                recommendations.Add("Define clear business value and expected outcomes");
            }

            // Clarity Analysis
            if (wordCount < 10)
            {
                issues.Add("Content is too brief");
                clarityScore -= 30;
                recommendations.Add("Provide more detailed description");
            }

            if (content.Contains("?"))
            {
                issues.Add("Content contains questions which may indicate ambiguity");
                clarityScore -= 10;
                recommendations.Add("Replace questions with clear statements");
            }

            // Testability Analysis
            if (!content.ToLower().Contains("criteria") && !content.ToLower().Contains("test") && !content.ToLower().Contains("verify"))
            {
                issues.Add("No testability criteria defined");
                testabilityScore -= 40;
                recommendations.Add("Add acceptance criteria to make the requirement testable");
            }

            // Dependencies Analysis
            var hasExternalReferences = content.ToLower().Contains("depend") || content.ToLower().Contains("require") || content.ToLower().Contains("integrate");
            if (hasExternalReferences)
            {
                dependenciesScore -= 10;
                recommendations.Add("Review and document dependencies clearly");
            }

            // Traceability Analysis
            if (!content.ToLower().Contains("user") && !content.ToLower().Contains("stakeholder") && !content.ToLower().Contains("business"))
            {
                issues.Add("Source/stakeholder not clearly identified");
                traceabilityScore -= 15;
                recommendations.Add("Identify the source or stakeholder for this requirement");
            }

            // Ensure scores don't go below 0
            businessValueScore = Math.Max(0, businessValueScore);
            clarityScore = Math.Max(0, clarityScore);
            testabilityScore = Math.Max(0, testabilityScore);
            dependenciesScore = Math.Max(0, dependenciesScore);
            traceabilityScore = Math.Max(0, traceabilityScore);

            // Calculate overall score using the 5 categories
            var categoryScores = new CategoryScores
            {
                BusinessValue = businessValueScore,
                Clarity = clarityScore,
                Testability = testabilityScore,
                Dependencies = dependenciesScore,
                Traceability = traceabilityScore
            };

            var overallScore = await CalculateOverallScoreAsync(categoryScores);

            return new RequirementAnalysisResult
            {
                AnalysisId = Guid.NewGuid().ToString(),
                WorkflowId = request.RequestId,
                Timestamp = DateTime.UtcNow,
                OverallQualityScore = overallScore,
                CategoryScores = categoryScores,
                Issues = issues,
                Recommendations = recommendations,
                Status = AnalysisStatus.Completed,
                Metadata = new Dictionary<string, object>
                {
                    { "AnalyzerVersion", "1.0.0" },
                    { "AnalysisType", "Simple" },
                    { "ProcessingTimeMs", 100 },
                    { "CategoriesEvaluated", 5 },
                    { "WordCount", wordCount },
                    { "LineCount", lines.Length }
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing requirement {RequestId}", request.RequestId);
            
            return new RequirementAnalysisResult
            {
                AnalysisId = Guid.NewGuid().ToString(),
                WorkflowId = request.RequestId,
                Timestamp = DateTime.UtcNow,
                OverallQualityScore = 0,
                CategoryScores = new CategoryScores(),
                Issues = new List<string> { $"Analysis failed: {ex.Message}" },
                Recommendations = new List<string> { "Please try the analysis again" },
                Status = AnalysisStatus.Failed,
                ErrorMessage = ex.Message,
                Metadata = new Dictionary<string, object>()
            };
        }
    }

    public Task<bool> ValidateRequestAsync(RequirementAnalysisRequest request)
    {
        var isValid = !string.IsNullOrWhiteSpace(request.RequestId) &&
                     (!string.IsNullOrWhiteSpace(request.TextContent) || request.DocumentContent != null);
        
        return Task.FromResult(isValid);
    }

    public Task<List<string>> GenerateRecommendationsAsync(ExtractedContent content, CategoryScores scores)
    {
        var recommendations = new List<string>();

        // Generate recommendations based on scores per specification
        if (scores.BusinessValue < 70)
        {
            recommendations.Add("Consider clarifying the business value and impact of this requirement");
            recommendations.Add("Define clear success metrics and expected outcomes");
        }

        if (scores.Clarity < 70)
        {
            recommendations.Add("Consider making the requirement more clear and specific");
            recommendations.Add("Use concrete language and avoid ambiguous terms");
        }

        if (scores.Testability < 70)
        {
            recommendations.Add("Add acceptance criteria to make the requirement testable");
            recommendations.Add("Define measurable outcomes and verification criteria");
        }

        if (scores.Dependencies < 70)
        {
            recommendations.Add("Review and clearly document all dependencies");
            recommendations.Add("Ensure dependency relationships are well-defined");
        }

        if (scores.Traceability < 70)
        {
            recommendations.Add("Improve traceability to business objectives and user needs");
            recommendations.Add("Link requirement to specific business goals or user stories");
        }

        // Default recommendations if scores are good
        if (recommendations.Count == 0)
        {
            recommendations.Add("Requirement quality looks good across all categories");
            recommendations.Add("Consider peer review for additional validation");
        }

        return Task.FromResult(recommendations);
    }

    public Task<double> CalculateOverallScoreAsync(CategoryScores categoryScores)
    {
        // Weighted average calculation per specification
        var weights = new Dictionary<string, double>
        {
            { "BusinessValue", 0.25 },
            { "Clarity", 0.25 },
            { "Testability", 0.20 },
            { "Dependencies", 0.15 },
            { "Traceability", 0.15 }
        };

        var overallScore = (categoryScores.BusinessValue * weights["BusinessValue"]) +
                          (categoryScores.Clarity * weights["Clarity"]) +
                          (categoryScores.Testability * weights["Testability"]) +
                          (categoryScores.Dependencies * weights["Dependencies"]) +
                          (categoryScores.Traceability * weights["Traceability"]);

        return Task.FromResult(Math.Round(overallScore, 2));
    }
}