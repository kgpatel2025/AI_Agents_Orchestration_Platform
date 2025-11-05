using Microsoft.AspNetCore.Mvc;
using DeliveryAutomationPlatform.Core.Models.AI;
using DeliveryAutomationPlatform.Core.Services.AI;

namespace DeliveryAutomationPlatform.API.Controllers;

/// <summary>
/// REST API endpoints for AI-powered workflow automation and requirement analysis
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AiController : ControllerBase
{
    private readonly ILogger<AiController> _logger;
    private readonly IAiWorkflowEngine _aiWorkflowEngine;

    public AiController(
        ILogger<AiController> logger,
        IAiWorkflowEngine aiWorkflowEngine)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _aiWorkflowEngine = aiWorkflowEngine ?? throw new ArgumentNullException(nameof(aiWorkflowEngine));
    }

    /// <summary>
    /// Analyze requirement quality using AI-powered analysis
    /// </summary>
    /// <param name="request">Requirement analysis request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>AI-powered requirement analysis result</returns>
    [HttpPost("analyze-requirement")]
    [ProducesResponseType(typeof(AiRequirementAnalysisResult), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 500)]
    public async Task<IActionResult> AnalyzeRequirement(
        [FromBody] AiRequirementAnalysisRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Received AI requirement analysis request for type: {RequirementType}", 
            request.RequirementType ?? "Unknown");

        try
        {
            if (string.IsNullOrWhiteSpace(request.RequirementText))
            {
                return BadRequest("Requirement text is required");
            }

            var result = await _aiWorkflowEngine.AnalyzeRequirementAsync(request, cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid request for requirement analysis");
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "AI provider not available for requirement analysis");
            return StatusCode(503, "AI service temporarily unavailable");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during AI requirement analysis");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Improve user story quality using AI-powered enhancement
    /// </summary>
    /// <param name="request">User story improvement request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>AI-enhanced user story with INVEST analysis</returns>
    [HttpPost("improve-user-story")]
    [ProducesResponseType(typeof(AiUserStoryImprovementResult), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 500)]
    public async Task<IActionResult> ImproveUserStory(
        [FromBody] AiUserStoryImprovementRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Received AI user story improvement request");

        try
        {
            if (string.IsNullOrWhiteSpace(request.UserStoryText))
            {
                return BadRequest("User story text is required");
            }

            var result = await _aiWorkflowEngine.ImproveUserStoryAsync(request, cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid request for user story improvement");
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "AI provider not available for user story improvement");
            return StatusCode(503, "AI service temporarily unavailable");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during AI user story improvement");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Generate comprehensive test cases using AI automation
    /// </summary>
    /// <param name="request">Test case generation request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>AI-generated test cases with coverage analysis</returns>
    [HttpPost("generate-test-cases")]
    [ProducesResponseType(typeof(AiTestCaseGenerationResult), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 500)]
    public async Task<IActionResult> GenerateTestCases(
        [FromBody] AiTestCaseGenerationRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Received AI test case generation request for {TestCaseCount} test cases", 
            request.TestCaseCount);

        try
        {
            if (string.IsNullOrWhiteSpace(request.RequirementText))
            {
                return BadRequest("Requirement text is required");
            }

            if (request.TestCaseCount <= 0 || request.TestCaseCount > 50)
            {
                return BadRequest("Test case count must be between 1 and 50");
            }

            var result = await _aiWorkflowEngine.GenerateTestCasesAsync(request, cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid request for test case generation");
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "AI provider not available for test case generation");
            return StatusCode(503, "AI service temporarily unavailable");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during AI test case generation");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Execute complex AI workflows for end-to-end automation
    /// </summary>
    /// <param name="request">Workflow execution request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Workflow execution result with step-by-step progress</returns>
    [HttpPost("execute-workflow")]
    [ProducesResponseType(typeof(AiWorkflowExecutionResult), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 500)]
    public async Task<IActionResult> ExecuteWorkflow(
        [FromBody] AiWorkflowExecutionRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Received AI workflow execution request for type: {WorkflowType}", 
            request.WorkflowType);

        try
        {
            if (string.IsNullOrWhiteSpace(request.WorkflowType))
            {
                return BadRequest("Workflow type is required");
            }

            if (request.InputData == null || !request.InputData.Any())
            {
                return BadRequest("Input data is required");
            }

            var result = await _aiWorkflowEngine.ExecuteWorkflowAsync(request, cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid request for workflow execution");
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "AI provider not available for workflow execution");
            return StatusCode(503, "AI service temporarily unavailable");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during AI workflow execution");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Get available AI providers and their capabilities
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of available AI providers with status</returns>
    [HttpGet("providers")]
    [ProducesResponseType(typeof(List<AiProviderInfo>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 500)]
    public async Task<IActionResult> GetAvailableProviders(
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Received request for available AI providers");

        try
        {
            var providers = await _aiWorkflowEngine.GetAvailableProvidersAsync(cancellationToken);

            return Ok(providers);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error getting AI providers");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Get detailed status of AI providers
    /// </summary>
    /// <param name="providerId">Optional specific provider ID to check</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Detailed provider status information</returns>
    [HttpGet("providers/status")]
    [ProducesResponseType(typeof(List<AiProviderStatus>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 500)]
    public async Task<IActionResult> GetProviderStatus(
        [FromQuery] string? providerId = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Received request for AI provider status: {ProviderId}", providerId ?? "all");

        try
        {
            var statuses = await _aiWorkflowEngine.GetProviderStatusAsync(providerId, cancellationToken);

            return Ok(statuses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error getting AI provider status");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Get supported workflow types for AI automation
    /// </summary>
    /// <returns>List of supported workflow types with descriptions</returns>
    [HttpGet("workflows")]
    [ProducesResponseType(typeof(List<AiWorkflowType>), 200)]
    public IActionResult GetSupportedWorkflows()
    {
        _logger.LogDebug("Received request for supported AI workflows");

        var workflows = new List<AiWorkflowType>
        {
            new()
            {
                Name = "full-requirement-analysis",
                DisplayName = "Full Requirement Analysis",
                Description = "Comprehensive AI-powered analysis of requirement quality, clarity, and completeness",
                RequiredInputs = new List<string> { "requirement", "type", "projectContext" },
                EstimatedDuration = TimeSpan.FromMinutes(2)
            },
            new()
            {
                Name = "story-to-tests",
                DisplayName = "User Story to Test Cases",
                Description = "Convert user stories into comprehensive test cases with INVEST analysis",
                RequiredInputs = new List<string> { "userStory", "projectContext" },
                EstimatedDuration = TimeSpan.FromMinutes(3)
            },
            new()
            {
                Name = "requirement-enhancement",
                DisplayName = "Requirement Enhancement",
                Description = "AI-powered enhancement of requirement text for better clarity and testability",
                RequiredInputs = new List<string> { "requirement", "type", "projectContext" },
                EstimatedDuration = TimeSpan.FromMinutes(1)
            }
        };

        return Ok(workflows);
    }

    /// <summary>
    /// Health check endpoint for AI services
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Health status of AI integration</returns>
    [HttpGet("health")]
    [ProducesResponseType(typeof(AiHealthStatus), 200)]
    [ProducesResponseType(typeof(AiHealthStatus), 503)]
    public async Task<IActionResult> HealthCheck(
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Received AI health check request");

        try
        {
            var providers = await _aiWorkflowEngine.GetProviderStatusAsync(cancellationToken: cancellationToken);
            var healthyProviders = providers.Count(p => p.IsHealthy);
            var totalProviders = providers.Count;

            var health = new AiHealthStatus
            {
                IsHealthy = healthyProviders > 0,
                TotalProviders = totalProviders,
                HealthyProviders = healthyProviders,
                LastCheck = DateTime.UtcNow,
                Message = healthyProviders > 0 
                    ? $"{healthyProviders}/{totalProviders} providers healthy"
                    : "No healthy AI providers available"
            };

            if (health.IsHealthy)
            {
                return Ok(health);
            }
            else
            {
                return StatusCode(503, health);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during AI health check");
            
            var errorHealth = new AiHealthStatus
            {
                IsHealthy = false,
                TotalProviders = 0,
                HealthyProviders = 0,
                LastCheck = DateTime.UtcNow,
                Message = $"Health check failed: {ex.Message}"
            };

            return StatusCode(503, errorHealth);
        }
    }
}

/// <summary>
/// AI workflow type information
/// </summary>
public class AiWorkflowType
{
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string> RequiredInputs { get; set; } = new();
    public TimeSpan EstimatedDuration { get; set; }
}

/// <summary>
/// AI service health status
/// </summary>
public class AiHealthStatus
{
    public bool IsHealthy { get; set; }
    public int TotalProviders { get; set; }
    public int HealthyProviders { get; set; }
    public DateTime LastCheck { get; set; }
    public string Message { get; set; } = string.Empty;
}