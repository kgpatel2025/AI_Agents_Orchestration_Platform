using System.Net.Http;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using DeliveryAutomationPlatform.Core.Models.AI;
using DeliveryAutomationPlatform.Core.Services.AI;

namespace DeliveryAutomationPlatform.Infrastructure.Services.AI;

/// <summary>
/// Claude AI provider implementation using Anthropic's API
/// </summary>
public class ClaudeAiProvider : ILlmProvider
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ClaudeAiProvider> _logger;
    private readonly ClaudeConfiguration _config;
    private readonly string _baseUrl;

    public string ProviderId => "Claude";

    public IReadOnlyList<string> AvailableModels { get; }

    public ClaudeAiProvider(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<ClaudeAiProvider> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        _config = configuration.GetSection("AI:Claude").Get<ClaudeConfiguration>() 
                  ?? throw new InvalidOperationException("Claude configuration not found");

        _baseUrl = _config.BaseUrl;

        AvailableModels = new[]
        {
            "claude-3-5-sonnet-20241022",
            "claude-3-5-haiku-20241022", 
            "claude-3-opus-20240229",
            "claude-3-sonnet-20240229",
            "claude-3-haiku-20240307"
        };

        ConfigureHttpClient();
    }

    private void ConfigureHttpClient()
    {
        _httpClient.BaseAddress = new Uri(_baseUrl);
        _httpClient.DefaultRequestHeaders.Add("x-api-key", _config.ApiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
        _httpClient.Timeout = TimeSpan.FromSeconds(_config.TimeoutSeconds);
    }

    public async Task<LlmCompletionResponse> GenerateCompletionAsync(
        LlmCompletionRequest request, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Generating Claude completion for request {RequestId}", request.RequestId);

        try
        {
            var claudeRequest = BuildClaudeRequest(request);
            var jsonContent = JsonSerializer.Serialize(claudeRequest, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            });

            var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");
            var startTime = DateTime.UtcNow;

            var response = await _httpClient.PostAsync("/messages", httpContent, cancellationToken);
            var processingTime = DateTime.UtcNow - startTime;

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Claude API error: {StatusCode} - {Content}", response.StatusCode, errorContent);
                throw new HttpRequestException($"Claude API error: {response.StatusCode} - {errorContent}");
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var claudeResponse = JsonSerializer.Deserialize<ClaudeApiResponse>(responseContent, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            });

            var completion = new LlmCompletionResponse
            {
                Content = claudeResponse?.Content?.FirstOrDefault()?.Text ?? string.Empty,
                RequestId = request.RequestId,
                Model = claudeResponse?.Model ?? request.Model ?? AvailableModels[0],
                Provider = ProviderId,
                ProcessingTime = processingTime,
                Usage = new LlmTokenUsage
                {
                    PromptTokens = claudeResponse?.Usage?.InputTokens ?? 0,
                    CompletionTokens = claudeResponse?.Usage?.OutputTokens ?? 0,
                    EstimatedCost = CalculateEstimatedCost(claudeResponse?.Usage, claudeResponse?.Model)
                },
                Metadata = new Dictionary<string, object>
                {
                    ["stop_reason"] = claudeResponse?.StopReason ?? "unknown",
                    ["stop_sequence"] = claudeResponse?.StopSequence ?? string.Empty
                }
            };            _logger.LogInformation("Claude completion generated successfully for request {RequestId} in {ProcessingTime}ms", 
                request.RequestId, processingTime.TotalMilliseconds);

            return completion;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate Claude completion for request {RequestId}", request.RequestId);
            throw new InvalidOperationException($"Claude completion failed for request {request.RequestId}", ex);
        }
    }

    public async Task<T> GenerateStructuredCompletionAsync<T>(
        LlmStructuredRequest<T> request,
        CancellationToken cancellationToken = default) where T : class
    {
        _logger.LogInformation("Generating structured Claude completion for request {RequestId}", 
            request.CompletionRequest.RequestId);

        try
        {
            // Add JSON formatting instructions to the prompt
            var enhancedPrompt = $"{request.CompletionRequest.Prompt}\n\n" +
                                $"Please respond with valid JSON only. " +
                                $"Do not include any explanatory text before or after the JSON.";

            if (!string.IsNullOrEmpty(request.JsonSchema))
            {
                enhancedPrompt += $"\n\nExpected JSON schema:\n{request.JsonSchema}";
            }

            var enhancedRequest = new LlmCompletionRequest
            {
                Prompt = enhancedPrompt,
                SystemPrompt = request.CompletionRequest.SystemPrompt,
                Model = request.CompletionRequest.Model,
                Temperature = Math.Min(request.CompletionRequest.Temperature, 0.3), // Lower temperature for structured output
                MaxTokens = request.CompletionRequest.MaxTokens,
                RequestId = request.CompletionRequest.RequestId,
                TimeoutSeconds = request.CompletionRequest.TimeoutSeconds,
                AdditionalParameters = request.CompletionRequest.AdditionalParameters
            };

            var attempts = 0;
            Exception? lastException = null;

            while (attempts <= request.MaxRetries)
            {
                try
                {
                    var response = await GenerateCompletionAsync(enhancedRequest, cancellationToken);
                    var cleanedContent = response.Content.Trim();
                    
                    // Remove potential markdown code block markers
                    if (cleanedContent.StartsWith("```json"))
                    {
                        cleanedContent = cleanedContent.Substring(7);
                    }
                    if (cleanedContent.StartsWith("```"))
                    {
                        cleanedContent = cleanedContent.Substring(3);
                    }
                    if (cleanedContent.EndsWith("```"))
                    {
                        cleanedContent = cleanedContent.Substring(0, cleanedContent.Length - 3);
                    }

                    var result = JsonSerializer.Deserialize<T>(cleanedContent.Trim(), new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                        PropertyNameCaseInsensitive = true
                    });

                    if (result != null)
                    {
                        _logger.LogInformation("Successfully parsed structured response for request {RequestId} on attempt {Attempt}", 
                            request.CompletionRequest.RequestId, attempts + 1);
                        return result;
                    }
                }
                catch (JsonException ex)
                {
                    lastException = ex;
                    _logger.LogWarning(ex, "JSON parsing failed for request {RequestId} on attempt {Attempt}", 
                        request.CompletionRequest.RequestId, attempts + 1);
                }

                attempts++;
            }

            throw new InvalidOperationException(
                $"Failed to generate valid structured response after {request.MaxRetries + 1} attempts. Last error: {lastException?.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate structured Claude completion for request {RequestId}", 
                request.CompletionRequest.RequestId);
            throw new InvalidOperationException($"Structured Claude completion failed for request {request.CompletionRequest.RequestId}", ex);
        }
    }

    public async IAsyncEnumerable<LlmCompletionChunk> StreamCompletionAsync(
        LlmCompletionRequest request,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting Claude streaming completion for request {RequestId}", request.RequestId);

        var claudeRequest = BuildClaudeRequest(request);
        claudeRequest.Stream = true;

        var jsonContent = JsonSerializer.Serialize(claudeRequest, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        });

        var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");
        
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/messages")
        {
            Content = httpContent
        };

        using var response = await _httpClient.SendAsync(httpRequest, 
            HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Claude streaming API error: {StatusCode} - {Content}", response.StatusCode, errorContent);
            throw new HttpRequestException($"Claude streaming API error: {response.StatusCode} - {errorContent}");
        }

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        var sequenceNumber = 0;
        string? line;

        while ((line = await reader.ReadLineAsync()) != null)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data: "))
                continue;

            var data = line.Substring(6);
            if (data == "[DONE]")
            {
                yield return new LlmCompletionChunk
                {
                    Content = string.Empty,
                    RequestId = request.RequestId,
                    SequenceNumber = sequenceNumber,
                    IsComplete = true
                };
                break;
            }

            var chunk = ProcessStreamEvent(data, request.RequestId, sequenceNumber);
            if (chunk != null)
            {
                sequenceNumber++;
                yield return chunk;
            }
        }

        _logger.LogInformation("Claude streaming completion finished for request {RequestId}", request.RequestId);
    }

    private LlmCompletionChunk? ProcessStreamEvent(string data, string requestId, int sequenceNumber)
    {
        try
        {
            var eventData = JsonSerializer.Deserialize<ClaudeStreamEvent>(data, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            });

            if (eventData?.Type == "content_block_delta" && eventData.Delta?.Text != null)
            {
                return new LlmCompletionChunk
                {
                    Content = eventData.Delta.Text,
                    RequestId = requestId,
                    SequenceNumber = sequenceNumber,
                    IsComplete = false
                };
            }
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Failed to parse Claude stream event - Data: {Data}", data);
        }

        return null;
    }

    public async Task<LlmHealthCheckResult> HealthCheckAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Performing Claude health check");

        var startTime = DateTime.UtcNow;
        
        try
        {
            // Simple health check using a minimal completion request
            var healthRequest = new LlmCompletionRequest
            {
                Prompt = "Hello",
                Model = AvailableModels[AvailableModels.Count - 1], // Use fastest model for health check
                MaxTokens = 10,
                Temperature = 0.1,
                RequestId = $"health-check-{Guid.NewGuid()}"
            };

            await GenerateCompletionAsync(healthRequest, cancellationToken);
            var responseTime = DateTime.UtcNow - startTime;

            return new LlmHealthCheckResult
            {
                IsHealthy = true,
                Provider = ProviderId,
                ResponseTime = responseTime,
                AvailableModels = AvailableModels.ToList()
            };
        }
        catch (Exception ex)
        {
            var responseTime = DateTime.UtcNow - startTime;
            _logger.LogError(ex, "Claude health check failed");

            return new LlmHealthCheckResult
            {
                IsHealthy = false,
                Provider = ProviderId,
                ResponseTime = responseTime,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<LlmUsageMetrics> GetUsageMetricsAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Retrieving Claude usage metrics");

        // Note: Anthropic doesn't provide a direct usage API endpoint
        // This would typically be implemented with local tracking or billing API
        // For now, returning basic metrics structure

        return new LlmUsageMetrics
        {
            Provider = ProviderId,
            CurrentPeriodUsage = new LlmTokenUsage
            {
                PromptTokens = 0,
                CompletionTokens = 0,
                EstimatedCost = 0
            },
            RequestCount = 0,
            PeriodStart = DateTime.UtcNow.Date,
            PeriodEnd = DateTime.UtcNow.Date.AddDays(1),
            RateLimit = new LlmRateLimit
            {
                RequestsPerMinute = _config.RequestsPerMinute,
                TokensPerMinute = _config.TokensPerMinute,
                RemainingRequests = _config.RequestsPerMinute, // Would be tracked in real implementation
                RemainingTokens = _config.TokensPerMinute,
                ResetTime = DateTime.UtcNow.AddMinutes(1)
            }
        };
    }

    private ClaudeApiRequest BuildClaudeRequest(LlmCompletionRequest request)
    {
        var messages = new List<ClaudeMessage>();

        if (!string.IsNullOrEmpty(request.SystemPrompt))
        {
            // System message is handled separately in Claude API
        }

        messages.Add(new ClaudeMessage
        {
            Role = "user",
            Content = request.Prompt
        });

        return new ClaudeApiRequest
        {
            Model = request.Model ?? _config.DefaultModel ?? AvailableModels[0],
            MaxTokens = request.MaxTokens,
            Temperature = request.Temperature,
            Messages = messages,
            System = request.SystemPrompt,
            Stream = false
        };
    }

    private static decimal? CalculateEstimatedCost(ClaudeUsage? usage, string? model)
    {
        if (usage == null || string.IsNullOrEmpty(model))
            return null;

        // Claude pricing (as of 2024) - simplified calculation
        var pricing = model switch
        {
            "claude-3-opus-20240229" => (Input: 15.00m, Output: 75.00m), // per 1M tokens
            "claude-3-5-sonnet-20241022" => (Input: 3.00m, Output: 15.00m),
            "claude-3-sonnet-20240229" => (Input: 3.00m, Output: 15.00m),
            "claude-3-haiku-20240307" => (Input: 0.25m, Output: 1.25m),
            "claude-3-5-haiku-20241022" => (Input: 1.00m, Output: 5.00m),
            _ => (Input: 3.00m, Output: 15.00m) // Default to Sonnet pricing
        };

        var inputCost = (usage.InputTokens / 1_000_000m) * pricing.Input;
        var outputCost = (usage.OutputTokens / 1_000_000m) * pricing.Output;

        return inputCost + outputCost;
    }
}

