using DeliveryAutomationPlatform.Core.Models.UserStories;

namespace DeliveryAutomationPlatform.Core.Models.Testing;

public record TestCase(
    string Id,
    string Title,
    string Description,
    TestType Type,
    TestCategory Category,
    int Priority,
    List<TestStep> Steps,
    string ExpectedResult,
    List<string> Tags,
    string RequirementId,
    TestFramework Framework,
    bool IsAutomated,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record TestStep(
    int StepNumber,
    string Action,
    string ExpectedResult,
    List<string> TestData,
    string Notes
);

public record TestSuite(
    string Id,
    string Name,
    string Description,
    List<TestCase> TestCases,
    TestExecutionStrategy ExecutionStrategy,
    Dictionary<string, object> Configuration,
    DateTime CreatedAt
);

public record TestGenerationRequest(
    string RequirementId,
    string RequirementText,
    List<AcceptanceCriterion> AcceptanceCriteria,
    TestType[] RequestedTypes,
    TestFramework PreferredFramework,
    Dictionary<string, object> GenerationOptions
);

public record TestGenerationResult(
    string RequirementId,
    List<TestCase> GeneratedTests,
    TestCoverageAnalysis Coverage,
    List<string> Recommendations,
    double ConfidenceScore,
    DateTime GeneratedAt
);

public record TestCoverageAnalysis(
    double OverallCoverage,
    double FunctionalCoverage,
    double EdgeCaseCoverage,
    double ErrorScenarioCoverage,
    List<string> UncoveredScenarios,
    List<string> CoverageGaps
);

public enum TestType
{
    Unit,
    Integration,
    EndToEnd,
    Performance,
    Security,
    Accessibility,
    Usability,
    API,
    Database,
    UI
}

public enum TestCategory
{
    Smoke,
    Regression,
    Functional,
    NonFunctional,
    Acceptance,
    Exploratory
}

public enum TestFramework
{
    Playwright,
    Selenium,
    Cypress,
    Jest,
    MSTest,
    NUnit,
    XUnit,
    Postman,
    RestAssured,
    Cucumber
}

public enum TestExecutionStrategy
{
    Sequential,
    Parallel,
    Conditional,
    DataDriven,
    KeywordDriven
}