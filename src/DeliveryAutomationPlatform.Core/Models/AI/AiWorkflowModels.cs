namespace DeliveryAutomationPlatform.Core.Models.AI;

/// <summary>
/// Prompt template model
/// </summary>
public class PromptTemplate
{
    /// <summary>
    /// Unique template name
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Template version
    /// </summary>
    public required string Version { get; set; }

    /// <summary>
    /// Template content with placeholders
    /// </summary>
    public required string Content { get; set; }

    /// <summary>
    /// Optional system prompt
    /// </summary>
    public string? SystemPrompt { get; set; }

    /// <summary>
    /// Template description
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Required variables for this template
    /// </summary>
    public List<TemplateVariable> Variables { get; set; } = new();

    /// <summary>
    /// Template categories/tags
    /// </summary>
    public List<string> Tags { get; set; } = new();

    /// <summary>
    /// Default LLM parameters for this template
    /// </summary>
    public LlmParameters? DefaultParameters { get; set; }

    /// <summary>
    /// When template was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When template was last updated
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Template author
    /// </summary>
    public string? Author { get; set; }
}

/// <summary>
/// Template variable definition
/// </summary>
public class TemplateVariable
{
    /// <summary>
    /// Variable name
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Variable description
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Variable data type
    /// </summary>
    public string Type { get; set; } = "string";

    /// <summary>
    /// Whether variable is required
    /// </summary>
    public bool IsRequired { get; set; } = true;

    /// <summary>
    /// Default value if any
    /// </summary>
    public object? DefaultValue { get; set; }

    /// <summary>
    /// Example value for documentation
    /// </summary>
    public object? ExampleValue { get; set; }
}

/// <summary>
/// LLM parameters for templates
/// </summary>
public class LlmParameters
{
    /// <summary>
    /// Preferred model
    /// </summary>
    public string? Model { get; set; }

    /// <summary>
    /// Temperature setting
    /// </summary>
    public double? Temperature { get; set; }

    /// <summary>
    /// Maximum tokens
    /// </summary>
    public int? MaxTokens { get; set; }

    /// <summary>
    /// Additional parameters
    /// </summary>
    public Dictionary<string, object>? AdditionalParameters { get; set; }
}

/// <summary>
/// Template validation result
/// </summary>
public class TemplateValidationResult
{
    /// <summary>
    /// Whether template is valid
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Validation errors
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Validation warnings
    /// </summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// Detected variables in template
    /// </summary>
    public List<string> DetectedVariables { get; set; } = new();
}

/// <summary>
/// AI requirement analysis request
/// </summary>
public class AiRequirementAnalysisRequest
{
    /// <summary>
    /// Requirement content to analyze
    /// </summary>
    public required string RequirementText { get; set; }

    /// <summary>
    /// Requirement type (user story, feature, bug, etc.)
    /// </summary>
    public string? RequirementType { get; set; }

    /// <summary>
    /// Project context
    /// </summary>
    public string? ProjectContext { get; set; }

    /// <summary>
    /// Analysis options
    /// </summary>
    public AiAnalysisOptions? Options { get; set; }

    /// <summary>
    /// Preferred AI provider
    /// </summary>
    public string? PreferredProvider { get; set; }
}

/// <summary>
/// AI requirement analysis result
/// </summary>
public class AiRequirementAnalysisResult
{
    /// <summary>
    /// Overall quality score (0-100)
    /// </summary>
    public int QualityScore { get; set; }

    /// <summary>
    /// Detailed analysis by category
    /// </summary>
    public Dictionary<string, AiAnalysisCategory> CategoryAnalysis { get; set; } = new();

    /// <summary>
    /// AI-generated improvement suggestions
    /// </summary>
    public List<AiSuggestion> Suggestions { get; set; } = new();

    /// <summary>
    /// Detected issues
    /// </summary>
    public List<AiIssue> Issues { get; set; } = new();

    /// <summary>
    /// Enhanced requirement text
    /// </summary>
    public string? EnhancedText { get; set; }

    /// <summary>
    /// Analysis metadata
    /// </summary>
    public AiAnalysisMetadata Metadata { get; set; } = new();
}

/// <summary>
/// AI user story improvement request
/// </summary>
public class AiUserStoryImprovementRequest
{
    /// <summary>
    /// User story text
    /// </summary>
    public required string UserStoryText { get; set; }

    /// <summary>
    /// Current acceptance criteria
    /// </summary>
    public List<string>? AcceptanceCriteria { get; set; }

    /// <summary>
    /// Improvement focus areas
    /// </summary>
    public List<string>? FocusAreas { get; set; }

    /// <summary>
    /// Project context
    /// </summary>
    public string? ProjectContext { get; set; }

    /// <summary>
    /// Preferred AI provider
    /// </summary>
    public string? PreferredProvider { get; set; }
}

/// <summary>
/// AI user story improvement result
/// </summary>
public class AiUserStoryImprovementResult
{
    /// <summary>
    /// Improved user story text
    /// </summary>
    public string? ImprovedText { get; set; }

