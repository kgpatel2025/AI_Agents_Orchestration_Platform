namespace DeliveryAutomationPlatform.Core.Models.AI;

/// <summary>
/// Request model for LLM completion operations
/// </summary>
public class LlmCompletionRequest
{
    /// <summary>
    /// The prompt text to send to the LLM
    /// </summary>
    public required string Prompt { get; set; }

    /// <summary>
    /// Optional system prompt for context
    /// </summary>
    public string? SystemPrompt { get; set; }

    /// <summary>
    /// Model to use for completion (provider-specific)
    /// </summary>
    public string? Model { get; set; }

    /// <summary>
    /// Temperature for response randomness (0.0 to 1.0)
    /// </summary>
    public double Temperature { get; set; } = 0.7;

    /// <summary>
    /// Maximum tokens to generate
    /// </summary>
    public int MaxTokens { get; set; } = 1000;

    /// <summary>
    /// Additional provider-specific parameters
    /// </summary>
    public Dictionary<string, object>? AdditionalParameters { get; set; }

    /// <summary>
    /// Request timeout in seconds
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Unique identifier for tracking requests
    /// </summary>
    public string RequestId { get; set; } = Guid.NewGuid().ToString();
}

/// <summary>
/// Response model for LLM completion operations
/// </summary>
public class LlmCompletionResponse
{
    /// <summary>
    /// The generated text response
    /// </summary>
    public required string Content { get; set; }

    /// <summary>
    /// Unique identifier matching the request
    /// </summary>
    public required string RequestId { get; set; }

    /// <summary>
    /// Model used for generation
    /// </summary>
    public required string Model { get; set; }

    /// <summary>
    /// Provider that generated the response
    /// </summary>
    public required string Provider { get; set; }

    /// <summary>
    /// Token usage information
    /// </summary>
    public LlmTokenUsage? Usage { get; set; }

    /// <summary>
    /// Time taken to generate response
    /// </summary>
    public TimeSpan ProcessingTime { get; set; }

    /// <summary>
    /// Timestamp when response was generated
    /// </summary>
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Additional metadata from provider
    /// </summary>
    public Dictionary<string, object>? Metadata { get; set; }
}

/// <summary>
/// Structured request for typed LLM responses
/// </summary>
/// <typeparam name="T">Expected response type</typeparam>
public class LlmStructuredRequest<T> where T : class
{
    /// <summary>
    /// Base completion request
    /// </summary>
    public required LlmCompletionRequest CompletionRequest { get; set; }

    /// <summary>
    /// JSON schema for expected response structure
    /// </summary>
    public string? JsonSchema { get; set; }

    /// <summary>
    /// Example of expected response format
    /// </summary>
    public T? ResponseExample { get; set; }

    /// <summary>
    /// Whether to validate response against schema
    /// </summary>
    public bool ValidateResponse { get; set; } = true;

    /// <summary>
    /// Maximum retry attempts for parsing failures
    /// </summary>
    public int MaxRetries { get; set; } = 2;
}

/// <summary>
/// Chunk of streaming completion response
/// </summary>
public class LlmCompletionChunk
{
    /// <summary>
    /// Content delta for this chunk
    /// </summary>
    public required string Content { get; set; }

    /// <summary>
    /// Request identifier
    /// </summary>
    public required string RequestId { get; set; }

    /// <summary>
    /// Sequence number of this chunk
    /// </summary>
    public int SequenceNumber { get; set; }

    /// <summary>
    /// Whether this is the final chunk
    /// </summary>
    public bool IsComplete { get; set; }

    /// <summary>
    /// Timestamp for this chunk
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Token usage statistics
/// </summary>
public class LlmTokenUsage
{
    /// <summary>
    /// Tokens used in the prompt
    /// </summary>
    public int PromptTokens { get; set; }

    /// <summary>
    /// Tokens generated in completion
    /// </summary>
    public int CompletionTokens { get; set; }

    /// <summary>
    /// Total tokens used
    /// </summary>
    public int TotalTokens => PromptTokens + CompletionTokens;

    /// <summary>
    /// Estimated cost for this request
    /// </summary>
    public decimal? EstimatedCost { get; set; }
}

/// <summary>
/// Health check result for LLM provider
/// </summary>
public class LlmHealthCheckResult
{
    /// <summary>
    /// Whether the provider is healthy
    /// </summary>
    public bool IsHealthy { get; set; }

    /// <summary>
    /// Provider identifier
    /// </summary>
    public required string Provider { get; set; }

    /// <summary>
    /// Response time for health check
    /// </summary>
    public TimeSpan ResponseTime { get; set; }

    /// <summary>
    /// Any error message if unhealthy
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Available models from provider
    /// </summary>
    public List<string>? AvailableModels { get; set; }

    /// <summary>
    /// Timestamp of health check
    /// </summary>
    public DateTime CheckedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Usage metrics for LLM provider
/// </summary>
public class LlmUsageMetrics
{
    /// <summary>
    /// Provider identifier
    /// </summary>
    public required string Provider { get; set; }

    /// <summary>
    /// Current period usage
    /// </summary>
    public LlmTokenUsage CurrentPeriodUsage { get; set; } = new();

    /// <summary>
    /// Rate limit information
    /// </summary>
    public LlmRateLimit? RateLimit { get; set; }

    /// <summary>
    /// Number of requests in current period
    /// </summary>
    public int RequestCount { get; set; }

    /// <summary>
    /// Period start time
    /// </summary>
    public DateTime PeriodStart { get; set; }

    /// <summary>
    /// Period end time
    /// </summary>
    public DateTime PeriodEnd { get; set; }
}

/// <summary>
/// Rate limit information
/// </summary>
public class LlmRateLimit
{
    /// <summary>
    /// Requests per minute limit
    /// </summary>
    public int? RequestsPerMinute { get; set; }

    /// <summary>
    /// Tokens per minute limit
    /// </summary>
    public int? TokensPerMinute { get; set; }

    /// <summary>
    /// Remaining requests in current window
    /// </summary>
    public int? RemainingRequests { get; set; }

    /// <summary>
    /// Remaining tokens in current window
    /// </summary>
    public int? RemainingTokens { get; set; }

    /// <summary>
    /// When rate limit resets
    /// </summary>
    public DateTime? ResetTime { get; set; }
}