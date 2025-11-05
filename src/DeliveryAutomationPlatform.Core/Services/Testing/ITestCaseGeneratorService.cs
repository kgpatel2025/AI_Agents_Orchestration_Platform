using DeliveryAutomationPlatform.Core.Models.Testing;
using DeliveryAutomationPlatform.Core.Models.UserStories;

namespace DeliveryAutomationPlatform.Core.Services.Testing;

public interface ITestCaseGeneratorService
{
    Task<TestGenerationResult> GenerateTestCasesAsync(TestGenerationRequest request);
    Task<List<TestCase>> GenerateUnitTestsAsync(string requirementId, string requirementText);
    Task<List<TestCase>> GenerateIntegrationTestsAsync(string requirementId, List<AcceptanceCriterion> criteria);
    Task<List<TestCase>> GenerateEndToEndTestsAsync(string requirementId, List<AcceptanceCriterion> criteria);
    Task<List<TestCase>> GeneratePerformanceTestsAsync(string requirementId, Dictionary<string, object> performanceRequirements);
    Task<List<TestCase>> GenerateSecurityTestsAsync(string requirementId, string requirementText);
    Task<TestCoverageAnalysis> AnalyzeCoverageAsync(string requirementId, List<TestCase> existingTests);
    Task<List<string>> GenerateTestDataAsync(TestCase testCase);
    Task<string> GenerateAutomationCodeAsync(TestCase testCase, TestFramework framework);
}

public interface IPlaywrightTestGenerator
{
    Task<string> GeneratePlaywrightTestAsync(TestCase testCase);
    Task<string> GeneratePageObjectModelAsync(string pageName, List<string> elements);
    Task<TestSuite> GenerateE2ETestSuiteAsync(List<AcceptanceCriterion> criteria);
    Task<string> GenerateTestDataFactoryAsync(List<string> dataRequirements);
}

public interface ITestOptimizationService
{
    Task<List<TestCase>> OptimizeTestSuiteAsync(List<TestCase> testCases);
    Task<List<TestCase>> IdentifyRedundantTestsAsync(List<TestCase> testCases);
    Task<TestExecutionStrategy> SuggestExecutionStrategyAsync(List<TestCase> testCases);
    Task<Dictionary<string, object>> GenerateTestConfigurationAsync(TestSuite testSuite);
    Task<List<string>> AnalyzeTestMaintenanceAsync(List<TestCase> testCases);
}