    /// <summary>
    /// Enhanced acceptance criteria
    /// </summary>
    public List<string> EnhancedAcceptanceCriteria { get; set; } = new();

    /// <summary>
    /// INVEST score improvements
    /// </summary>
    public Dictionary<string, int> InvestScores { get; set; } = new();

    /// <summary>
    /// Specific improvements made
    /// </summary>
    public List<AiImprovement> Improvements { get; set; } = new();

    /// <summary>
    /// Analysis metadata
    /// </summary>
    public AiAnalysisMetadata Metadata { get; set; } = new();
}

/// <summary>
/// AI test case generation request
/// </summary>
public class AiTestCaseGenerationRequest
{
    /// <summary>
    /// Requirement or user story text
    /// </summary>
    public required string RequirementText { get; set; }

    /// <summary>
    /// Acceptance criteria
    /// </summary>
    public List<string>? AcceptanceCriteria { get; set; }

    /// <summary>
    /// Test types to generate
    /// </summary>
    public List<string> TestTypes { get; set; } = new();

    /// <summary>
    /// Number of test cases to generate
    /// </summary>
    public int TestCaseCount { get; set; } = 5;

    /// <summary>
    /// Include test data generation
    /// </summary>
    public bool IncludeTestData { get; set; } = true;

    /// <summary>
    /// Preferred AI provider
    /// </summary>
    public string? PreferredProvider { get; set; }
}

/// <summary>
/// AI test case generation result
/// </summary>
public class AiTestCaseGenerationResult
{
    /// <summary>
    /// Generated test cases
    /// </summary>
    public List<AiGeneratedTestCase> TestCases { get; set; } = new();

    /// <summary>
    /// Test coverage analysis
    /// </summary>
    public AiTestCoverage Coverage { get; set; } = new();

    /// <summary>
    /// Generation metadata
    /// </summary>
    public AiAnalysisMetadata Metadata { get; set; } = new();
}

/// <summary>
/// AI workflow execution request
/// </summary>
public class AiWorkflowExecutionRequest
{
    /// <summary>
    /// Workflow type identifier
    /// </summary>
    public required string WorkflowType { get; set; }

    /// <summary>
    /// Input data for workflow
    /// </summary>
    public required Dictionary<string, object> InputData { get; set; }

    /// <summary>
    /// Workflow configuration
    /// </summary>
    public AiWorkflowConfig? Config { get; set; }

    /// <summary>
    /// Preferred AI provider
    /// </summary>
    public string? PreferredProvider { get; set; }
}

/// <summary>
/// AI workflow execution result
/// </summary>
public class AiWorkflowExecutionResult
{
    /// <summary>
    /// Workflow execution ID
    /// </summary>
    public required string ExecutionId { get; set; }

    /// <summary>
    /// Execution status
    /// </summary>
    public AiWorkflowStatus Status { get; set; }

    /// <summary>
    /// Output data from workflow
    /// </summary>
    public Dictionary<string, object> OutputData { get; set; } = new();

    /// <summary>
    /// Execution steps performed
    /// </summary>
    public List<AiWorkflowStep> Steps { get; set; } = new();

    /// <summary>
    /// Execution metadata
    /// </summary>
    public AiAnalysisMetadata Metadata { get; set; } = new();
}

/// <summary>
/// AI analysis options
/// </summary>
public class AiAnalysisOptions
{
    /// <summary>
    /// Include detailed explanations
    /// </summary>
    public bool IncludeExplanations { get; set; } = true;

    /// <summary>
    /// Include improvement suggestions
    /// </summary>
    public bool IncludeSuggestions { get; set; } = true;

    /// <summary>
    /// Analysis depth level
    /// </summary>
    public string DepthLevel { get; set; } = "standard";

    /// <summary>
    /// Custom analysis parameters
    /// </summary>
    public Dictionary<string, object>? CustomParameters { get; set; }
}

/// <summary>
/// AI analysis category result
/// </summary>
public class AiAnalysisCategory
{
    /// <summary>
    /// Category score (0-100)
    /// </summary>
    public int Score { get; set; }

    /// <summary>
    /// Category description
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Identified strengths
    /// </summary>
    public List<string> Strengths { get; set; } = new();

    /// <summary>
    /// Identified weaknesses
    /// </summary>
    public List<string> Weaknesses { get; set; } = new();
}

/// <summary>
/// AI-generated suggestion
/// </summary>
public class AiSuggestion
{
    /// <summary>
    /// Suggestion text
    /// </summary>
    public required string Text { get; set; }

    /// <summary>
    /// Suggestion category
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// Priority level
    /// </summary>
    public string Priority { get; set; } = "medium";

    /// <summary>
    /// Implementation effort estimate
    /// </summary>
    public string? Effort { get; set; }
}

/// <summary>
/// AI-detected issue
/// </summary>
public class AiIssue
{
    /// <summary>
    /// Issue description
    /// </summary>
    public required string Description { get; set; }

