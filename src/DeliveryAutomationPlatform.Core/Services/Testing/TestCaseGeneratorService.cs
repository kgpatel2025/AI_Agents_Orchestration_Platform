using DeliveryAutomationPlatform.Core.Models.Testing;
using DeliveryAutomationPlatform.Core.Models.UserStories;
using DeliveryAutomationPlatform.Core.Services.Testing;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DeliveryAutomationPlatform.Core.Services.Testing;

public class TestCaseGeneratorService : ITestCaseGeneratorService
{
    private readonly ILogger<TestCaseGeneratorService> _logger;
    private readonly IPlaywrightTestGenerator _playwrightGenerator;
    
    private static readonly Dictionary<string, string[]> TestPatterns = new()
    {
        ["login"] = new[] { "valid credentials", "invalid credentials", "empty fields", "session timeout" },
        ["search"] = new[] { "valid query", "invalid query", "empty query", "special characters" },
        ["form"] = new[] { "valid data", "invalid data", "required fields", "field validation" },
        ["api"] = new[] { "valid request", "invalid request", "authentication", "rate limiting" },
        ["data"] = new[] { "create", "read", "update", "delete", "validation", "constraints" }
    };

    public TestCaseGeneratorService(
        ILogger<TestCaseGeneratorService> logger,
        IPlaywrightTestGenerator playwrightGenerator)
    {
        _logger = logger;
        _playwrightGenerator = playwrightGenerator;
    }

    public async Task<TestGenerationResult> GenerateTestCasesAsync(TestGenerationRequest request)
    {
        var allTestCases = new List<TestCase>();
        var recommendations = new List<string>();

        try
        {
            // Generate different types of tests based on request
            foreach (var testType in request.RequestedTypes)
            {
                var testCases = testType switch
                {
                    TestType.Unit => await GenerateUnitTestsAsync(request.RequirementId, request.RequirementText),
                    TestType.Integration => await GenerateIntegrationTestsAsync(request.RequirementId, request.AcceptanceCriteria),
                    TestType.EndToEnd => await GenerateEndToEndTestsAsync(request.RequirementId, request.AcceptanceCriteria),
                    TestType.Performance => await GeneratePerformanceTestsAsync(request.RequirementId, request.GenerationOptions),
                    TestType.Security => await GenerateSecurityTestsAsync(request.RequirementId, request.RequirementText),
                    _ => new List<TestCase>()
                };

                allTestCases.AddRange(testCases);
            }

            // Analyze coverage
            var coverage = await AnalyzeCoverageAsync(request.RequirementId, allTestCases);
            
            // Generate recommendations
            recommendations.AddRange(GenerateRecommendations(request, allTestCases, coverage));

            var result = new TestGenerationResult(
                RequirementId: request.RequirementId,
                GeneratedTests: allTestCases,
                Coverage: coverage,
                Recommendations: recommendations,
                ConfidenceScore: CalculateConfidenceScore(allTestCases, coverage),
                GeneratedAt: DateTime.UtcNow
            );

            _logger.LogInformation("Generated {Count} test cases for requirement {RequirementId}", 
                allTestCases.Count, request.RequirementId);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating test cases for requirement {RequirementId}", request.RequirementId);
            throw;
        }
    }

    public async Task<List<TestCase>> GenerateUnitTestsAsync(string requirementId, string requirementText)
    {
        var testCases = new List<TestCase>();
        
        // Extract testable components from requirement text
        var components = ExtractComponentsFromText(requirementText);
        
        foreach (var component in components)
        {
            // Generate positive test case
            testCases.Add(new TestCase(
                Id: Guid.NewGuid().ToString(),
                Title: $"Test {component} - Valid Input",
                Description: $"Verify that {component} works correctly with valid input",
                Type: TestType.Unit,
                Category: TestCategory.Functional,
                Priority: 1,
                Steps: new List<TestStep>
                {
                    new(1, $"Initialize {component} with valid parameters", "Component initialized successfully", new List<string>(), ""),
                    new(2, $"Execute {component} functionality", "Function executes without errors", new List<string>(), ""),
                    new(3, "Verify result", "Expected result is returned", new List<string>(), "")
                },
                ExpectedResult: $"{component} functions correctly with valid input",
                Tags: new List<string> { "unit", "positive", component },
                RequirementId: requirementId,
                Framework: TestFramework.MSTest,
                IsAutomated: true,
                CreatedAt: DateTime.UtcNow,
                UpdatedAt: null
            ));

            // Generate negative test case
            testCases.Add(new TestCase(
                Id: Guid.NewGuid().ToString(),
                Title: $"Test {component} - Invalid Input",
                Description: $"Verify that {component} handles invalid input appropriately",
                Type: TestType.Unit,
                Category: TestCategory.Functional,
                Priority: 2,
                Steps: new List<TestStep>
                {
                    new(1, $"Initialize {component} with invalid parameters", "Component initialization attempted", new List<string>(), ""),
                    new(2, $"Execute {component} functionality", "Function handles invalid input", new List<string>(), ""),
                    new(3, "Verify error handling", "Appropriate error is thrown or returned", new List<string>(), "")
                },
                ExpectedResult: $"{component} properly handles invalid input",
                Tags: new List<string> { "unit", "negative", component },
                RequirementId: requirementId,
                Framework: TestFramework.MSTest,
                IsAutomated: true,
                CreatedAt: DateTime.UtcNow,
                UpdatedAt: null
            ));
        }

        return testCases;
    }

