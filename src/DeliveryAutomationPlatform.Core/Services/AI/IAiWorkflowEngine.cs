using DeliveryAutomationPlatform.Core.Models.AI;

namespace DeliveryAutomationPlatform.Core.Services.AI;

/// <summary>
/// Interface for managing prompt templates and variable substitution
/// </summary>
public interface IPromptManager
{
    /// <summary>
    /// Get a prompt template by name
    /// </summary>
    /// <param name="templateName">Name of the template</param>
    /// <param name="version">Optional version, defaults to latest</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Prompt template</returns>
    Task<PromptTemplate?> GetTemplateAsync(string templateName, string? version = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Create or update a prompt template
    /// </summary>
    /// <param name="template">Template to save</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated template with version info</returns>
    Task<PromptTemplate> SaveTemplateAsync(PromptTemplate template, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all available template names
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of template names</returns>
    Task<List<string>> GetTemplateNamesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all versions of a template
    /// </summary>
    /// <param name="templateName">Name of the template</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of available versions</returns>
    Task<List<string>> GetTemplateVersionsAsync(string templateName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Render a template with variable substitution
    /// </summary>
    /// <param name="templateName">Name of the template</param>
    /// <param name="variables">Variables for substitution</param>
    /// <param name="version">Optional version</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Rendered prompt</returns>
    Task<string> RenderTemplateAsync(string templateName, Dictionary<string, object> variables, string? version = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete a prompt template
    /// </summary>
    /// <param name="templateName">Name of the template</param>
    /// <param name="version">Optional specific version to delete</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task DeleteTemplateAsync(string templateName, string? version = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validate template syntax and variables
    /// </summary>
    /// <param name="template">Template to validate</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Validation result</returns>
    Task<TemplateValidationResult> ValidateTemplateAsync(PromptTemplate template, CancellationToken cancellationToken = default);
}

/// <summary>
/// Interface for AI-powered workflow automation
/// </summary>
public interface IAiWorkflowEngine
{
    /// <summary>
    /// Enhance requirement analysis with AI insights
    /// </summary>
    /// <param name="request">Requirement analysis request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>AI-enhanced analysis result</returns>
    Task<AiRequirementAnalysisResult> AnalyzeRequirementAsync(AiRequirementAnalysisRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Generate AI-powered user story improvements
    /// </summary>
    /// <param name="request">User story improvement request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>AI-generated improvements</returns>
    Task<AiUserStoryImprovementResult> ImproveUserStoryAsync(AiUserStoryImprovementRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Generate test cases using AI
    /// </summary>
    /// <param name="request">Test case generation request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>AI-generated test cases</returns>
    Task<AiTestCaseGenerationResult> GenerateTestCasesAsync(AiTestCaseGenerationRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Execute complex AI workflow with multiple steps
    /// </summary>
    /// <param name="request">Workflow execution request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Workflow execution result</returns>
    Task<AiWorkflowExecutionResult> ExecuteWorkflowAsync(AiWorkflowExecutionRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get available AI providers
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of available providers</returns>
    Task<List<AiProviderInfo>> GetAvailableProvidersAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Get AI provider status and health
    /// </summary>
    /// <param name="providerId">Optional provider ID, or all if null</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Provider status information</returns>
    Task<List<AiProviderStatus>> GetProviderStatusAsync(string? providerId = null, CancellationToken cancellationToken = default);
}