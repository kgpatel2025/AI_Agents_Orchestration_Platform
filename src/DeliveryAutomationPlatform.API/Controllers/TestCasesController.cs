using Microsoft.AspNetCore.Mvc;
using DeliveryAutomationPlatform.Core.Services.Testing;
using DeliveryAutomationPlatform.Core.Models.Testing;
using DeliveryAutomationPlatform.Core.Models.UserStories;

namespace DeliveryAutomationPlatform.API.Controllers;

/// <summary>
/// Test Case Auto-Generator API Controller
/// Provides comprehensive test generation with Playwright integration and multiple test types
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class TestCasesController : ControllerBase
{
    private readonly ITestCaseGeneratorService _testCaseGeneratorService;
    private readonly IPlaywrightTestGenerator _playwrightTestGenerator;
    private readonly ILogger<TestCasesController> _logger;

    public TestCasesController(
        ITestCaseGeneratorService testCaseGeneratorService,
        IPlaywrightTestGenerator playwrightTestGenerator,
        ILogger<TestCasesController> logger)
    {
        _testCaseGeneratorService = testCaseGeneratorService;
        _playwrightTestGenerator = playwrightTestGenerator;
        _logger = logger;
    }

    /// <summary>
    /// Generate comprehensive test cases from requirements
    /// </summary>
    /// <param name="request">Test generation request with requirements and options</param>
    /// <returns>Complete test generation result with multiple test types</returns>
    /// <response code="200">Test cases generated successfully</response>
    /// <response code="400">Invalid request data</response>
    /// <response code="500">Internal generation error</response>
    [HttpPost("generate")]
    [ProducesResponseType(typeof(TestGenerationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GenerateTestCases([FromBody] TestGenerationRequest request)
    {
        try
        {
            _logger.LogInformation("Generating test cases for requirement {RequirementId}", request.RequirementId);

            // Validate request
            if (string.IsNullOrEmpty(request.RequirementId) || string.IsNullOrEmpty(request.RequirementText))
            {
                return BadRequest(new ProblemDetails 
                { 
                    Title = "Invalid Request", 
                    Detail = "RequirementId and RequirementText are required" 
                });
            }

            var result = await _testCaseGeneratorService.GenerateTestCasesAsync(request);

            _logger.LogInformation("Successfully generated {TestCount} test cases for requirement {RequirementId}", 
                result.GeneratedTests.Count, request.RequirementId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating test cases for requirement {RequirementId}", request.RequirementId);
            return StatusCode(500, new ProblemDetails 
            { 
                Title = "Test Generation Error",
                Detail = "An error occurred while generating test cases"
            });
        }
    }

    /// <summary>
    /// Generate unit tests specifically
    /// </summary>
    /// <param name="request">Unit test generation request</param>
    /// <returns>Generated unit test cases</returns>
    /// <response code="200">Unit tests generated successfully</response>
    /// <response code="400">Invalid request data</response>
    /// <response code="500">Internal generation error</response>
    [HttpPost("generate/unit")]
    [ProducesResponseType(typeof(List<TestCase>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GenerateUnitTests([FromBody] UnitTestGenerationRequest request)
    {
        try
        {
            _logger.LogInformation("Generating unit tests for requirement {RequirementId}", request.RequirementId);

            if (string.IsNullOrEmpty(request.RequirementId) || string.IsNullOrEmpty(request.RequirementText))
            {
                return BadRequest(new ProblemDetails 
                { 
                    Title = "Invalid Request", 
                    Detail = "RequirementId and RequirementText are required" 
                });
            }

            var testCases = await _testCaseGeneratorService.GenerateUnitTestsAsync(request.RequirementId, request.RequirementText);

            _logger.LogInformation("Generated {TestCount} unit tests for requirement {RequirementId}", 
                testCases.Count, request.RequirementId);

            return Ok(testCases);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating unit tests for requirement {RequirementId}", request.RequirementId);
            return StatusCode(500, new ProblemDetails 
            { 
                Title = "Unit Test Generation Error",
                Detail = "An error occurred while generating unit tests"
            });
        }
    }

    /// <summary>
    /// Generate end-to-end tests specifically
    /// </summary>
    /// <param name="request">E2E test generation request</param>
    /// <returns>Generated E2E test cases</returns>
    /// <response code="200">E2E tests generated successfully</response>
    /// <response code="400">Invalid request data</response>
    /// <response code="500">Internal generation error</response>
    [HttpPost("generate/e2e")]
    [ProducesResponseType(typeof(List<TestCase>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GenerateE2ETests([FromBody] E2ETestGenerationRequest request)
    {
        try
        {
            _logger.LogInformation("Generating E2E tests for requirement {RequirementId}", request.RequirementId);

            if (string.IsNullOrEmpty(request.RequirementId) || request.AcceptanceCriteria == null)
            {
                return BadRequest(new ProblemDetails 
                { 
                    Title = "Invalid Request", 
                    Detail = "RequirementId and AcceptanceCriteria are required" 
                });
            }

            var testCases = await _testCaseGeneratorService.GenerateEndToEndTestsAsync(request.RequirementId, request.AcceptanceCriteria);

            _logger.LogInformation("Generated {TestCount} E2E tests for requirement {RequirementId}", 
                testCases.Count, request.RequirementId);

            return Ok(testCases);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating E2E tests for requirement {RequirementId}", request.RequirementId);
            return StatusCode(500, new ProblemDetails 
            { 
                Title = "E2E Test Generation Error",
                Detail = "An error occurred while generating E2E tests"
            });
        }
    }

    /// <summary>
    /// Generate Playwright test code from test case
    /// </summary>
    /// <param name="request">Playwright test generation request</param>
    /// <returns>Generated Playwright test code</returns>
    /// <response code="200">Playwright test generated successfully</response>
    /// <response code="400">Invalid request data</response>
    /// <response code="500">Internal generation error</response>
    [HttpPost("playwright/generate-test")]
    [ProducesResponseType(typeof(PlaywrightTestCodeResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GeneratePlaywrightTest([FromBody] PlaywrightTestGenerationRequest request)
    {
        try
        {
            _logger.LogInformation("Generating Playwright test code for test case {TestCaseId}", request.TestCase.Id);

            if (request.TestCase == null)
            {
                return BadRequest(new ProblemDetails 
                { 
                    Title = "Invalid Request", 
                    Detail = "TestCase is required" 
                });
            }

            var testCode = await _playwrightTestGenerator.GeneratePlaywrightTestAsync(request.TestCase);
            var testData = await _testCaseGeneratorService.GenerateTestDataAsync(request.TestCase);

            var result = new PlaywrightTestCodeResult
            {
                TestCode = testCode,
                TestData = testData,
                PageObjectCode = request.IncludePageObjects ? 
                    await _playwrightTestGenerator.GeneratePageObjectModelAsync(request.PageName ?? "TestPage", 
                        ExtractElementsFromTestCase(request.TestCase)) : null,
                DataFactoryCode = request.IncludeTestDataFactory ?
                    await _playwrightTestGenerator.GenerateTestDataFactoryAsync(testData) : null
            };

            _logger.LogInformation("Successfully generated Playwright test code for test case {TestCaseId}", request.TestCase.Id);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating Playwright test for test case {TestCaseId}", request.TestCase?.Id);
            return StatusCode(500, new ProblemDetails 
            { 
                Title = "Playwright Test Generation Error",
                Detail = "An error occurred while generating Playwright test code"
            });
        }
    }

    /// <summary>
    /// Analyze test coverage for requirements
    /// </summary>
    /// <param name="request">Coverage analysis request</param>
    /// <returns>Test coverage analysis result</returns>
    /// <response code="200">Coverage analysis completed successfully</response>
    /// <response code="400">Invalid request data</response>
    /// <response code="500">Internal analysis error</response>
    [HttpPost("analyze-coverage")]
    [ProducesResponseType(typeof(TestCoverageAnalysis), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AnalyzeCoverage([FromBody] CoverageAnalysisRequest request)
    {
        try
        {
            _logger.LogInformation("Analyzing test coverage for requirement {RequirementId}", request.RequirementId);

            if (string.IsNullOrEmpty(request.RequirementId) || request.ExistingTests == null)
            {
                return BadRequest(new ProblemDetails 
                { 
                    Title = "Invalid Request", 
                    Detail = "RequirementId and ExistingTests are required" 
                });
            }

            var coverage = await _testCaseGeneratorService.AnalyzeCoverageAsync(request.RequirementId, request.ExistingTests);

            _logger.LogInformation("Coverage analysis completed for requirement {RequirementId}: {OverallCoverage}% covered", 
                request.RequirementId, coverage.OverallCoverage);

            return Ok(coverage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing coverage for requirement {RequirementId}", request.RequirementId);
            return StatusCode(500, new ProblemDetails 
            { 
                Title = "Coverage Analysis Error",
                Detail = "An error occurred while analyzing test coverage"
            });
        }
    }

    private static List<string> ExtractElementsFromTestCase(TestCase testCase)
    {
        var elements = new List<string>();
        
        foreach (var step in testCase.Steps)
        {
            // Extract UI elements from test steps
            if (step.Action.Contains("click", StringComparison.OrdinalIgnoreCase))
                elements.Add("button");
            if (step.Action.Contains("type", StringComparison.OrdinalIgnoreCase) || 
                step.Action.Contains("enter", StringComparison.OrdinalIgnoreCase))
                elements.Add("input");
            if (step.Action.Contains("select", StringComparison.OrdinalIgnoreCase))
                elements.Add("dropdown");
        }

        return elements.Distinct().ToList();
    }
}

// Request/Response models for the API endpoints
public record UnitTestGenerationRequest(string RequirementId, string RequirementText);
public record E2ETestGenerationRequest(string RequirementId, List<AcceptanceCriterion> AcceptanceCriteria);
public record PlaywrightTestGenerationRequest(TestCase TestCase, bool IncludePageObjects = false, bool IncludeTestDataFactory = false, string? PageName = null);
public record CoverageAnalysisRequest(string RequirementId, List<TestCase> ExistingTests);

public class PlaywrightTestCodeResult
{
    public string TestCode { get; set; } = string.Empty;
    public List<string> TestData { get; set; } = new();
    public string? PageObjectCode { get; set; }
    public string? DataFactoryCode { get; set; }
}