/// <summary>
/// Claude configuration settings
/// </summary>
public class ClaudeConfiguration
{
    public required string ApiKey { get; set; }
    public string? DefaultModel { get; set; }
    public string BaseUrl { get; set; } = "https://api.anthropic.com/v1";
    public int TimeoutSeconds { get; set; } = 30;
    public int RequestsPerMinute { get; set; } = 1000;
    public int TokensPerMinute { get; set; } = 40000;
}

/// <summary>
/// Claude API request model
/// </summary>
internal class ClaudeApiRequest
{
    public required string Model { get; set; }
    public int MaxTokens { get; set; }
    public double Temperature { get; set; }
    public required List<ClaudeMessage> Messages { get; set; }
    public string? System { get; set; }
    public bool Stream { get; set; }
}

/// <summary>
/// Claude message model
/// </summary>
internal class ClaudeMessage
{
    public required string Role { get; set; }
    public required string Content { get; set; }
}

/// <summary>
/// Claude API response model
/// </summary>
internal class ClaudeApiResponse
{
    public required string Id { get; set; }
    public required string Type { get; set; }
    public required string Role { get; set; }
    public required string Model { get; set; }
    public List<ClaudeContent>? Content { get; set; }
    public string? StopReason { get; set; }
    public string? StopSequence { get; set; }
    public ClaudeUsage? Usage { get; set; }
}

/// <summary>
/// Claude content model
/// </summary>
internal class ClaudeContent
{
    public required string Type { get; set; }
    public string? Text { get; set; }
}

/// <summary>
/// Claude usage model
/// </summary>
internal class ClaudeUsage
{
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
}

/// <summary>
/// Claude streaming event model
/// </summary>
internal class ClaudeStreamEvent
{
    public required string Type { get; set; }
    public ClaudeStreamDelta? Delta { get; set; }
}

/// <summary>
/// Claude streaming delta model
/// </summary>
internal class ClaudeStreamDelta
{
    public string? Text { get; set; }
}