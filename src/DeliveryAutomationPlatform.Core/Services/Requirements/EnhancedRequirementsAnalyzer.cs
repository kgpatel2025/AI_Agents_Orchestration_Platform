using DeliveryAutomationPlatform.Core.Models.Requirements;
using DeliveryAutomationPlatform.Core.Services;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace DeliveryAutomationPlatform.Core.Services.Requirements;

public class EnhancedRequirementsAnalyzer : IRequirementsAnalyzer
{
    private readonly IOrchestrationEngine _orchestrationEngine;
    private readonly DeliveryAutomationPlatform.Core.Services.IAzureDevOpsService _azureDevOpsService;
    private readonly IDocumentProcessor _documentProcessor;
    private readonly IConfluenceService _confluenceService;
    private readonly ILogger<EnhancedRequirementsAnalyzer> _logger;

    public EnhancedRequirementsAnalyzer(
        IOrchestrationEngine orchestrationEngine,
        DeliveryAutomationPlatform.Core.Services.IAzureDevOpsService azureDevOpsService,
        IDocumentProcessor documentProcessor,
        IConfluenceService confluenceService,
        ILogger<EnhancedRequirementsAnalyzer> logger)
    {
        _orchestrationEngine = orchestrationEngine;
        _azureDevOpsService = azureDevOpsService;
        _documentProcessor = documentProcessor;
        _confluenceService = confluenceService;
        _logger = logger;
    }

