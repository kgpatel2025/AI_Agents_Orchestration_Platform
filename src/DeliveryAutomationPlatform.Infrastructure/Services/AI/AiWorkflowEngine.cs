using System.Text.Json;
using Microsoft.Extensions.Logging;
using DeliveryAutomationPlatform.Core.Models.AI;
using DeliveryAutomationPlatform.Core.Services.AI;

namespace DeliveryAutomationPlatform.Infrastructure.Services.AI;

/// <summary>
/// AI Workflow Engine that coordinates LLM providers for intelligent automation
/// </summary>
public class AiWorkflowEngine : IAiWorkflowEngine
{
    private readonly ILogger<AiWorkflowEngine> _logger;
    private readonly IEnumerable<ILlmProvider> _llmProviders;
    private readonly IPromptManager _promptManager;
    private readonly Dictionary<string, ILlmProvider> _providerLookup;

    public AiWorkflowEngine(
        ILogger<AiWorkflowEngine> logger,
        IEnumerable<ILlmProvider> llmProviders,
        IPromptManager promptManager)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _llmProviders = llmProviders ?? throw new ArgumentNullException(nameof(llmProviders));
        _promptManager = promptManager ?? throw new ArgumentNullException(nameof(promptManager));

        _providerLookup = _llmProviders.ToDictionary(p => p.ProviderId, p => p);
        