    /// <summary>
    /// Issue severity
    /// </summary>
    public string Severity { get; set; } = "medium";

    /// <summary>
    /// Issue category
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// Suggested resolution
    /// </summary>
    public string? Resolution { get; set; }
}

/// <summary>
/// AI improvement record
/// </summary>
public class AiImprovement
{
    /// <summary>
    /// What was improved
    /// </summary>
    public required string Area { get; set; }

    /// <summary>
    /// Original text
    /// </summary>
    public string? OriginalText { get; set; }

    /// <summary>
    /// Improved text
    /// </summary>
    public string? ImprovedText { get; set; }

    /// <summary>
    /// Reason for improvement
    /// </summary>
    public string? Reason { get; set; }
}

/// <summary>
/// AI-generated test case
/// </summary>
public class AiGeneratedTestCase
{
    /// <summary>
    /// Test case name
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Test description
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Test steps
    /// </summary>
    public List<string> Steps { get; set; } = new();

    /// <summary>
    /// Expected result
    /// </summary>
    public string? ExpectedResult { get; set; }

    /// <summary>
    /// Test type
    /// </summary>
    public string? TestType { get; set; }

    /// <summary>
    /// Test data
    /// </summary>
    public Dictionary<string, object>? TestData { get; set; }

    /// <summary>
    /// Priority level
    /// </summary>
    public string Priority { get; set; } = "medium";
}

/// <summary>
/// AI test coverage analysis
/// </summary>
public class AiTestCoverage
{
    /// <summary>
    /// Overall coverage percentage
    /// </summary>
    public double CoveragePercentage { get; set; }

    /// <summary>
    /// Covered scenarios
    /// </summary>
    public List<string> CoveredScenarios { get; set; } = new();

    /// <summary>
    /// Missing scenarios
    /// </summary>
    public List<string> MissingScenarios { get; set; } = new();

    /// <summary>
    /// Coverage gaps
    /// </summary>
    public List<string> Gaps { get; set; } = new();
}

/// <summary>
/// AI analysis metadata
/// </summary>
public class AiAnalysisMetadata
{
    /// <summary>
    /// AI provider used
    /// </summary>
    public string? Provider { get; set; }

    /// <summary>
    /// Model used
    /// </summary>
    public string? Model { get; set; }

    /// <summary>
    /// Processing time
    /// </summary>
    public TimeSpan ProcessingTime { get; set; }

    /// <summary>
    /// Token usage
    /// </summary>
    public LlmTokenUsage? TokenUsage { get; set; }

    /// <summary>
    /// Analysis timestamp
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Request ID for tracking
    /// </summary>
    public string? RequestId { get; set; }
}

/// <summary>
/// AI provider information
/// </summary>
public class AiProviderInfo
{
    /// <summary>
    /// Provider identifier
    /// </summary>
    public required string Id { get; set; }

    /// <summary>
    /// Provider name
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Available models
    /// </summary>
    public List<string> AvailableModels { get; set; } = new();

    /// <summary>
    /// Provider capabilities
    /// </summary>
    public List<string> Capabilities { get; set; } = new();

    /// <summary>
    /// Whether provider is enabled
    /// </summary>
    public bool IsEnabled { get; set; }
}

/// <summary>
/// AI provider status
/// </summary>
public class AiProviderStatus
{
    /// <summary>
    /// Provider identifier
    /// </summary>
    public required string ProviderId { get; set; }

    /// <summary>
    /// Whether provider is healthy
    /// </summary>
    public bool IsHealthy { get; set; }

    /// <summary>
    /// Status message
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// Last health check
    /// </summary>
    public DateTime LastCheck { get; set; }

    /// <summary>
    /// Usage metrics
    /// </summary>
    public LlmUsageMetrics? Usage { get; set; }
}

/// <summary>
/// AI workflow configuration
/// </summary>
public class AiWorkflowConfig
{
    /// <summary>
    /// Workflow steps to execute
    /// </summary>
    public List<string> Steps { get; set; } = new();

    /// <summary>
    /// Configuration parameters
    /// </summary>
    public Dictionary<string, object> Parameters { get; set; } = new();

    /// <summary>
    /// Timeout for workflow execution
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(5);
}

/// <summary>
/// AI workflow step
/// </summary>
public class AiWorkflowStep
{
    /// <summary>
    /// Step name
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Step status
    /// </summary>
    public string Status { get; set; } = "pending";

    /// <summary>
    /// Step start time
    /// </summary>
    public DateTime? StartTime { get; set; }

    /// <summary>
    /// Step end time
    /// </summary>
    public DateTime? EndTime { get; set; }

    /// <summary>
    /// Step output
    /// </summary>
    public object? Output { get; set; }

    /// <summary>
    /// Error message if failed
    /// </summary>
    public string? Error { get; set; }
}

/// <summary>
/// AI workflow status enumeration
/// </summary>
public enum AiWorkflowStatus
{
    Pending,
    Running,
    Completed,
    Failed,
    Cancelled
}