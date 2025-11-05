using Microsoft.AspNetCore.Mvc;
using DeliveryAutomationPlatform.Core.Services.UserStories;
using DeliveryAutomationPlatform.Core.Models.UserStories;
using Microsoft.Extensions.Configuration;

namespace DeliveryAutomationPlatform.API.Controllers;

/// <summary>
/// User Story Quality Gate API Controller
/// Provides comprehensive INVEST criteria evaluation and sprint readiness assessment
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class UserStoriesController : ControllerBase
{
    private readonly IUserStoryQualityService _userStoryQualityService;
    private readonly ILogger<UserStoriesController> _logger;

    public UserStoriesController(
        IUserStoryQualityService userStoryQualityService,
        ILogger<UserStoriesController> logger)
    {
        _userStoryQualityService = userStoryQualityService;
        _logger = logger;
    }

    /// <summary>
    /// Validate user story for completeness and quality
    /// </summary>
    /// <param name="request">User story validation request</param>
    /// <returns>Complete validation result with INVEST scores and readiness assessment</returns>
    /// <response code="200">User story validated successfully</response>
    /// <response code="400">Invalid request data</response>
    /// <response code="500">Internal validation error</response>
    [HttpPost("validate")]
    [ProducesResponseType(typeof(UserStoryValidationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ValidateUserStory([FromBody] UserStoryValidationRequest request)
    {
        try
        {
            _logger.LogInformation("Starting user story validation for story {StoryId}", request.UserStory.Id);

            // Validate request
            if (request.UserStory == null)
            {
                return BadRequest(new ProblemDetails 
                { 
                    Title = "Invalid Request", 
                    Detail = "UserStory is required for validation" 
                });
            }

            if (string.IsNullOrWhiteSpace(request.UserStory.Title) && 
                string.IsNullOrWhiteSpace(request.UserStory.Description))
            {
                return BadRequest(new ProblemDetails 
                { 
                    Title = "Invalid Request", 
                    Detail = "User story must have either a title or description" 
                });
            }

            // Perform comprehensive validation
            var validationResult = await _userStoryQualityService.ValidateUserStoryAsync(request.UserStory);

            _logger.LogInformation("User story validation completed for {StoryId} with overall score {Score}", 
                request.UserStory.Id, validationResult.OverallScore);

            return Ok(validationResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to validate user story {StoryId}", request.UserStory?.Id);
            return StatusCode(500, new ProblemDetails 
            { 
                Title = "Validation Error", 
                Detail = "An error occurred while validating the user story" 
            });
        }
    }

    /// <summary>
    /// Evaluate user story against INVEST criteria
    /// </summary>
    /// <param name="request">INVEST evaluation request</param>
    /// <returns>Detailed INVEST criteria scores and feedback</returns>
    /// <response code="200">INVEST evaluation completed successfully</response>
    /// <response code="400">Invalid request data</response>
    /// <response code="500">Internal evaluation error</response>
    [HttpPost("evaluate-invest")]
    [ProducesResponseType(typeof(InvestCriteria), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> EvaluateInvestCriteria([FromBody] InvestEvaluationRequest request)
    {
        try
        {
            _logger.LogInformation("Starting INVEST evaluation for story {StoryId}", request.UserStory.Id);

            // Validate request
            if (request.UserStory == null)
            {
                return BadRequest(new ProblemDetails 
                { 
                    Title = "Invalid Request", 
                    Detail = "UserStory is required for INVEST evaluation" 
                });
            }

            // Perform INVEST criteria evaluation
            var investResult = await _userStoryQualityService.EvaluateInvestCriteriaAsync(request.UserStory);

            _logger.LogInformation("INVEST evaluation completed for {StoryId}", request.UserStory.Id);

            return Ok(investResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to evaluate INVEST criteria for story {StoryId}", request.UserStory?.Id);
            return StatusCode(500, new ProblemDetails 
            { 
                Title = "INVEST Evaluation Error", 
                Detail = "An error occurred while evaluating INVEST criteria" 
            });
        }
    }

    /// <summary>
    /// Assess sprint readiness for user story
    /// </summary>
    /// <param name="request">Sprint readiness assessment request</param>
    /// <returns>Sprint readiness assessment with blocking issues and recommendations</returns>
    /// <response code="200">Sprint readiness assessment completed successfully</response>
    /// <response code="400">Invalid request data</response>
    /// <response code="500">Internal assessment error</response>
    [HttpPost("assess-sprint-readiness")]
    [ProducesResponseType(typeof(SprintReadinessAssessment), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AssessSprintReadiness([FromBody] SprintReadinessRequest request)
    {
        try
        {
            _logger.LogInformation("Starting sprint readiness assessment for story {StoryId}", request.UserStory.Id);

            // Validate request
            if (request.UserStory == null)
            {
                return BadRequest(new ProblemDetails 
                { 
                    Title = "Invalid Request", 
                    Detail = "UserStory is required for sprint readiness assessment" 
                });
            }

            // Perform sprint readiness assessment
            var readinessResult = await _userStoryQualityService.AssessSprintReadinessAsync(request.UserStory);

            _logger.LogInformation("Sprint readiness assessment completed for {StoryId} - Ready: {IsReady}", 
                request.UserStory.Id, readinessResult.IsSprintReady);

            return Ok(readinessResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to assess sprint readiness for story {StoryId}", request.UserStory?.Id);
            return StatusCode(500, new ProblemDetails 
            { 
                Title = "Sprint Readiness Assessment Error", 
                Detail = "An error occurred while assessing sprint readiness" 
            });
        }
    }

    /// <summary>
    /// Get improvement suggestions for user story
    /// </summary>
    /// <param name="request">Improvement suggestions request</param>
    /// <returns>List of prioritized improvement suggestions</returns>
    /// <response code="200">Improvement suggestions generated successfully</response>
    /// <response code="400">Invalid request data</response>
    /// <response code="500">Internal suggestion generation error</response>
    [HttpPost("improvements")]
    [ProducesResponseType(typeof(List<UserStoryImprovement>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetImprovementSuggestions([FromBody] ImprovementSuggestionsRequest request)
    {
        try
        {
            _logger.LogInformation("Starting improvement suggestions for story {StoryId}", request.UserStory.Id);

            // Validate request
            if (request.UserStory == null)
            {
                return BadRequest(new ProblemDetails 
                { 
                    Title = "Invalid Request", 
                    Detail = "UserStory is required for improvement suggestions" 
                });
            }

            // Generate improvement suggestions
            var suggestions = await _userStoryQualityService.GetImprovementSuggestionsAsync(request.UserStory);

            _logger.LogInformation("Generated {Count} improvement suggestions for story {StoryId}", 
                suggestions.Count, request.UserStory.Id);

            return Ok(suggestions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate improvement suggestions for story {StoryId}", request.UserStory?.Id);
            return StatusCode(500, new ProblemDetails 
            { 
                Title = "Improvement Suggestions Error", 
                Detail = "An error occurred while generating improvement suggestions" 
            });
        }
    }

    /// <summary>
    /// Provide estimation guidance for user story
    /// </summary>
    /// <param name="request">Estimation guidance request</param>
    /// <returns>Estimation guidance with complexity analysis and recommendations</returns>
    /// <response code="200">Estimation guidance provided successfully</response>
    /// <response code="400">Invalid request data</response>
    /// <response code="500">Internal estimation error</response>
    [HttpPost("estimation-guidance")]
    [ProducesResponseType(typeof(StoryEstimationGuidance), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ProvideEstimationGuidance([FromBody] EstimationGuidanceRequest request)
    {
        try
        {
            _logger.LogInformation("Starting estimation guidance for story {StoryId}", request.UserStory.Id);

            // Validate request
            if (request.UserStory == null)
            {
                return BadRequest(new ProblemDetails 
                { 
                    Title = "Invalid Request", 
                    Detail = "UserStory is required for estimation guidance" 
                });
            }

            // Provide estimation guidance
            var guidance = await _userStoryQualityService.ProvideEstimationGuidanceAsync(request.UserStory);

            _logger.LogInformation("Estimation guidance provided for story {StoryId} - Suggested points: {Points}", 
                request.UserStory.Id, guidance.SuggestedPoints);

            return Ok(guidance);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to provide estimation guidance for story {StoryId}", request.UserStory?.Id);
            return StatusCode(500, new ProblemDetails 
            { 
                Title = "Estimation Guidance Error", 
                Detail = "An error occurred while providing estimation guidance" 
            });
        }
    }
}

// Request models for User Story API endpoints
public record UserStoryValidationRequest(UserStory UserStory);
public record InvestEvaluationRequest(UserStory UserStory);
public record SprintReadinessRequest(UserStory UserStory);
public record ImprovementSuggestionsRequest(UserStory UserStory);
public record EstimationGuidanceRequest(UserStory UserStory);