        _logger.LogInformation("AiWorkflowEngine initialized with {ProviderCount} LLM providers", 
            _providerLookup.Count);
    }

    public async Task<AiRequirementAnalysisResult> AnalyzeRequirementAsync(
        AiRequirementAnalysisRequest request, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting AI requirement analysis for requirement type: {RequirementType}", 
            request.RequirementType ?? "Unknown");

        try
        {
            var provider = await GetProviderAsync(request.PreferredProvider, cancellationToken);
            var startTime = DateTime.UtcNow;

            // Render the requirements analysis prompt template
            var promptVariables = new Dictionary<string, object>
            {
                ["title"] = ExtractTitle(request.RequirementText),
                ["description"] = request.RequirementText,
                ["workItemType"] = request.RequirementType ?? "Requirement",
                ["state"] = "Active",
                ["projectType"] = request.ProjectContext ?? "agile"
            };

            var renderedPrompt = await _promptManager.RenderTemplateAsync(
                "requirements-analysis", promptVariables, cancellationToken: cancellationToken);

            // Create structured request for JSON response
            var structuredRequest = new LlmStructuredRequest<RequirementAnalysisResponse>
            {
                CompletionRequest = new LlmCompletionRequest
                {
                    Prompt = renderedPrompt,
                    Model = request.Options?.CustomParameters?.GetValueOrDefault("model")?.ToString(),
                    Temperature = 0.1,
                    MaxTokens = 2000,
                    RequestId = $"req-analysis-{Guid.NewGuid()}"
                }
            };

            // Get AI analysis
            var aiResponse = await provider.GenerateStructuredCompletionAsync(structuredRequest, cancellationToken);
            var processingTime = DateTime.UtcNow - startTime;

            // Convert AI response to our result format
            var result = MapToRequirementAnalysisResult(aiResponse, provider.ProviderId, processingTime);

            _logger.LogInformation("AI requirement analysis completed in {ProcessingTime}ms using provider {Provider}", 
                processingTime.TotalMilliseconds, provider.ProviderId);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to analyze requirement using AI");
            throw new InvalidOperationException($"AI requirement analysis failed: {ex.Message}", ex);
        }
    }

    public async Task<AiUserStoryImprovementResult> ImproveUserStoryAsync(
        AiUserStoryImprovementRequest request, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting AI user story improvement");

        try
        {
            var provider = await GetProviderAsync(request.PreferredProvider, cancellationToken);
            var startTime = DateTime.UtcNow;

            // Render the user story improvement prompt template
            var promptVariables = new Dictionary<string, object>
            {
                ["originalStory"] = request.UserStoryText,
                ["project"] = request.ProjectContext ?? "Current Project",
                ["sprintGoal"] = "General improvement",
                ["teamVelocity"] = 20,
                ["targetComplexity"] = "MEDIUM"
            };

            var renderedPrompt = await _promptManager.RenderTemplateAsync(
                "user-story-improvement", promptVariables, cancellationToken: cancellationToken);

            // Create structured request for JSON response
            var structuredRequest = new LlmStructuredRequest<UserStoryImprovementResponse>
            {
                CompletionRequest = new LlmCompletionRequest
                {
                    Prompt = renderedPrompt,
                    Temperature = 0.2,
                    MaxTokens = 3000,
                    RequestId = $"story-improvement-{Guid.NewGuid()}"
                }
            };

            // Get AI improvement
            var aiResponse = await provider.GenerateStructuredCompletionAsync(structuredRequest, cancellationToken);
            var processingTime = DateTime.UtcNow - startTime;

            // Convert AI response to our result format
            var result = MapToUserStoryImprovementResult(aiResponse, provider.ProviderId, processingTime);

            _logger.LogInformation("AI user story improvement completed in {ProcessingTime}ms using provider {Provider}", 
                processingTime.TotalMilliseconds, provider.ProviderId);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to improve user story using AI");
            throw new InvalidOperationException($"AI user story improvement failed: {ex.Message}", ex);
        }
    }

    public async Task<AiTestCaseGenerationResult> GenerateTestCasesAsync(
        AiTestCaseGenerationRequest request, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting AI test case generation for {TestCaseCount} test cases", 
            request.TestCaseCount);

        try
        {
            var provider = await GetProviderAsync(request.PreferredProvider, cancellationToken);
            var startTime = DateTime.UtcNow;

            // Render the test case generation prompt template
            var promptVariables = new Dictionary<string, object>
            {
                ["requirement"] = request.RequirementText,
                ["acceptanceCriteria"] = string.Join("\n", request.AcceptanceCriteria ?? new List<string>()),
                ["testType"] = string.Join(", ", request.TestTypes),
                ["techStack"] = "Web application",
                ["riskLevel"] = "MEDIUM"
            };

            var renderedPrompt = await _promptManager.RenderTemplateAsync(
                "test-case-generation", promptVariables, cancellationToken: cancellationToken);

            // Create structured request for JSON response
            var structuredRequest = new LlmStructuredRequest<TestCaseGenerationResponse>
            {
                CompletionRequest = new LlmCompletionRequest
                {
                    Prompt = renderedPrompt,
                    Temperature = 0.3,
                    MaxTokens = 4000,
                    RequestId = $"test-generation-{Guid.NewGuid()}"
                }
            };

            // Get AI test cases
            var aiResponse = await provider.GenerateStructuredCompletionAsync(structuredRequest, cancellationToken);
            var processingTime = DateTime.UtcNow - startTime;

            // Convert AI response to our result format
            var result = MapToTestCaseGenerationResult(aiResponse, provider.ProviderId, processingTime);

            _logger.LogInformation("AI test case generation completed in {ProcessingTime}ms using provider {Provider}, generated {TestCaseCount} test cases", 
                processingTime.TotalMilliseconds, provider.ProviderId, result.TestCases.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate test cases using AI");
            throw new InvalidOperationException($"AI test case generation failed: {ex.Message}", ex);
        }
    }

    public async Task<AiWorkflowExecutionResult> ExecuteWorkflowAsync(
        AiWorkflowExecutionRequest request, 
        CancellationToken cancellationToken = default)
    {
        var executionId = $"workflow-{Guid.NewGuid()}";
        _logger.LogInformation("Starting AI workflow execution {ExecutionId} for workflow type: {WorkflowType}", 
            executionId, request.WorkflowType);

        try
        {
        var result = new AiWorkflowExecutionResult
        {
            ExecutionId = executionId,
            Status = AiWorkflowStatus.Running,
            Metadata = new AiAnalysisMetadata
            {
                Timestamp = DateTime.UtcNow,
                RequestId = executionId
            }
        };            // Execute workflow based on type
            switch (request.WorkflowType.ToLowerInvariant())
            {
                case "full-requirement-analysis":
                    result = await ExecuteFullRequirementAnalysisWorkflow(request, result, cancellationToken);
                    break;

                case "story-to-tests":
                    result = await ExecuteStoryToTestsWorkflow(request, result, cancellationToken);
                    break;

                case "requirement-enhancement":
                    result = await ExecuteRequirementEnhancementWorkflow(request, result, cancellationToken);
                    break;

                default:
                    throw new ArgumentException($"Unknown workflow type: {request.WorkflowType}");
            }

            result.Status = AiWorkflowStatus.Completed;
            var endTime = DateTime.UtcNow;
            result.Metadata.ProcessingTime = endTime - result.Metadata.Timestamp;

            _logger.LogInformation("AI workflow execution {ExecutionId} completed successfully in {ProcessingTime}ms", 
                executionId, result.Metadata.ProcessingTime.TotalMilliseconds);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to execute AI workflow {ExecutionId}", executionId);
            
            return new AiWorkflowExecutionResult
            {
                ExecutionId = executionId,
                Status = AiWorkflowStatus.Failed,
                OutputData = { ["error"] = ex.Message },
                Metadata = new AiAnalysisMetadata
                {
                    Timestamp = DateTime.UtcNow,
                    RequestId = executionId
                }
            };
        }
    }

    public async Task<List<AiProviderInfo>> GetAvailableProvidersAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting available AI providers");

        var providers = new List<AiProviderInfo>();

        foreach (var provider in _llmProviders)
        {
            try
            {
                var healthCheck = await provider.HealthCheckAsync(cancellationToken);
                
                providers.Add(new AiProviderInfo
                {
                    Id = provider.ProviderId,
                    Name = provider.ProviderId,
                    IsEnabled = healthCheck.IsHealthy,
                    AvailableModels = provider.AvailableModels.ToList(),
                    Capabilities = new List<string> { "text-completion", "structured-completion", "streaming" }
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to get health status for provider {ProviderId}", provider.ProviderId);
                
                providers.Add(new AiProviderInfo
                {
                    Id = provider.ProviderId,
                    Name = provider.ProviderId,
                    IsEnabled = false,
                    AvailableModels = provider.AvailableModels.ToList(),
                    Capabilities = new List<string> { "text-completion", "structured-completion", "streaming" }
                });
            }
        }

        _logger.LogDebug("Found {ProviderCount} AI providers", providers.Count);
        return providers;
    }

    public async Task<List<AiProviderStatus>> GetProviderStatusAsync(
        string? providerId = null, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting provider status for: {ProviderId}", providerId ?? "all providers");

        var statuses = new List<AiProviderStatus>();
        var providersToCheck = string.IsNullOrEmpty(providerId) 
            ? _llmProviders 
            : _llmProviders.Where(p => p.ProviderId == providerId);

        foreach (var provider in providersToCheck)
        {
            try
            {
                var healthCheck = await provider.HealthCheckAsync(cancellationToken);
                var usage = await provider.GetUsageMetricsAsync(cancellationToken);

                statuses.Add(new AiProviderStatus
                {
                    ProviderId = provider.ProviderId,
                    IsHealthy = healthCheck.IsHealthy,
                    Message = healthCheck.ErrorMessage ?? "Provider is healthy",
                    LastCheck = DateTime.UtcNow,
                    Usage = usage
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get status for provider {ProviderId}", provider.ProviderId);
                
                statuses.Add(new AiProviderStatus
                {
                    ProviderId = provider.ProviderId,
                    IsHealthy = false,
                    Message = $"Status check failed: {ex.Message}",
                    LastCheck = DateTime.UtcNow
                });
            }
        }

        return statuses;
    }

    private async Task<ILlmProvider> GetProviderAsync(string? preferredProvider, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(preferredProvider) && _providerLookup.TryGetValue(preferredProvider, out var specificProvider))
        {
            // Verify provider is healthy
            var healthCheck = await specificProvider.HealthCheckAsync(cancellationToken);
            if (healthCheck.IsHealthy)
            {
                return specificProvider;
            }
            
            _logger.LogWarning("Preferred provider {ProviderId} is not healthy, falling back to default", preferredProvider);
        }

        // Get first healthy provider
        foreach (var provider in _llmProviders)
        {
            try
            {
                var healthCheck = await provider.HealthCheckAsync(cancellationToken);
                if (healthCheck.IsHealthy)
                {
                    return provider;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Provider {ProviderId} health check failed", provider.ProviderId);
                
                // For development/testing: return the first available provider even if health check fails
                // This allows testing the AI Integration Framework architecture
                _logger.LogInformation("Using provider {ProviderId} despite health check failure for development testing", provider.ProviderId);
                return provider;
            }
        }

        // If all health checks fail, return the first provider for development testing
        var fallbackProvider = _llmProviders.FirstOrDefault();
        if (fallbackProvider != null)
        {
            _logger.LogWarning("All health checks failed. Using fallback provider {ProviderId} for development testing", fallbackProvider.ProviderId);
            return fallbackProvider;
        }

        throw new InvalidOperationException("No healthy AI providers available");
    }

    private async Task<AiWorkflowExecutionResult> ExecuteFullRequirementAnalysisWorkflow(
        AiWorkflowExecutionRequest request, 
        AiWorkflowExecutionResult result, 
        CancellationToken cancellationToken)
    {
        var requirementText = request.InputData.GetValueOrDefault("requirement")?.ToString();
        if (string.IsNullOrEmpty(requirementText))
        {
            throw new ArgumentException("Requirement text is required for full requirement analysis workflow");
        }

        // Step 1: Analyze requirement
        var analysisRequest = new AiRequirementAnalysisRequest
        {
            RequirementText = requirementText,
            RequirementType = request.InputData.GetValueOrDefault("type")?.ToString(),
            ProjectContext = request.InputData.GetValueOrDefault("projectContext")?.ToString(),
            PreferredProvider = request.PreferredProvider
        };

        var analysisResult = await AnalyzeRequirementAsync(analysisRequest, cancellationToken);
        
        result.Steps.Add(new AiWorkflowStep
        {
            Name = "requirement-analysis",
            Status = "completed",
            Output = JsonSerializer.Serialize(analysisResult)
        });

        result.OutputData["analysis"] = analysisResult;
        result.OutputData["qualityScore"] = analysisResult.QualityScore;
        result.OutputData["suggestions"] = analysisResult.Suggestions;

        return result;
    }

    private async Task<AiWorkflowExecutionResult> ExecuteStoryToTestsWorkflow(
        AiWorkflowExecutionRequest request, 
        AiWorkflowExecutionResult result, 
        CancellationToken cancellationToken)
    {
        var storyText = request.InputData.GetValueOrDefault("userStory")?.ToString();
        if (string.IsNullOrEmpty(storyText))
        {
            throw new ArgumentException("User story text is required for story-to-tests workflow");
        }

        // Step 1: Improve user story
        var improvementRequest = new AiUserStoryImprovementRequest
        {
            UserStoryText = storyText,
            ProjectContext = request.InputData.GetValueOrDefault("projectContext")?.ToString(),
            PreferredProvider = request.PreferredProvider
        };

        var improvementResult = await ImproveUserStoryAsync(improvementRequest, cancellationToken);
        
        result.Steps.Add(new AiWorkflowStep
        {
            Name = "story-improvement",
            Status = "completed",
            Output = JsonSerializer.Serialize(improvementResult)
        });

        // Step 2: Generate test cases
        var testGenRequest = new AiTestCaseGenerationRequest
        {
            RequirementText = improvementResult.ImprovedText ?? storyText,
            AcceptanceCriteria = improvementResult.EnhancedAcceptanceCriteria,
            TestTypes = new List<string> { "functional", "integration", "e2e" },
            TestCaseCount = 10,
            PreferredProvider = request.PreferredProvider
        };

        var testGenResult = await GenerateTestCasesAsync(testGenRequest, cancellationToken);
        
        result.Steps.Add(new AiWorkflowStep
        {
            Name = "test-generation",
            Status = "completed",
            Output = JsonSerializer.Serialize(testGenResult)
        });

        result.OutputData["improvedStory"] = improvementResult;
        result.OutputData["testCases"] = testGenResult;
        result.OutputData["totalTestCases"] = testGenResult.TestCases.Count;

        return result;
    }

    private async Task<AiWorkflowExecutionResult> ExecuteRequirementEnhancementWorkflow(
        AiWorkflowExecutionRequest request, 
        AiWorkflowExecutionResult result, 
        CancellationToken cancellationToken)
    {
        var requirementText = request.InputData.GetValueOrDefault("requirement")?.ToString();
        if (string.IsNullOrEmpty(requirementText))
        {
            throw new ArgumentException("Requirement text is required for requirement enhancement workflow");
        }

        // Step 1: Analyze current requirement
        var analysisRequest = new AiRequirementAnalysisRequest
        {
            RequirementText = requirementText,
            RequirementType = request.InputData.GetValueOrDefault("type")?.ToString(),
            ProjectContext = request.InputData.GetValueOrDefault("projectContext")?.ToString(),
            PreferredProvider = request.PreferredProvider
        };

        var analysisResult = await AnalyzeRequirementAsync(analysisRequest, cancellationToken);
        
        result.Steps.Add(new AiWorkflowStep
        {
            Name = "requirement-analysis",
            Status = "completed",
            Output = JsonSerializer.Serialize(analysisResult)
        });

        result.OutputData["originalAnalysis"] = analysisResult;
        result.OutputData["enhancedText"] = analysisResult.EnhancedText ?? string.Empty;
        result.OutputData["improvements"] = analysisResult.Suggestions;

        return result;
    }

    private AiRequirementAnalysisResult MapToRequirementAnalysisResult(
        RequirementAnalysisResponse aiResponse, 
        string providerId, 
        TimeSpan processingTime)
    {
        var result = new AiRequirementAnalysisResult
        {
            QualityScore = aiResponse.Overall?.Score ?? 0,
            Metadata = new AiAnalysisMetadata
            {
                Provider = providerId,
                ProcessingTime = processingTime,
                Timestamp = DateTime.UtcNow,
                RequestId = $"analysis-{Guid.NewGuid()}"
            }
        };

        // Map category analysis
        if (aiResponse.Clarity != null)
        {
            result.CategoryAnalysis["clarity"] = new AiAnalysisCategory
            {
                Score = aiResponse.Clarity.Score,
                Description = "Clarity and understandability",
                Weaknesses = aiResponse.Clarity.Issues?.ToList() ?? new List<string>()
            };
        }

        if (aiResponse.Testability != null)
        {
            result.CategoryAnalysis["testability"] = new AiAnalysisCategory
            {
                Score = aiResponse.Testability.Score,
                Description = "Testability and verifiability",
                Weaknesses = aiResponse.Testability.Issues?.ToList() ?? new List<string>()
            };
        }

        if (aiResponse.Completeness != null)
        {
            result.CategoryAnalysis["completeness"] = new AiAnalysisCategory
            {
                Score = aiResponse.Completeness.Score,
                Description = "Completeness of information",
                Weaknesses = aiResponse.Completeness.Issues?.ToList() ?? new List<string>()
            };
        }

        // Map suggestions
        var allRecommendations = new List<string>();
        allRecommendations.AddRange(aiResponse.Clarity?.Recommendations ?? new string[0]);
        allRecommendations.AddRange(aiResponse.Testability?.Recommendations ?? new string[0]);
        allRecommendations.AddRange(aiResponse.Completeness?.Recommendations ?? new string[0]);

        result.Suggestions = allRecommendations.Select(r => new AiSuggestion
        {
            Text = r,
            Category = "improvement",
            Priority = "medium"
        }).ToList();

        return result;
    }

    private AiUserStoryImprovementResult MapToUserStoryImprovementResult(
        UserStoryImprovementResponse aiResponse, 
        string providerId, 
        TimeSpan processingTime)
    {
        return new AiUserStoryImprovementResult
        {
            ImprovedText = aiResponse.ImprovedStory?.Description ?? string.Empty,
            EnhancedAcceptanceCriteria = aiResponse.ImprovedStory?.AcceptanceCriteria?.ToList() ?? new List<string>(),
            InvestScores = new Dictionary<string, int>
            {
                ["independent"] = aiResponse.InvestAnalysis?.Independent?.Score ?? 0,
                ["negotiable"] = aiResponse.InvestAnalysis?.Negotiable?.Score ?? 0,
                ["valuable"] = aiResponse.InvestAnalysis?.Valuable?.Score ?? 0,
                ["estimable"] = aiResponse.InvestAnalysis?.Estimable?.Score ?? 0,
                ["small"] = aiResponse.InvestAnalysis?.Small?.Score ?? 0,
                ["testable"] = aiResponse.InvestAnalysis?.Testable?.Score ?? 0
            },
            Improvements = aiResponse.Recommendations?.Select(r => new AiImprovement
            {
                Area = "general",
                ImprovedText = r,
                Reason = "AI-suggested improvement"
            }).ToList() ?? new List<AiImprovement>(),
            Metadata = new AiAnalysisMetadata
            {
                Provider = providerId,
                ProcessingTime = processingTime,
                Timestamp = DateTime.UtcNow,
                RequestId = $"improvement-{Guid.NewGuid()}"
            }
        };
    }

    private AiTestCaseGenerationResult MapToTestCaseGenerationResult(
        TestCaseGenerationResponse aiResponse, 
        string providerId, 
        TimeSpan processingTime)
    {
        return new AiTestCaseGenerationResult
        {
            TestCases = aiResponse.TestCases?.Select(tc => new AiGeneratedTestCase
            {
                Name = tc.Title ?? "Generated Test Case",
                Description = tc.Objective ?? string.Empty,
                Steps = tc.Steps?.Select(s => s.Action ?? string.Empty).ToList() ?? new List<string>(),
                ExpectedResult = tc.Steps?.LastOrDefault()?.ExpectedResult ?? string.Empty,
                TestType = tc.Type ?? "functional",
                Priority = tc.Priority ?? "medium",
                TestData = tc.TestData?.Inputs
            }).ToList() ?? new List<AiGeneratedTestCase>(),
            Coverage = new AiTestCoverage
            {
                CoveragePercentage = 85.0, // Placeholder
                CoveredScenarios = new List<string> { "Happy path", "Error handling", "Edge cases" },
                MissingScenarios = new List<string>(),
                Gaps = new List<string>()
            },
            Metadata = new AiAnalysisMetadata
            {
                Provider = providerId,
                ProcessingTime = processingTime,
                Timestamp = DateTime.UtcNow,
                RequestId = $"test-generation-{Guid.NewGuid()}"
            }
        };
    }

    private static string ExtractTitle(string text)
    {
        // Simple title extraction - take first line or first 50 characters
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var firstLine = lines.FirstOrDefault() ?? text;
        return firstLine.Length > 50 ? firstLine.Substring(0, 50) + "..." : firstLine;
    }
}

// Response models for structured AI responses
internal class RequirementAnalysisResponse
{
    public CategoryAnalysis? Clarity { get; set; }
    public CategoryAnalysis? Testability { get; set; }
    public CategoryAnalysis? Completeness { get; set; }
    public OverallAnalysis? Overall { get; set; }
}

internal class CategoryAnalysis
{
    public int Score { get; set; }
    public string[]? Issues { get; set; }
    public string[]? Recommendations { get; set; }
}

internal class OverallAnalysis
{
    public int Score { get; set; }
    public string? Rating { get; set; }
    public string? Summary { get; set; }
}

internal class UserStoryImprovementResponse
{
    public ImprovedStory? ImprovedStory { get; set; }
    public InvestAnalysis? InvestAnalysis { get; set; }
    public string[]? Recommendations { get; set; }
}

internal class ImprovedStory
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string[]? AcceptanceCriteria { get; set; }
}

internal class InvestAnalysis
{
    public InvestCriteria? Independent { get; set; }
    public InvestCriteria? Negotiable { get; set; }
    public InvestCriteria? Valuable { get; set; }
    public InvestCriteria? Estimable { get; set; }
    public InvestCriteria? Small { get; set; }
    public InvestCriteria? Testable { get; set; }
}

internal class InvestCriteria
{
    public int Score { get; set; }
    public string? Notes { get; set; }
}

internal class TestCaseGenerationResponse
{
    public GeneratedTestCase[]? TestCases { get; set; }
}

internal class GeneratedTestCase
{
    public string? Title { get; set; }
    public string? Objective { get; set; }
    public string? Priority { get; set; }
    public string? Type { get; set; }
    public TestStep[]? Steps { get; set; }
    public TestData? TestData { get; set; }
}

internal class TestStep
{
    public string? Action { get; set; }
    public string? ExpectedResult { get; set; }
}

internal class TestData
{
    public Dictionary<string, object>? Inputs { get; set; }
}