    public async Task<List<TestCase>> GenerateIntegrationTestsAsync(string requirementId, List<AcceptanceCriterion> criteria)
    {
        var testCases = new List<TestCase>();
        
        foreach (var criterion in criteria)
        {
            testCases.Add(new TestCase(
                Id: Guid.NewGuid().ToString(),
                Title: $"Integration Test - {criterion.Given} -> {criterion.When}",
                Description: $"Verify integration behavior: {criterion.Given}, {criterion.When}, {criterion.Then}",
                Type: TestType.Integration,
                Category: TestCategory.Functional,
                Priority: 1,
                Steps: new List<TestStep>
                {
                    new(1, $"Setup: {criterion.Given}", "Initial state established", new List<string>(), ""),
                    new(2, $"Action: {criterion.When}", "Action performed successfully", new List<string>(), ""),
                    new(3, $"Verify: {criterion.Then}", "Expected outcome achieved", new List<string>(), "")
                },
                ExpectedResult: criterion.Then,
                Tags: new List<string> { "integration", "acceptance" },
                RequirementId: requirementId,
                Framework: TestFramework.MSTest,
                IsAutomated: true,
                CreatedAt: DateTime.UtcNow,
                UpdatedAt: null
            ));
        }

        return testCases;
    }

    public async Task<List<TestCase>> GenerateEndToEndTestsAsync(string requirementId, List<AcceptanceCriterion> criteria)
    {
        var testCases = new List<TestCase>();
        
        foreach (var criterion in criteria)
        {
            var e2eTest = new TestCase(
                Id: Guid.NewGuid().ToString(),
                Title: $"E2E Test - {ExtractUserAction(criterion.When)}",
                Description: $"End-to-end test covering: {criterion.Given}, {criterion.When}, {criterion.Then}",
                Type: TestType.EndToEnd,
                Category: TestCategory.Acceptance,
                Priority: 1,
                Steps: GenerateE2ESteps(criterion),
                ExpectedResult: criterion.Then,
                Tags: new List<string> { "e2e", "acceptance", "playwright" },
                RequirementId: requirementId,
                Framework: TestFramework.Playwright,
                IsAutomated: true,
                CreatedAt: DateTime.UtcNow,
                UpdatedAt: null
            );

            testCases.Add(e2eTest);
        }

        return testCases;
    }

    public async Task<List<TestCase>> GeneratePerformanceTestsAsync(string requirementId, Dictionary<string, object> performanceRequirements)
    {
        var testCases = new List<TestCase>();
        
        // Response time test
        testCases.Add(new TestCase(
            Id: Guid.NewGuid().ToString(),
            Title: "Performance Test - Response Time",
            Description: "Verify system responds within acceptable time limits",
            Type: TestType.Performance,
            Category: TestCategory.NonFunctional,
            Priority: 2,
            Steps: new List<TestStep>
            {
                new(1, "Setup performance monitoring", "Monitoring tools configured", new List<string>(), ""),
                new(2, "Execute functionality under test", "Function completed", new List<string>(), ""),
                new(3, "Measure response time", "Response time recorded", new List<string>(), ""),
                new(4, "Compare against threshold", "Performance meets requirements", new List<string>(), "")
            },
            ExpectedResult: "Response time is within acceptable limits",
            Tags: new List<string> { "performance", "response-time" },
            RequirementId: requirementId,
            Framework: TestFramework.MSTest,
            IsAutomated: true,
            CreatedAt: DateTime.UtcNow,
            UpdatedAt: null
        ));

        // Load test
        testCases.Add(new TestCase(
            Id: Guid.NewGuid().ToString(),
            Title: "Performance Test - Load Handling",
            Description: "Verify system handles expected load",
            Type: TestType.Performance,
            Category: TestCategory.NonFunctional,
            Priority: 2,
            Steps: new List<TestStep>
            {
                new(1, "Configure load testing parameters", "Load parameters set", new List<string>(), ""),
                new(2, "Execute load test", "Load test running", new List<string>(), ""),
                new(3, "Monitor system metrics", "Metrics collected", new List<string>(), ""),
                new(4, "Verify system stability", "System remains stable under load", new List<string>(), "")
            },
            ExpectedResult: "System handles expected load without degradation",
            Tags: new List<string> { "performance", "load" },
            RequirementId: requirementId,
            Framework: TestFramework.MSTest,
            IsAutomated: true,
            CreatedAt: DateTime.UtcNow,
            UpdatedAt: null
        ));

        return testCases;
    }

