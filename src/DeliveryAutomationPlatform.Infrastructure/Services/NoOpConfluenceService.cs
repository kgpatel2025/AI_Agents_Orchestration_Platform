using DeliveryAutomationPlatform.Core.Models.Requirements;
using DeliveryAutomationPlatform.Core.Services.Requirements;
using Microsoft.Extensions.Logging;

namespace DeliveryAutomationPlatform.Infrastructure.Services;

/// <summary>
/// No-operation Confluence service for environments without Confluence integration
/// </summary>
public class NoOpConfluenceService : IConfluenceService
{
    private readonly ILogger<NoOpConfluenceService> _logger;

    public NoOpConfluenceService(ILogger<NoOpConfluenceService> logger)
    {
        _logger = logger;
    }

    public Task<ExtractedContent> ExtractPageContentAsync(string pageId)
    {
        _logger.LogInformation("Confluence service not configured. Returning placeholder content for page {PageId}", pageId);
        
        return Task.FromResult(new ExtractedContent
        {
            Title = $"Confluence Page {pageId}",
            RawText = "[Confluence integration not configured. Enable Confluence service for full functionality.]",
            Metadata = new Dictionary<string, object>
            {
                ["PageId"] = pageId,
                ["Source"] = "Confluence",
                ["Status"] = "NotConfigured",
                ["ProcessedAt"] = DateTime.UtcNow
            }
        });
    }

    public Task<bool> IsConnectedAsync()
    {
        _logger.LogDebug("Confluence service not configured");
        return Task.FromResult(false);
    }
}