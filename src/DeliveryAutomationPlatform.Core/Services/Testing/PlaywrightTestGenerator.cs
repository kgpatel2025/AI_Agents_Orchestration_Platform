using DeliveryAutomationPlatform.Core.Models.Testing;
using DeliveryAutomationPlatform.Core.Models.UserStories;
using DeliveryAutomationPlatform.Core.Services.Testing;
using Microsoft.Extensions.Logging;

namespace DeliveryAutomationPlatform.Core.Services.Testing;

public class PlaywrightTestGenerator : IPlaywrightTestGenerator
{
    private readonly ILogger<PlaywrightTestGenerator> _logger;

    public PlaywrightTestGenerator(ILogger<PlaywrightTestGenerator> logger)
    {
        _logger = logger;
    }

    public Task<string> GeneratePlaywrightTestAsync(TestCase testCase)
    {
        var testCode = $@"import {{ test, expect }} from '@playwright/test';

test('{testCase.Title}', async ({{ page }}) => {{
  // {testCase.Description}
  
  {string.Join("\n  ", testCase.Steps.Select(GeneratePlaywrightStep))}
  
  // Verify: {testCase.ExpectedResult}
  // Add specific assertions here
}});";

        _logger.LogDebug("Generated Playwright test for {TestTitle}", testCase.Title);
        return Task.FromResult(testCode);
    }

    public Task<string> GeneratePageObjectModelAsync(string pageName, List<string> elements)
    {
        var pageObjectCode = $@"import {{ Page, Locator }} from '@playwright/test';

export class {pageName}Page {{
  readonly page: Page;
{string.Join("\n", elements.Select(element => $"  readonly {element}: Locator;"))}

  constructor(page: Page) {{
    this.page = page;
{string.Join("\n", elements.Select(element => $"    this.{element} = page.locator('[data-testid=\"{element}\"]');"))}
  }}

  async navigateTo() {{
    await this.page.goto('/{pageName.ToLower()}');
  }}

{string.Join("\n\n", elements.Select(GenerateElementMethods))}
}}";

        return Task.FromResult(pageObjectCode);
    }

    public Task<TestSuite> GenerateE2ETestSuiteAsync(List<AcceptanceCriterion> criteria)
    {
        var testCases = new List<TestCase>();
        
        foreach (var criterion in criteria)
        {
            var testCase = new TestCase(
                Id: Guid.NewGuid().ToString(),
                Title: $"E2E - {ExtractActionFromCriterion(criterion)}",
                Description: $"End-to-end test: {criterion.Given}, {criterion.When}, {criterion.Then}",
                Type: TestType.EndToEnd,
                Category: TestCategory.Acceptance,
                Priority: 1,
                Steps: GenerateE2ETestSteps(criterion),
                ExpectedResult: criterion.Then,
                Tags: new List<string> { "e2e", "playwright", "acceptance" },
                RequirementId: Guid.NewGuid().ToString(),
                Framework: TestFramework.Playwright,
                IsAutomated: true,
                CreatedAt: DateTime.UtcNow,
                UpdatedAt: null
            );

            testCases.Add(testCase);
        }

        var result = new TestSuite(
            Id: Guid.NewGuid().ToString(),
            Name: "E2E Test Suite",
            Description: "Generated end-to-end test suite for acceptance criteria",
            TestCases: testCases,
            ExecutionStrategy: TestExecutionStrategy.Sequential,
            Configuration: new Dictionary<string, object>
            {
                ["browser"] = "chromium",
                ["headless"] = true,
                ["timeout"] = 30000
            },
            CreatedAt: DateTime.UtcNow
        );

        return Task.FromResult(result);
    }

    public Task<string> GenerateTestDataFactoryAsync(List<string> dataRequirements)
    {
        var factoryCode = $@"export class TestDataFactory {{
{string.Join("\n\n", dataRequirements.Select(GenerateDataMethod))}

  static generateRandomEmail(): string {{
    return `test${{Math.random().toString(36).substring(7)}}@example.com`;
  }}

  static generateRandomString(length: number = 10): string {{
    return Math.random().toString(36).substring(2, length + 2);
  }}

  static generateRandomNumber(min: number = 1, max: number = 100): number {{
    return Math.floor(Math.random() * (max - min + 1)) + min;
  }}
}}";

        return Task.FromResult(factoryCode);
    }

    private static string GeneratePlaywrightStep(TestStep step)
    {
        var action = step.Action.ToLower();
        
        return action switch
        {
            var a when a.Contains("navigate") => "await page.goto('/');",
            var a when a.Contains("click") => $"await page.click('text={ExtractElementFromAction(step.Action)}');",
            var a when a.Contains("fill") || a.Contains("enter") => $"await page.fill('[placeholder*=\"{ExtractElementFromAction(step.Action)}\"]', '{step.TestData.FirstOrDefault() ?? "test"}');",
            var a when a.Contains("select") => $"await page.selectOption('select', '{step.TestData.FirstOrDefault() ?? "option1"}');",
            var a when a.Contains("verify") || a.Contains("check") => $"await expect(page.locator('text={step.ExpectedResult}')).toBeVisible();",
            _ => $"// {step.Action} - implement specific action"
        };
    }

    private static string ExtractElementFromAction(string action)
    {
        // Simple extraction - in real implementation, this would be more sophisticated
        var words = action.Split(' ');
        return words.LastOrDefault() ?? "element";
    }

    private static string ExtractActionFromCriterion(AcceptanceCriterion criterion)
    {
        // Extract the main action from the When clause
        var whenWords = criterion.When.Split(' ');
        return string.Join(" ", whenWords.Take(3));
    }

    private static List<TestStep> GenerateE2ETestSteps(AcceptanceCriterion criterion)
    {
        return new List<TestStep>
        {
            new(1, "Navigate to application", "Application page loaded", new List<string>(), ""),
            new(2, $"Setup: {criterion.Given}", "Preconditions met", new List<string>(), ""),
            new(3, $"Action: {criterion.When}", "Action performed", new List<string>(), ""),
            new(4, $"Verify: {criterion.Then}", criterion.Then, new List<string>(), "")
        };
    }

    private static string GenerateElementMethods(string element)
    {
        return $@"  async click{CapitalizeFirst(element)}() {{
    await this.{element}.click();
  }}

  async fill{CapitalizeFirst(element)}(value: string) {{
    await this.{element}.fill(value);
  }}

  async is{CapitalizeFirst(element)}Visible(): Promise<boolean> {{
    return await this.{element}.isVisible();
  }}";
    }

    private static string GenerateDataMethod(string dataRequirement)
    {
        var methodName = $"generate{CapitalizeFirst(dataRequirement)}";
        
        return $@"  static {methodName}(): any {{
    return {{
      // Generate {dataRequirement} data
      id: Math.random().toString(36).substring(7),
      name: `Test {dataRequirement} ${{Math.random().toString(36).substring(7)}}`,
      createdAt: new Date().toISOString()
    }};
  }}";
    }

    private static string CapitalizeFirst(string text)
    {
        return string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0]) + text[1..];
    }
}