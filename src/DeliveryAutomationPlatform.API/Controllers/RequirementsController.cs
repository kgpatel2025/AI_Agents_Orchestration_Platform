using Microsoft.AspNetCore.Mvc;
using DeliveryAutomationPlatform.Core.Services.Requirements;
using DeliveryAutomationPlatform.Core.Models.Requirements;
using DeliveryAutomationPlatform.Core.Repositories;
using Microsoft.Extensions.Configuration;

namespace DeliveryAutomationPlatform.API.Controllers;

/// <summary>
/// Requirements Quality Analyzer API Controller
/// Provides comprehensive requirements analysis with 5-category scoring system
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class RequirementsController : ControllerBase
{
    private readonly IRequirementsAnalyzer _requirementsAnalyzer;
    private readonly IRequirementRepository _requirementRepository;
    private readonly IRequirementAnalysisResultRepository _analysisResultRepository;
    private readonly IConfiguration _configuration;
    private readonly ILogger<RequirementsController> _logger;

    public RequirementsController(
        IRequirementsAnalyzer requirementsAnalyzer,
        IRequirementRepository requirementRepository,
        IRequirementAnalysisResultRepository analysisResultRepository,
        IConfiguration configuration,
        ILogger<RequirementsController> logger)
    {
        _requirementsAnalyzer = requirementsAnalyzer;
        _requirementRepository = requirementRepository;
        _analysisResultRepository = analysisResultRepository;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Analyze requirements content for quality and provide comprehensive feedback
    /// </summary>
    /// <param name="request">Requirements analysis request with content and configuration</param>
    /// <returns>Detailed analysis result with 5-category scoring</returns>
    /// <response code="200">Analysis completed successfully</response>
    /// <response code="400">Invalid request or content</response>
    /// <response code="500">Internal analysis error</response>
    [HttpPost("analyze")]
    [ProducesResponseType(typeof(RequirementAnalysisResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AnalyzeRequirements([FromBody] RequirementAnalysisRequest request)
    {
        try
        {
            _logger.LogInformation("Starting requirements analysis for request {RequestId}", request.RequestId);

            // Validate request
            if (string.IsNullOrWhiteSpace(request.TextContent) && 
                request.DocumentContent == null && 
                string.IsNullOrWhiteSpace(request.AzureDevOpsWorkItemId))
            {
                return BadRequest(new ProblemDetails 
                { 
                    Title = "Invalid Request", 
                    Detail = "Must provide either TextContent, DocumentContent, or AzureDevOpsWorkItemId for analysis" 
                });
            }

            // Perform analysis using enterprise analyzer
            var analysisResult = await _requirementsAnalyzer.AnalyzeAsync(request);

            // Store analysis result for historical tracking
            await _analysisResultRepository.CreateAsync(analysisResult);

            _logger.LogInformation("Requirements analysis completed for request {RequestId} with overall score {Score}", 
                request.RequestId, analysisResult.OverallQualityScore);

            return Ok(analysisResult);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid analysis request {RequestId}", request.RequestId);
            return BadRequest(new ProblemDetails 
            { 
                Title = "Invalid Request", 
                Detail = ex.Message 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing requirements for request {RequestId}", request.RequestId);
            return StatusCode(500, new ProblemDetails 
            { 
                Title = "Analysis Error", 
                Detail = "An error occurred during requirements analysis" 
            });
        }
    }

    /// <summary>
    /// Get quality thresholds for different project types
    /// </summary>
    /// <param name="projectType">Type of project (agile, waterfall, enterprise)</param>
    /// <returns>Quality thresholds configuration for the project type</returns>
    /// <response code="200">Thresholds retrieved successfully</response>
    /// <response code="400">Invalid project type</response>
    [HttpGet("thresholds/{projectType}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public IActionResult GetQualityThresholds(string projectType)
    {
        try
        {
            _logger.LogInformation("Retrieving quality thresholds for project type {ProjectType}", projectType);

            var thresholds = projectType.ToLowerInvariant() switch
            {
                "agile" => new
                {
                    ProjectType = "agile",
                    MinimumOverallScore = 75.0,
                    CategoryThresholds = new
                    {
                        BusinessValue = 70.0,
                        Clarity = 75.0,
                        Testability = 80.0,
                        Dependencies = 65.0,
                        Traceability = 70.0
                    },
                    RequiredCategories = new[] { "BusinessValue", "Clarity", "Testability" },
                    RecommendedPractices = new[]
                    {
                        "Use user story format with clear acceptance criteria",
                        "Define measurable business value",
                        "Ensure testable conditions",
                        "Keep dependencies minimal and explicit"
                    }
                },
                "waterfall" => new
                {
                    ProjectType = "waterfall",
                    MinimumOverallScore = 85.0,
                    CategoryThresholds = new
                    {
                        BusinessValue = 80.0,
                        Clarity = 90.0,
                        Testability = 85.0,
                        Dependencies = 80.0,
                        Traceability = 90.0
                    },
                    RequiredCategories = new[] { "BusinessValue", "Clarity", "Testability", "Dependencies", "Traceability" },
                    RecommendedPractices = new[]
                    {
                        "Comprehensive documentation with detailed specifications",
                        "Complete dependency mapping",
                        "Full traceability matrix",
                        "Formal review and approval processes"
                    }
                },
                "enterprise" => new
                {
                    ProjectType = "enterprise",
                    MinimumOverallScore = 90.0,
                    CategoryThresholds = new
                    {
                        BusinessValue = 85.0,
                        Clarity = 95.0,
                        Testability = 90.0,
                        Dependencies = 85.0,
                        Traceability = 95.0
                    },
                    RequiredCategories = new[] { "BusinessValue", "Clarity", "Testability", "Dependencies", "Traceability" },
                    RecommendedPractices = new[]
                    {
                        "Enterprise-grade documentation standards",
                        "Comprehensive stakeholder analysis",
                        "Risk assessment and mitigation strategies",
                        "Complete audit trail and governance",
                        "Integration with enterprise architecture"
                    }
                },
                _ => null
            };

            if (thresholds == null)
            {
                return BadRequest(new ProblemDetails 
                { 
                    Title = "Invalid Project Type", 
                    Detail = $"Project type '{projectType}' is not supported. Supported types: agile, waterfall, enterprise" 
                });
            }

            return Ok(thresholds);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving thresholds for project type {ProjectType}", projectType);
            return StatusCode(500, new ProblemDetails 
            { 
                Title = "Configuration Error", 
                Detail = "An error occurred retrieving quality thresholds" 
            });
        }
    }

    /// <summary>
    /// Get historical trends and quality analysis for requirements
    /// </summary>
    /// <param name="request">Trend analysis request with project and date range</param>
    /// <returns>Historical trend data and quality metrics</returns>
    /// <response code="200">Trends retrieved successfully</response>
    /// <response code="400">Invalid request parameters</response>
    [HttpPost("trends")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetQualityTrends([FromBody] QualityTrendsRequest request)
    {
        try
        {
            _logger.LogInformation("Retrieving quality trends for project {ProjectId} from {StartDate} to {EndDate}", 
                request.ProjectId, request.StartDate, request.EndDate);

            // Validate date range
            if (request.StartDate >= request.EndDate)
            {
                return BadRequest(new ProblemDetails 
                { 
                    Title = "Invalid Date Range", 
                    Detail = "StartDate must be before EndDate" 
                });
            }

            // Get historical analysis data
            var trendData = await _analysisResultRepository.GetTrendDataAsync(
                request.ProjectId, request.StartDate, request.EndDate);

            // Calculate trend metrics
            var trends = CalculateTrendMetrics(trendData, request);

            return Ok(trends);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving quality trends for project {ProjectId}", request.ProjectId);
            return StatusCode(500, new ProblemDetails 
            { 
                Title = "Trend Analysis Error", 
                Detail = "An error occurred retrieving quality trends" 
            });
        }
    }

    /// <summary>
    /// Get available requirement templates for standardization
    /// </summary>
    /// <param name="category">Optional template category filter</param>
    /// <returns>List of available requirement templates</returns>
    /// <response code="200">Templates retrieved successfully</response>
    [HttpGet("templates")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetRequirementTemplates([FromQuery] string? category = null)
    {
        try
        {
            _logger.LogInformation("Retrieving requirement templates for category {Category}", category ?? "all");

            var templates = GetAvailableTemplates(category);

            return Ok(new
            {
                Category = category ?? "all",
                Templates = templates,
                Count = templates.Count(),
                LastUpdated = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving requirement templates for category {Category}", category);
            return StatusCode(500, new ProblemDetails 
            { 
                Title = "Template Error", 
                Detail = "An error occurred retrieving requirement templates" 
            });
        }
    }

    /// <summary>
    /// Improve requirement language using AI suggestions
    /// </summary>
    /// <param name="request">Language improvement request with content and preferences</param>
    /// <returns>Improved requirement text with AI suggestions</returns>
    /// <response code="200">Language improved successfully</response>
    /// <response code="400">Invalid request content</response>
    [HttpPost("improve-language")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ImproveLanguage([FromBody] LanguageImprovementRequest request)
    {
        try
        {
            _logger.LogInformation("Improving language for requirement content of {Length} characters", 
                request.Content?.Length ?? 0);

            if (string.IsNullOrWhiteSpace(request.Content))
            {
                return BadRequest(new ProblemDetails 
                { 
                    Title = "Invalid Content", 
                    Detail = "Content is required for language improvement" 
                });
            }

            // Generate AI-enhanced suggestions (placeholder for future AI integration)
            var improvements = await GenerateLanguageImprovements(request);

            return Ok(improvements);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error improving language for requirement content");
            return StatusCode(500, new ProblemDetails 
            { 
                Title = "Language Improvement Error", 
                Detail = "An error occurred improving requirement language" 
            });
        }
    }

    #region Private Helper Methods

    private object CalculateTrendMetrics(IEnumerable<RequirementAnalysisResult> trendData, QualityTrendsRequest request)
    {
        var data = trendData.ToList();
        
        if (!data.Any())
        {
            return new
            {
                ProjectId = request.ProjectId,
                DateRange = new { request.StartDate, request.EndDate },
                Summary = new
                {
                    TotalAnalyses = 0,
                    AverageQualityScore = 0.0,
                    QualityTrend = "No Data"
                },
                CategoryTrends = new object[0],
                Timeline = new object[0]
            };
        }

        // Calculate trends
        var averageScore = data.Average(d => d.OverallQualityScore);
        var firstHalfAvg = data.Take(data.Count / 2).Average(d => d.OverallQualityScore);
        var secondHalfAvg = data.Skip(data.Count / 2).Average(d => d.OverallQualityScore);
        var trend = secondHalfAvg > firstHalfAvg ? "Improving" : secondHalfAvg < firstHalfAvg ? "Declining" : "Stable";

        return new
        {
            ProjectId = request.ProjectId,
            DateRange = new { request.StartDate, request.EndDate },
            Summary = new
            {
                TotalAnalyses = data.Count,
                AverageQualityScore = Math.Round(averageScore, 2),
                QualityTrend = trend,
                TrendDirection = Math.Round(secondHalfAvg - firstHalfAvg, 2)
            },
            CategoryTrends = new[]
            {
                new { Category = "BusinessValue", Average = Math.Round(data.Average(d => d.CategoryScores.BusinessValue), 2) },
                new { Category = "Clarity", Average = Math.Round(data.Average(d => d.CategoryScores.Clarity), 2) },
                new { Category = "Testability", Average = Math.Round(data.Average(d => d.CategoryScores.Testability), 2) },
                new { Category = "Dependencies", Average = Math.Round(data.Average(d => d.CategoryScores.Dependencies), 2) },
                new { Category = "Traceability", Average = Math.Round(data.Average(d => d.CategoryScores.Traceability), 2) }
            },
            Timeline = data.GroupBy(d => d.Timestamp.Date)
                          .Select(g => new 
                          { 
                              Date = g.Key, 
                              AverageScore = Math.Round(g.Average(x => x.OverallQualityScore), 2),
                              Count = g.Count()
                          })
                          .OrderBy(x => x.Date)
        };
    }

    private IEnumerable<object> GetAvailableTemplates(string? category)
    {
        var allTemplates = new[]
        {
            new
            {
                Id = "user-story-template",
                Name = "User Story Template",
                Category = "agile",
                Description = "Standard user story format with acceptance criteria",
                Template = "As a [user type], I want [functionality] so that [benefit/value].\n\nAcceptance Criteria:\n- [ ] [Specific measurable condition]\n- [ ] [Another testable condition]\n- [ ] [Edge case or error handling]",
                Tags = new[] { "agile", "user-story", "scrum" }
            },
            new
            {
                Id = "functional-requirement-template",
                Name = "Functional Requirement Template",
                Category = "waterfall",
                Description = "Detailed functional requirement specification",
                Template = "FR-[ID]: [Requirement Title]\n\nDescription:\n[Detailed description of the functional requirement]\n\nPreconditions:\n[What must be true before this function executes]\n\nInputs:\n[Data or conditions required]\n\nProcessing:\n[Steps or logic to be performed]\n\nOutputs:\n[Expected results or data produced]\n\nPost-conditions:\n[State after successful execution]",
                Tags = new[] { "waterfall", "functional", "detailed" }
            },
            new
            {
                Id = "epic-template",
                Name = "Epic Template",
                Category = "agile",
                Description = "High-level epic with themes and objectives",
                Template = "Epic: [Epic Name]\n\nTheme: [Business theme or objective]\n\nDescription:\n[High-level description of the epic and its purpose]\n\nBusiness Value:\n[Clear statement of business value and impact]\n\nUser Personas:\n[Primary users or stakeholders affected]\n\nAcceptance Criteria:\n[High-level conditions for epic completion]\n\nUser Stories:\n[List of constituent user stories]",
                Tags = new[] { "agile", "epic", "high-level" }
            },
            new
            {
                Id = "non-functional-requirement-template",
                Name = "Non-Functional Requirement Template",
                Category = "enterprise",
                Description = "Non-functional requirement with measurable criteria",
                Template = "NFR-[ID]: [Requirement Title]\n\nType: [Performance/Security/Usability/Reliability/etc.]\n\nDescription:\n[Detailed description of the non-functional requirement]\n\nMeasurable Criteria:\n[Specific, measurable criteria for success]\n\nTest Method:\n[How this requirement will be verified]\n\nPriority: [High/Medium/Low]\n\nConstraints:\n[Any limitations or constraints]",
                Tags = new[] { "enterprise", "non-functional", "quality" }
            }
        };

        return string.IsNullOrWhiteSpace(category)
            ? allTemplates
            : allTemplates.Where(t => t.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<object> GenerateLanguageImprovements(LanguageImprovementRequest request)
    {
        // Placeholder for future AI integration with Claude/OpenAI
        // For now, provide rule-based improvements
        
        var improvements = new List<object>();
        var content = request.Content!;

        // Check for common improvement patterns
        if (!content.Contains("acceptance criteria", StringComparison.OrdinalIgnoreCase))
        {
            improvements.Add(new
            {
                Type = "MissingElement",
                Suggestion = "Consider adding acceptance criteria to make the requirement more testable",
                Priority = "High",
                Example = "Acceptance Criteria:\n- [ ] System responds within 2 seconds\n- [ ] Error messages are user-friendly"
            });
        }

        if (content.Split(' ').Length > 100)
        {
            improvements.Add(new
            {
                Type = "Clarity",
                Suggestion = "Consider breaking this requirement into smaller, more focused requirements",
                Priority = "Medium",
                Reason = "Requirements over 100 words may be too complex"
            });
        }

        // Add AI integration placeholder
        improvements.Add(new
        {
            Type = "AIIntegration",
            Suggestion = "AI-powered language improvement will be available when Claude/OpenAI integration is configured",
            Priority = "Info",
            Status = "Coming Soon"
        });

        return new
        {
            OriginalContent = request.Content,
            ImprovementSuggestions = improvements,
            OverallScore = CalculateContentScore(content),
            NextSteps = new[]
            {
                "Apply suggested improvements",
                "Run analysis again to measure improvement",
                "Consider using requirement templates for consistency"
            },
            AIIntegrationStatus = "Ready for Claude/OpenAI configuration"
        };
    }

    private double CalculateContentScore(string content)
    {
        double score = 50.0; // Base score

        // Simple scoring logic (to be enhanced with AI)
        if (content.Contains("acceptance criteria", StringComparison.OrdinalIgnoreCase)) score += 20;
        if (content.Contains("as a", StringComparison.OrdinalIgnoreCase)) score += 15;
        if (content.Contains("so that", StringComparison.OrdinalIgnoreCase)) score += 15;
        if (content.Length > 50 && content.Length < 200) score += 10;

        return Math.Min(score, 100.0);
    }

    #endregion
}

#region Request/Response Models

public record QualityTrendsRequest
{
    public string ProjectId { get; init; } = string.Empty;
    public DateTime StartDate { get; init; }
    public DateTime EndDate { get; init; }
    public string? MetricType { get; init; }
}

public record LanguageImprovementRequest
{
    public string? Content { get; init; }
    public string? RequirementType { get; init; }
    public string? ProjectType { get; init; }
    public Dictionary<string, object> Preferences { get; init; } = new();
}

#endregion