    public async Task<RequirementAnalysisResult> AnalyzeAsync(RequirementAnalysisRequest request)
    {
        _logger.LogInformation("Starting Enhanced Requirements Analysis for request {RequestId}", request.RequestId);

        // Start orchestration workflow with new local orchestration engine
        string workflowId;
        try
        {
            workflowId = await _orchestrationEngine.StartWorkflowAsync("RequirementAnalysis", request);
            _logger.LogInformation("Successfully started workflow {WorkflowId}", workflowId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to start orchestration workflow, using fallback workflow ID");
            workflowId = Guid.NewGuid().ToString();
        }

        var result = new RequirementAnalysisResult
        {
            WorkflowId = workflowId,
            AnalysisId = Guid.NewGuid().ToString(),
            Timestamp = DateTime.UtcNow,
            Status = AnalysisStatus.InProgress
        };

        try
        {
            _logger.LogInformation("Processing input for analysis");
            // Process document based on input type
            var extractedContent = await ProcessInputAsync(request);
            
            _logger.LogInformation("Running 5-category analysis");
            // Perform comprehensive analysis with 5 categories per specification
            var businessValueScore = await AnalyzeBusinessValueAsync(extractedContent);
            var clarityScore = await AnalyzeClarityAsync(extractedContent);
            var testabilityScore = await AnalyzeTestabilityAsync(extractedContent);
            var dependenciesScore = await AnalyzeDependenciesScoreAsync(extractedContent);
            var traceabilityScore = await AnalyzeTraceabilityAsync(extractedContent);
            var dependencyAnalysis = await AnalyzeDependenciesAsync(extractedContent);

            var categoryScores = new CategoryScores
            {
                BusinessValue = businessValueScore,
                Clarity = clarityScore,
                Testability = testabilityScore,
                Dependencies = dependenciesScore,
                Traceability = traceabilityScore
            };

            // Calculate overall quality score
            var overallScore = await CalculateOverallScoreAsync(categoryScores);

            // Generate recommendations
            var recommendations = await GenerateRecommendationsAsync(extractedContent, categoryScores);
            var gapAnalysis = await GenerateGapAnalysisAsync(extractedContent, categoryScores);

            // Build result
            result = result with
            {
                OverallQualityScore = overallScore,
                CategoryScores = categoryScores,
                GapAnalysis = gapAnalysis,
                Recommendations = recommendations,
                DependencyAnalysis = dependencyAnalysis,
                ProcessedContent = extractedContent,
                Status = AnalysisStatus.Completed
            };

            // Update Azure DevOps if work item provided
            if (!string.IsNullOrEmpty(request.AzureDevOpsWorkItemId))
            {
                await UpdateAzureDevOpsWorkItemAsync(request.AzureDevOpsWorkItemId, result);
            }

            // Publish completion event
            await _orchestrationEngine.PublishEventAsync(new RequirementAnalysisCompletedEvent
            {
                AnalysisId = result.AnalysisId,
                WorkflowId = workflowId,
                QualityScore = overallScore,
                ProjectId = request.ProjectId,
                CompletedAt = DateTime.UtcNow
            });

            _logger.LogInformation("Completed requirement analysis {AnalysisId} with score {Score}", 
                result.AnalysisId, overallScore);
        }
        catch (Exception ex)
        {
            result = result with { Status = AnalysisStatus.Failed, ErrorMessage = ex.Message };
            _logger.LogError(ex, "Failed to analyze requirement {AnalysisId}", result.AnalysisId);
        }

        return result;
    }

    private async Task<ExtractedContent> ProcessInputAsync(RequirementAnalysisRequest request)
    {
        return request.InputType switch
        {
            RequirementInputType.AzureDevOpsWorkItem => 
                await ExtractWorkItemContentAsync(request.AzureDevOpsWorkItemId!),
            RequirementInputType.Document => 
                await _documentProcessor.ProcessDocumentAsync(request.DocumentContent!, request.DocumentType!),
            RequirementInputType.ConfluencePage =>
                await _confluenceService.ExtractPageContentAsync(request.AzureDevOpsWorkItemId!), // Using same field for page ID
            RequirementInputType.Text => 
                new ExtractedContent 
                { 
                    RawText = request.TextContent!, 
                    RequirementSections = ParseTextSections(request.TextContent!),
                    Title = ExtractTitle(request.TextContent!),
                    Description = ExtractDescription(request.TextContent!),
                    AcceptanceCriteria = ExtractAcceptanceCriteria(request.TextContent!)
                },
            _ => throw new ArgumentException($"Unsupported input type: {request.InputType}")
        };
    }

    private List<RequirementSection> ParseTextSections(string text)
    {
        var sections = new List<RequirementSection>();
        
        // Parse user story format: "As a... I want... So that..."
        var userStoryMatch = Regex.Match(text, @"As a (.+?), I want (.+?) so that (.+?)(?:\.|$)", RegexOptions.IgnoreCase);
        if (userStoryMatch.Success)
        {
            sections.Add(new RequirementSection
            {
                Type = "UserStory",
                Content = userStoryMatch.Value,
                StartPosition = userStoryMatch.Index,
                EndPosition = userStoryMatch.Index + userStoryMatch.Length
            });
        }

        // Parse acceptance criteria
        var acceptanceCriteriaMatch = Regex.Match(text, @"(?:Acceptance Criteria|Given|When|Then)(.+?)(?:\n\n|$)", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        if (acceptanceCriteriaMatch.Success)
        {
            sections.Add(new RequirementSection
            {
                Type = "AcceptanceCriteria",
                Content = acceptanceCriteriaMatch.Value,
                StartPosition = acceptanceCriteriaMatch.Index,
                EndPosition = acceptanceCriteriaMatch.Index + acceptanceCriteriaMatch.Length
            });
        }

        return sections;
    }

    private static string ExtractTitle(string text)
    {
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        return lines.Length > 0 ? lines[0].Trim() : string.Empty;
    }

    private static string ExtractDescription(string text)
    {
        var userStoryMatch = Regex.Match(text, @"As a (.+?), I want (.+?) so that (.+?)(?:\.|$)", RegexOptions.IgnoreCase);
        return userStoryMatch.Success ? userStoryMatch.Value : text;
    }

    private static string ExtractAcceptanceCriteria(string text)
    {
        var acceptanceCriteriaMatch = Regex.Match(text, @"(?:Acceptance Criteria|Given|When|Then)(.+?)(?:\n\n|$)", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        return acceptanceCriteriaMatch.Success ? acceptanceCriteriaMatch.Value : string.Empty;
    }

    private static Task<double> AnalyzeBusinessValueAsync(ExtractedContent content)
    {
        // Business value analysis - check for business impact indicators
        double score = 100;
        
        var contentText = content.Description?.ToLower() ?? "";
        
        if (!contentText.Contains("business") && !contentText.Contains("value") && !contentText.Contains("benefit"))
        {
            score -= 40;
        }
        
        if (!contentText.Contains("user") && !contentText.Contains("customer") && !contentText.Contains("stakeholder"))
        {
            score -= 30;
        }
        
        return Task.FromResult(Math.Max(0, score));
    }

    private static Task<double> AnalyzeClarityAsync(ExtractedContent content)
    {
        double score = 1.0;
        
        var description = content.Description.ToLower();
        if (description.Contains("tbd") || description.Contains("to be decided")) score -= 0.3;
        if (description.Contains("maybe") || description.Contains("probably")) score -= 0.2;
        if (description.Length < 30) score -= 0.3;
        if (Regex.Matches(description, @"\b(unclear|vague|ambiguous)\b").Count > 0) score -= 0.2;
        
        return Task.FromResult(Math.Max(0, score) * 100);
    }

    private static Task<double> AnalyzeTestabilityAsync(ExtractedContent content)
    {
        double score = 1.0;
        
        if (string.IsNullOrWhiteSpace(content.AcceptanceCriteria)) score -= 0.4;
        if (!content.AcceptanceCriteria.ToLower().Contains("given") && 
            !content.AcceptanceCriteria.ToLower().Contains("when") && 
            !content.AcceptanceCriteria.ToLower().Contains("then")) score -= 0.3;
        if (content.AcceptanceCriteria.Length < 20) score -= 0.3;
        
        return Task.FromResult(Math.Max(0, score) * 100);
    }

    private static Task<double> AnalyzeDependenciesScoreAsync(ExtractedContent content)
    {
        var score = 90.0; // Start with high score
        var text = content.Description.ToLower();
        
        // Reduce score for external dependencies
        if (text.Contains("depends on") || text.Contains("requires")) score -= 15;
        if (text.Contains("integration") || text.Contains("external")) score -= 10;
        if (text.Contains("third-party") || text.Contains("api")) score -= 5;
        
        return Task.FromResult(Math.Max(0, score));
    }

    private static Task<double> AnalyzeTraceabilityAsync(ExtractedContent content)
    {
        var score = 70.0; // Start with medium score
        var text = $"{content.Title} {content.Description} {content.AcceptanceCriteria}".ToLower();
        
        // Check for traceability indicators
        if (text.Contains("epic") || text.Contains("story") || text.Contains("feature")) score += 10;
        if (text.Contains("requirement") || text.Contains("req-") || text.Contains("id:")) score += 15;
        if (text.Contains("trace") || text.Contains("link") || text.Contains("reference")) score += 10;
        if (text.Contains("parent") || text.Contains("child") || text.Contains("relates")) score += 5;
        
        return Task.FromResult(Math.Min(100, score));
    }

    private Task<DependencyAnalysis> AnalyzeDependenciesAsync(ExtractedContent content)
    {
        var dependencies = new List<string>();
        var circularDependencies = new List<string>();
        
        // Simple dependency detection based on keywords
        var text = content.Description.ToLower();
        if (text.Contains("depends on") || text.Contains("requires")) 
        {
            dependencies.Add("External dependency detected");
        }
        
        // Check for circular dependency (simplified)
        if (content.Title != null && dependencies.Contains(content.Title))
        {
            circularDependencies.Add(content.Title);
        }
        
        return Task.FromResult(new DependencyAnalysis
        {
            Dependencies = dependencies,
            CircularDependencies = circularDependencies,
            DependencyRiskScore = dependencies.Count * 10 + circularDependencies.Count * 50
        });
    }

    public async Task<List<string>> GenerateRecommendationsAsync(ExtractedContent content, CategoryScores scores)
    {
        var recommendations = new List<string>();
        
        if (scores.BusinessValue < 80)
        {
            recommendations.Add("Ensure all required sections are present: title, description, acceptance criteria, and business rules.");
        }
        
        if (scores.Clarity < 80)
        {
            recommendations.Add("Remove unclear language like 'TBD', 'maybe', or 'probably'. Be specific and precise.");
            recommendations.Add("Expand the description to provide more detail (aim for at least 100 words).");
        }
        
        if (scores.Testability < 80)
        {
            recommendations.Add("Add clear acceptance criteria using Given-When-Then format.");
            recommendations.Add("Ensure acceptance criteria are measurable and verifiable.");
        }
        
        if (scores.Dependencies < 80)
        {
            recommendations.Add("Review for conflicting or contradictory statements and resolve them.");
        }
        
        return recommendations;
    }

    public async Task<double> CalculateOverallScoreAsync(CategoryScores categoryScores)
    {
        // Weighted average - completeness and testability are more important
        var weights = new Dictionary<string, double>
        {
            ["BusinessValue"] = 0.25,
            ["Clarity"] = 0.20,
            ["Testability"] = 0.25,
            ["Dependencies"] = 0.15,
            ["Traceability"] = 0.15
        };
        
        var weightedScore = 
            categoryScores.BusinessValue * weights["BusinessValue"] +
            categoryScores.Clarity * weights["Clarity"] +
            categoryScores.Testability * weights["Testability"] +
            categoryScores.Dependencies * weights["Dependencies"] +
            categoryScores.Traceability * weights["Traceability"];
        
        return Math.Round(weightedScore, 2);
    }

    private async Task<ExtractedContent> ExtractWorkItemContentAsync(string workItemId)
    {
        var workItem = await _azureDevOpsService.GetWorkItemAsync(workItemId);
        if (workItem == null)
        {
            throw new ArgumentException($"Work item {workItemId} not found");
        }

        // Extract content from work item fields
        var title = workItem.Fields.TryGetValue("System.Title", out var titleValue) ? titleValue?.ToString() : string.Empty;
        var description = workItem.Fields.TryGetValue("System.Description", out var descValue) ? descValue?.ToString() : string.Empty;
        var acceptanceCriteria = workItem.Fields.TryGetValue("Microsoft.VSTS.Common.AcceptanceCriteria", out var acValue) ? acValue?.ToString() : string.Empty;

        return new ExtractedContent
        {
            Title = title ?? string.Empty,
            Description = description ?? string.Empty,
            AcceptanceCriteria = acceptanceCriteria ?? string.Empty,
            RawText = $"{title}\n{description}\n{acceptanceCriteria}",
            BusinessRules = new List<string>()
        };
    }

    private static async Task<List<string>> GenerateGapAnalysisAsync(ExtractedContent content, CategoryScores scores)
    {
        var gaps = new List<string>();
        
        if (string.IsNullOrWhiteSpace(content.Title))
            gaps.Add("Missing requirement title");
        
        if (string.IsNullOrWhiteSpace(content.Description))
            gaps.Add("Missing requirement description");
        
        if (string.IsNullOrWhiteSpace(content.AcceptanceCriteria))
            gaps.Add("Missing acceptance criteria");
        
        if (content.BusinessRules.Count == 0)
            gaps.Add("No business rules defined");
        
        if (scores.Clarity < 70)
            gaps.Add("Description lacks clarity and specificity");
        
        return gaps;
    }

    private async Task UpdateAzureDevOpsWorkItemAsync(string workItemId, RequirementAnalysisResult result)
    {
        try
        {
            await _azureDevOpsService.SyncWorkItemUpdatesAsync(workItemId, result);
            _logger.LogInformation("Updated Azure DevOps work item {WorkItemId} with analysis results", workItemId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update Azure DevOps work item {WorkItemId}", workItemId);
            // Don't fail the entire analysis if ADO update fails
        }
    }
}