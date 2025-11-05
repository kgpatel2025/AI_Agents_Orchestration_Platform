using DeliveryAutomationPlatform.Core.Models.AI;

namespace DeliveryAutomationPlatform.Core.Services.AI;

/// <summary>
/// Abstraction for Large Language Model providers (Claude, OpenAI, etc.)
/// Provides consistent interface for AI model interactions across different providers
/// </summary>
public interface ILlmProvider
{
    /// <summary>
    /// Provider identifier (e.g., "Claude", "OpenAI")
    /// </summary>
    string ProviderId { get; }

    /// <summary>
    /// Available models for this provider
    /// </summary>
    IReadOnlyList<string> AvailableModels { get; }

    /// <summary>
    /// Generate completion for a single prompt
    /// </summary>
    /// <param name="request">The completion request with prompt and configuration</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>AI completion response</returns>
    Task<LlmCompletionResponse> GenerateCompletionAsync(
        LlmCompletionRequest request, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generate structured completion with JSON response parsing
    /// </summary>
    /// <typeparam name="T">Expected response type</typeparam>
    /// <param name="request">The structured completion request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Parsed structured response</returns>
    Task<T> GenerateStructuredCompletionAsync<T>(
        LlmStructuredRequest<T> request,
        CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Stream completion for real-time response processing
    /// </summary>
    /// <param name="request">The completion request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Async enumerable of completion chunks</returns>
    IAsyncEnumerable<LlmCompletionChunk> StreamCompletionAsync(
        LlmCompletionRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validate provider configuration and connectivity
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Health check result</returns>
    Task<LlmHealthCheckResult> HealthCheckAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Get current usage and rate limit information
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Usage metrics</returns>
    Task<LlmUsageMetrics> GetUsageMetricsAsync(CancellationToken cancellationToken = default);
}