    public async Task<List<TestCase>> GenerateSecurityTestsAsync(string requirementId, string requirementText)
    {
        var testCases = new List<TestCase>();
        
        // Check if requirement involves authentication
        if (requirementText.ToLower().Contains("login") || requirementText.ToLower().Contains("auth"))
        {
            testCases.Add(new TestCase(
                Id: Guid.NewGuid().ToString(),
                Title: "Security Test - Authentication Bypass",
                Description: "Verify that authentication cannot be bypassed",
                Type: TestType.Security,
                Category: TestCategory.NonFunctional,
                Priority: 1,
                Steps: new List<TestStep>
                {
                    new(1, "Attempt to access protected resource without authentication", "Access attempt made", new List<string>(), ""),
                    new(2, "Verify access is denied", "Access denied appropriately", new List<string>(), ""),
                    new(3, "Test with invalid credentials", "Invalid credentials rejected", new List<string>(), "")
                },
                ExpectedResult: "Unauthorized access is prevented",
                Tags: new List<string> { "security", "authentication" },
                RequirementId: requirementId,
                Framework: TestFramework.MSTest,
                IsAutomated: true,
                CreatedAt: DateTime.UtcNow,
                UpdatedAt: null
            ));
        }

        // Check if requirement involves data input
        if (requirementText.ToLower().Contains("input") || requirementText.ToLower().Contains("form"))
        {
            testCases.Add(new TestCase(
                Id: Guid.NewGuid().ToString(),
                Title: "Security Test - Input Validation",
                Description: "Verify that malicious input is properly handled",
                Type: TestType.Security,
                Category: TestCategory.NonFunctional,
                Priority: 1,
                Steps: new List<TestStep>
                {
                    new(1, "Submit SQL injection payload", "Payload submitted", new List<string> { "'; DROP TABLE users; --" }, ""),
                    new(2, "Submit XSS payload", "Payload submitted", new List<string> { "<script>alert('xss')</script>" }, ""),
                    new(3, "Verify input is sanitized", "Malicious input is neutralized", new List<string>(), "")
                },
                ExpectedResult: "Malicious input is properly sanitized",
                Tags: new List<string> { "security", "input-validation" },
                RequirementId: requirementId,
                Framework: TestFramework.MSTest,
                IsAutomated: true,
                CreatedAt: DateTime.UtcNow,
                UpdatedAt: null
            ));
        }

        return testCases;
    }

    public async Task<TestCoverageAnalysis> AnalyzeCoverageAsync(string requirementId, List<TestCase> existingTests)
    {
        var functionalTests = existingTests.Where(t => t.Category == TestCategory.Functional).Count();
        var totalTests = existingTests.Count;
        
        var functionalCoverage = totalTests > 0 ? (double)functionalTests / totalTests : 0;
        var edgeCaseCoverage = existingTests.Any(t => t.Tags.Contains("negative")) ? 0.8 : 0.3;
        var errorScenarioCoverage = existingTests.Any(t => t.Tags.Contains("error")) ? 0.9 : 0.4;
        
        var overallCoverage = (functionalCoverage + edgeCaseCoverage + errorScenarioCoverage) / 3.0;

        var uncoveredScenarios = new List<string>();
        var coverageGaps = new List<string>();

        if (functionalCoverage < 0.8)
            coverageGaps.Add("Insufficient functional test coverage");
        
        if (edgeCaseCoverage < 0.6)
            coverageGaps.Add("Limited edge case testing");
        
        if (errorScenarioCoverage < 0.7)
            coverageGaps.Add("Inadequate error scenario coverage");

        return new TestCoverageAnalysis(
            OverallCoverage: overallCoverage,
            FunctionalCoverage: functionalCoverage,
            EdgeCaseCoverage: edgeCaseCoverage,
            ErrorScenarioCoverage: errorScenarioCoverage,
            UncoveredScenarios: uncoveredScenarios,
            CoverageGaps: coverageGaps
        );
    }

    public async Task<List<string>> GenerateTestDataAsync(TestCase testCase)
    {
        var testData = new List<string>();
        
        // Generate test data based on test case type and requirements
        switch (testCase.Type)
        {
            case TestType.Unit:
                testData.AddRange(new[] { "validInput", "invalidInput", "nullInput", "emptyInput" });
                break;
            case TestType.Integration:
                testData.AddRange(new[] { "integrationData1", "integrationData2" });
                break;
            case TestType.EndToEnd:
                testData.AddRange(new[] { "e2eTestUser", "e2eTestData" });
                break;
        }

        return testData;
    }

