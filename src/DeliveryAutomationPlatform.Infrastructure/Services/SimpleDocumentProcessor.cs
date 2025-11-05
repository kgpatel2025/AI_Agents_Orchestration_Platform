using DeliveryAutomationPlatform.Core.Models.Requirements;
using DeliveryAutomationPlatform.Core.Services.Requirements;
using Microsoft.Extensions.Logging;
using System.Text;

namespace DeliveryAutomationPlatform.Infrastructure.Services;

/// <summary>
/// Simple document processor implementation for basic text extraction
/// </summary>
public class SimpleDocumentProcessor : IDocumentProcessor
{
    private readonly ILogger<SimpleDocumentProcessor> _logger;

    public SimpleDocumentProcessor(ILogger<SimpleDocumentProcessor> logger)
    {
        _logger = logger;
    }

    public async Task<ExtractedContent> ProcessDocumentAsync(byte[] documentContent, string documentType)
    {
        _logger.LogInformation("Processing document of type {DocumentType}", documentType);

        try
        {
            return documentType.ToLowerInvariant() switch
            {
                "txt" or "text" => await ProcessTextDocumentAsync(documentContent),
                "docx" or "doc" => await ProcessWordDocumentAsync(documentContent),
                "pdf" => await ProcessPdfDocumentAsync(documentContent),
                _ => await ProcessAsTextAsync(documentContent, documentType)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process document of type {DocumentType}", documentType);
            throw new InvalidOperationException($"Failed to process document: {ex.Message}", ex);
        }
    }

    public Task<bool> SupportedDocumentTypeAsync(string documentType)
    {
        var supportedTypes = new[] { "txt", "text", "docx", "doc", "pdf", "md", "markdown" };
        var isSupported = supportedTypes.Contains(documentType.ToLowerInvariant());
        
        _logger.LogDebug("Document type {DocumentType} supported: {IsSupported}", documentType, isSupported);
        return Task.FromResult(isSupported);
    }

    private async Task<ExtractedContent> ProcessTextDocumentAsync(byte[] documentContent)
    {
        var text = Encoding.UTF8.GetString(documentContent);
        
        return await Task.FromResult(new ExtractedContent
        {
            Title = ExtractTitle(text),
            RawText = text,
            Metadata = new Dictionary<string, object>
            {
                ["DocumentType"] = "text",
                ["ProcessedAt"] = DateTime.UtcNow,
                ["CharacterCount"] = text.Length,
                ["LineCount"] = text.Split('\n').Length
            }
        });
    }

    private async Task<ExtractedContent> ProcessWordDocumentAsync(byte[] documentContent)
    {
        // For enterprise implementation, would use DocumentFormat.OpenXml or similar
        // For now, treat as text if possible
        _logger.LogWarning("Word document processing not fully implemented. Attempting text extraction.");
        
        try
        {
            var text = Encoding.UTF8.GetString(documentContent);
            return await ProcessTextDocumentAsync(documentContent);
        }
        catch
        {
            return new ExtractedContent
            {
                Title = "Word Document",
                RawText = "[Word document processing requires full implementation]",
                Metadata = new Dictionary<string, object>
                {
                    ["DocumentType"] = "docx",
                    ["ProcessedAt"] = DateTime.UtcNow,
                    ["Status"] = "PartiallySupported"
                }
            };
        }
    }

    private async Task<ExtractedContent> ProcessPdfDocumentAsync(byte[] documentContent)
    {
        // For enterprise implementation, would use iTextSharp or similar
        _logger.LogWarning("PDF document processing not fully implemented.");
        
        return await Task.FromResult(new ExtractedContent
        {
            Title = "PDF Document",
            RawText = "[PDF document processing requires full implementation]",
            Metadata = new Dictionary<string, object>
            {
                ["DocumentType"] = "pdf",
                ["ProcessedAt"] = DateTime.UtcNow,
                ["Status"] = "NotSupported",
                ["SizeBytes"] = documentContent.Length
            }
        });
    }

    private async Task<ExtractedContent> ProcessAsTextAsync(byte[] documentContent, string documentType)
    {
        _logger.LogInformation("Attempting to process {DocumentType} as plain text", documentType);
        
        try
        {
            var text = Encoding.UTF8.GetString(documentContent);
            return await ProcessTextDocumentAsync(documentContent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process {DocumentType} as text", documentType);
            
            return new ExtractedContent
            {
                Title = $"Unknown Document ({documentType})",
                RawText = $"[Unable to process document of type {documentType}]",
                Metadata = new Dictionary<string, object>
                {
                    ["DocumentType"] = documentType,
                    ["ProcessedAt"] = DateTime.UtcNow,
                    ["Status"] = "Failed",
                    ["Error"] = ex.Message
                }
            };
        }
    }

    private static string ExtractTitle(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "Untitled Document";

        // Simple title extraction - first non-empty line
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var firstLine = lines.FirstOrDefault()?.Trim();
        
        if (string.IsNullOrWhiteSpace(firstLine))
            return "Untitled Document";

        // Limit title length
        if (firstLine.Length > 100)
            firstLine = firstLine.Substring(0, 97) + "...";

        return firstLine;
    }
}