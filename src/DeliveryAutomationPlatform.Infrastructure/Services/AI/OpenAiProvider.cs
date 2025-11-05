using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using DeliveryAutomationPlatform.Core.Models.AI;
using DeliveryAutomationPlatform.Core.Services.AI;

namespace DeliveryAutomationPlatform.Infrastructure.Services.AI;

/// <summary>
/// OpenAI provider implementation using OpenAI's Chat Completions API
/// </summary>
public class OpenAiProvider : ILlmProvider
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenAiProvider> _logger;
    private readonly OpenAiConfiguration _config;
    private readonly string _baseUrl;

    public string ProviderId => "OpenAI";

    public IReadOnlyList<string> AvailableModels { get; }

    public OpenAiProvider(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<OpenAiProvider> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        _config = configuration.GetSection("AI:OpenAI").Get<OpenAiConfiguration>() 
                  ?? throw new InvalidOperationException("OpenAI configuration not found");

        _baseUrl = _config.BaseUrl;

        AvailableModels = new[]
        {
            "gpt-4o",
            "gpt-4o-mini",
            "gpt-4-turbo",
            "gpt-4",
            "gpt-3.5-turbo"
        };

        ConfigureHttpClient();
    }

    private void ConfigureHttpClient()
    {
        _httpClient.BaseAddress = new Uri(_baseUrl);
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_config.ApiKey}");
        _httpClient.Timeout = TimeSpan.FromSeconds(_config.TimeoutSeconds);
    }

    public async Task<LlmCompletionResponse> GenerateCompletionAsync(
        LlmCompletionRequest request, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Generating OpenAI completion for request {RequestId}", request.RequestId);

        try
        {
            var openAiRequest = BuildOpenAiRequest(request);
            var jsonContent = JsonSerializer.Serialize(openAiRequest, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");
            var startTime = DateTime.UtcNow;

            var response = await _httpClient.PostAsync("/chat/completions", httpContent, cancellationToken);
            var processingTime = DateTime.UtcNow - startTime;

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("OpenAI API error: {StatusCode} - {Content}", response.StatusCode, errorContent);
                throw new HttpRequestException($"OpenAI API error: {response.StatusCode} - {errorContent}");
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var openAiResponse = JsonSerializer.Deserialize<OpenAiApiResponse>(responseContent, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            var completion = new LlmCompletionResponse
            {
                Content = openAiResponse?.Choices?.FirstOrDefault()?.Message?.Content ?? string.Empty,
                RequestId = request.RequestId,
                Model = openAiResponse?.Model ?? request.Model ?? AvailableModels[0],
                Provider = ProviderId,
                ProcessingTime = processingTime,
                Usage = new LlmTokenUsage
                {
                    PromptTokens = openAiResponse?.Usage?.PromptTokens ?? 0,
                    CompletionTokens = openAiResponse?.Usage?.CompletionTokens ?? 0,
                    EstimatedCost = CalculateEstimatedCost(openAiResponse?.Usage, openAiResponse?.Model)
                },
                Metadata = new Dictionary<string, object>
                {
                    ["finish_reason"] = openAiResponse?.Choices?.FirstOrDefault()?.FinishReason ?? "unknown",
                    ["created"] = openAiResponse?.Created ?? 0
                }
            };

            _logger.LogInformation("OpenAI completion generated successfully for request {RequestId}", request.RequestId);
            return completion;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate OpenAI completion for request {RequestId}", request.RequestId);
            throw new InvalidOperationException($"OpenAI completion failed for request {request.RequestId}: {ex.Message}", ex);
        }
    }

    public async Task<T> GenerateStructuredCompletionAsync<T>(
        LlmStructuredRequest<T> request,
        CancellationToken cancellationToken = default) where T : class
    {
        _logger.LogInformation("Generating structured OpenAI completion for request {RequestId}", request.CompletionRequest.RequestId);

        var response = await GenerateCompletionAsync(request.CompletionRequest, cancellationToken);
        
        try
        {
            var result = JsonSerializer.Deserialize<T>(response.Content, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            
            if (result == null)
            {
                throw new InvalidOperationException($"Failed to deserialize OpenAI response to type {typeof(T).Name}");
            }

            return result;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse structured response for request {RequestId}", request.CompletionRequest.RequestId);
            throw new InvalidOperationException($"Invalid JSON response from OpenAI for request {request.CompletionRequest.RequestId}: {ex.Message}", ex);
        }
    }

    public async IAsyncEnumerable<LlmCompletionChunk> StreamCompletionAsync(
        LlmCompletionRequest request,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting OpenAI streaming completion for request {RequestId}", request.RequestId);

        var openAiRequest = BuildOpenAiRequest(request);
        openAiRequest.Stream = true;

        var jsonContent = JsonSerializer.Serialize(openAiRequest, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");
        
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/chat/completions")
        {
            Content = httpContent
        };

        var response = await _httpClient.SendAsync(httpRequest, 
            HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("OpenAI streaming API error: {StatusCode} - {Content}", response.StatusCode, errorContent);
            throw new HttpRequestException($"OpenAI streaming API error: {response.StatusCode} - {errorContent}");
        }

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        var sequenceNumber = 0;
        string? line;
        while ((line = await reader.ReadLineAsync()) != null)
        {
            if (cancellationToken.IsCancellationRequested)
                yield break;

            if (string.IsNullOrWhiteSpace(line))
                continue;

            if (line.StartsWith("data: "))
            {
                var data = line.Substring(6);
                
                if (data == "[DONE]")
                    break;

                var chunk = ProcessStreamEvent(data, request.RequestId, sequenceNumber++);
                if (chunk != null)
                    yield return chunk;
            }
        }

        _logger.LogInformation("OpenAI streaming completion completed for request {RequestId}", request.RequestId);
    }

    private LlmCompletionChunk? ProcessStreamEvent(string data, string requestId, int sequenceNumber)
    {
        try
        {
            var streamResponse = JsonSerializer.Deserialize<OpenAiStreamResponse>(data, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            var delta = streamResponse?.Choices?.FirstOrDefault()?.Delta;
            if (delta?.Content == null)
                return null;

            return new LlmCompletionChunk
            {
                Content = delta.Content,
                RequestId = requestId,
                SequenceNumber = sequenceNumber,
                IsComplete = streamResponse?.Choices?.FirstOrDefault()?.FinishReason != null
            };
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Failed to parse OpenAI stream event: {Data}", data);
            return null;
        }
    }

    public async Task<LlmHealthCheckResult> HealthCheckAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Performing OpenAI health check");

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
            _logger.LogError(ex, "OpenAI health check failed");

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
        _logger.LogInformation("Retrieving OpenAI usage metrics");

        // Note: OpenAI doesn't provide a direct usage API endpoint in chat completions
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
                RemainingTokens = _config.TokensPerMinute
            }
        };
    }

    private OpenAiApiRequest BuildOpenAiRequest(LlmCompletionRequest request)
    {
        var messages = new List<OpenAiMessage>();

        if (!string.IsNullOrEmpty(request.SystemPrompt))
        {
            messages.Add(new OpenAiMessage
            {
                Role = "system",
                Content = request.SystemPrompt
            });
        }

        messages.Add(new OpenAiMessage
        {
            Role = "user",
            Content = request.Prompt
        });

        return new OpenAiApiRequest
        {
            Model = request.Model ?? _config.DefaultModel ?? AvailableModels[0],
            MaxTokens = request.MaxTokens,
            Temperature = request.Temperature,
            Messages = messages,
            Stream = false
        };
    }

    private static decimal? CalculateEstimatedCost(OpenAiUsage? usage, string? model)
    {
        if (usage == null || string.IsNullOrEmpty(model))
            return null;

        // OpenAI pricing (as of 2024) - simplified calculation
        var pricing = model switch
        {
            "gpt-4o" => (Input: 5.00m, Output: 15.00m), // per 1M tokens
            "gpt-4o-mini" => (Input: 0.150m, Output: 0.600m),
            "gpt-4-turbo" => (Input: 10.00m, Output: 30.00m),
            "gpt-4" => (Input: 30.00m, Output: 60.00m),
            "gpt-3.5-turbo" => (Input: 0.500m, Output: 1.500m),
            _ => (Input: 5.00m, Output: 15.00m) // Default to GPT-4o pricing
        };

        var inputCost = (usage.PromptTokens / 1_000_000m) * pricing.Input;
        var outputCost = (usage.CompletionTokens / 1_000_000m) * pricing.Output;

        return inputCost + outputCost;
    }
}

/// <summary>
/// OpenAI configuration settings
/// </summary>
public class OpenAiConfiguration
{
    public required string ApiKey { get; set; }
    public string? DefaultModel { get; set; }
    public string BaseUrl { get; set; } = "https://api.openai.com/v1";
    public int TimeoutSeconds { get; set; } = 30;
    public int RequestsPerMinute { get; set; } = 3500;
    public int TokensPerMinute { get; set; } = 90000;
}

/// <summary>
/// OpenAI API request model
/// </summary>
internal class OpenAiApiRequest
{
    public required string Model { get; set; }
    
    [JsonPropertyName("max_tokens")]
    public int MaxTokens { get; set; }
    
    public double Temperature { get; set; }
    public required List<OpenAiMessage> Messages { get; set; }
    public bool Stream { get; set; }
}

/// <summary>
/// OpenAI message model
/// </summary>
internal class OpenAiMessage
{
    public required string Role { get; set; }
    public required string Content { get; set; }
}

/// <summary>
/// OpenAI API response model
/// </summary>
internal class OpenAiApiResponse
{
    public string? Model { get; set; }
    public List<OpenAiChoice>? Choices { get; set; }
    public OpenAiUsage? Usage { get; set; }
    public long Created { get; set; }
}

/// <summary>
/// OpenAI choice model
/// </summary>
internal class OpenAiChoice
{
    public OpenAiMessage? Message { get; set; }
    public string? FinishReason { get; set; }
}

/// <summary>
/// OpenAI streaming response model
/// </summary>
internal class OpenAiStreamResponse
{
    public string? Model { get; set; }
    public List<OpenAiStreamChoice>? Choices { get; set; }
    public long Created { get; set; }
}

/// <summary>
/// OpenAI streaming choice model
/// </summary>
internal class OpenAiStreamChoice
{
    public OpenAiDelta? Delta { get; set; }
    public string? FinishReason { get; set; }
}

/// <summary>
/// OpenAI delta model for streaming
/// </summary>
internal class OpenAiDelta
{
    public string? Content { get; set; }
    public string? Role { get; set; }
}

/// <summary>
/// OpenAI usage model
/// </summary>
internal class OpenAiUsage
{
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public int TotalTokens { get; set; }
}