    public async Task<string> GenerateAutomationCodeAsync(TestCase testCase, TestFramework framework)
    {
        return framework switch
        {
            TestFramework.Playwright => await _playwrightGenerator.GeneratePlaywrightTestAsync(testCase),
            TestFramework.MSTest => GenerateMSTestCode(testCase),
            TestFramework.XUnit => GenerateXUnitCode(testCase),
            _ => GenerateGenericTestCode(testCase)
        };
    }

    private static List<string> ExtractComponentsFromText(string text)
    {
        var components = new List<string>();
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        
        // Simple component extraction - look for action words
        var actionWords = new[] { "create", "update", "delete", "validate", "process", "calculate", "generate" };
        
        foreach (var word in words)
        {
            if (actionWords.Contains(word.ToLower()))
            {
                components.Add(word.ToLower());
            }
        }

        return components.Any() ? components : new List<string> { "functionality" };
    }

    private static string ExtractUserAction(string whenClause)
    {
        // Extract the main action from the "When" clause
        var match = Regex.Match(whenClause, @"when\s+(?:I|user|they)\s+([^,]+)", RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value.Trim() : "perform action";
    }

    private static List<TestStep> GenerateE2ESteps(AcceptanceCriterion criterion)
    {
        return new List<TestStep>
        {
            new(1, "Navigate to application", "Application loaded successfully", new List<string>(), ""),
            new(2, $"Setup preconditions: {criterion.Given}", "Preconditions established", new List<string>(), ""),
            new(3, $"Perform action: {criterion.When}", "Action completed", new List<string>(), ""),
            new(4, $"Verify result: {criterion.Then}", "Expected result achieved", new List<string>(), ""),
            new(5, "Cleanup test data", "Test data cleaned up", new List<string>(), "")
        };
    }

    private static List<string> GenerateRecommendations(TestGenerationRequest request, List<TestCase> testCases, TestCoverageAnalysis coverage)
    {
        var recommendations = new List<string>();
        
        if (coverage.OverallCoverage < 0.8)
            recommendations.Add("Consider adding more comprehensive test coverage");
        
        if (!testCases.Any(t => t.Type == TestType.Performance))
            recommendations.Add("Add performance tests for critical functionality");
        
        if (!testCases.Any(t => t.Type == TestType.Security))
            recommendations.Add("Include security tests for input validation and access control");
        
        if (testCases.Count(t => t.Framework == TestFramework.Playwright) < testCases.Count / 3)
            recommendations.Add("Consider adding more end-to-end tests with Playwright");

        return recommendations;
    }

    private static double CalculateConfidenceScore(List<TestCase> testCases, TestCoverageAnalysis coverage)
    {
        var baseScore = coverage.OverallCoverage;
        var diversityBonus = testCases.Select(t => t.Type).Distinct().Count() * 0.1;
        var automationBonus = testCases.Count(t => t.IsAutomated) / (double)testCases.Count * 0.2;
        
        return Math.Min(1.0, baseScore + diversityBonus + automationBonus);
    }

    private static string GenerateMSTestCode(TestCase testCase)
    {
        return $@"[TestMethod]
public void {testCase.Title.Replace(" ", "_").Replace("-", "_")}()
{{
    // Arrange
    // {testCase.Steps.FirstOrDefault()?.Action ?? "Setup test"}
    
    // Act
    // {testCase.Steps.Skip(1).FirstOrDefault()?.Action ?? "Execute functionality"}
    
    // Assert
    // {testCase.ExpectedResult}
    Assert.IsTrue(true); // Replace with actual assertion
}}";
    }

    private static string GenerateXUnitCode(TestCase testCase)
    {
        return $@"[Fact]
public void {testCase.Title.Replace(" ", "_").Replace("-", "_")}()
{{
    // Arrange
    // {testCase.Steps.FirstOrDefault()?.Action ?? "Setup test"}
    
    // Act
    // {testCase.Steps.Skip(1).FirstOrDefault()?.Action ?? "Execute functionality"}
    
    // Assert
    // {testCase.ExpectedResult}
    Assert.True(true); // Replace with actual assertion
}}";
    }

    private static string GenerateGenericTestCode(TestCase testCase)
    {
        return $@"// Test: {testCase.Title}
// Description: {testCase.Description}
// Expected Result: {testCase.ExpectedResult}

function test_{testCase.Title.Replace(" ", "_").Replace("-", "_").ToLower()}() {{
    // Test implementation
    // Steps:
{string.Join("\n", testCase.Steps.Select(s => $"    // {s.StepNumber}. {s.Action}"))}
}}";
    }
}