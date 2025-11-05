using DeliveryAutomationPlatform.Core.Models.Requirements;
using Microsoft.Extensions.Logging;

namespace DeliveryAutomationPlatform.Core.Services.Requirements;

public class DocumentProcessor : IDocumentProcessor
{
    private readonly ILogger<DocumentProcessor> _logger;

    public DocumentProcessor(ILogger<DocumentProcessor> logger)
    {
        _logger = logger;
    }

    public async Task<ExtractedContent> ProcessDocumentAsync(byte[] documentContent, string documentType)
    {
        return documentType.ToLower() switch
        {
            "pdf" => await ProcessPdfAsync(documentContent),
            "docx" or "doc" => await ProcessWordAsync(documentContent),
            "txt" => await ProcessTextAsync(documentContent),
            _ => throw new NotSupportedException($"Document type {documentType} is not supported")
        };
    }

    public Task<bool> SupportedDocumentTypeAsync(string documentType)
    {
        var supportedTypes = new[] { "pdf", "docx", "doc", "txt" };
        return Task.FromResult(supportedTypes.Contains(documentType.ToLower()));
    }

    private Task<ExtractedContent> ProcessPdfAsync(byte[] content)
    {
        // TODO: Implement actual PDF processing using libraries like iTextSharp or PDFsharp
        _logger.LogInformation("Processing PDF document");
        
        // Placeholder implementation
        var result = new ExtractedContent
        {
            RawText = "Extracted text from PDF",
            Title = "PDF Document Title",
            Description = "Extracted description from PDF document",
            AcceptanceCriteria = "Extracted acceptance criteria from PDF",
            RequirementSections = new List<RequirementSection>
            {
                new() { Type = "Title", Content = "PDF Document Title" },
                new() { Type = "Description", Content = "Extracted description from PDF document" }
            }
        };
        return Task.FromResult(result);
    }

    private Task<ExtractedContent> ProcessWordAsync(byte[] content)
    {
        // TODO: Implement actual Word document processing using OpenXML SDK
        _logger.LogInformation("Processing Word document");
        
        // Placeholder implementation
        var result = new ExtractedContent
        {
            RawText = "Extracted text from Word document",
            Title = "Word Document Title",
            Description = "Extracted description from Word document",
            AcceptanceCriteria = "Extracted acceptance criteria from Word document",
            RequirementSections = new List<RequirementSection>
            {
                new() { Type = "Title", Content = "Word Document Title" },
                new() { Type = "Description", Content = "Extracted description from Word document" }
            }
        };
        return Task.FromResult(result);
    }

    private Task<ExtractedContent> ProcessTextAsync(byte[] content)
    {
        var text = System.Text.Encoding.UTF8.GetString(content);
        _logger.LogInformation("Processing text document");
        
        var result = new ExtractedContent
        {
            RawText = text,
            Title = ExtractTitle(text),
            Description = ExtractDescription(text),
            AcceptanceCriteria = ExtractAcceptanceCriteria(text),
            RequirementSections = ParseTextSections(text)
        };
        return Task.FromResult(result);
    }

    private string ExtractTitle(string text)
    {
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        return lines.Length > 0 ? lines[0].Trim() : "Untitled";
    }

    private string ExtractDescription(string text)
    {
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        return lines.Length > 1 ? string.Join(" ", lines.Skip(1).Take(3)) : text;
    }

    private string ExtractAcceptanceCriteria(string text)
    {
        var lines = text.Split('\n');
        var criteriaStart = Array.FindIndex(lines, line => 
            line.ToLower().Contains("acceptance") || 
            line.ToLower().Contains("criteria") ||
            line.ToLower().Contains("given"));
        
        if (criteriaStart >= 0)
        {
            return string.Join("\n", lines.Skip(criteriaStart));
        }
        
        return string.Empty;
    }

    private List<RequirementSection> ParseTextSections(string text)
    {
        var sections = new List<RequirementSection>();
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (string.IsNullOrEmpty(line)) continue;
            
            string sectionType = i == 0 ? "Title" : 
                               line.ToLower().Contains("acceptance") ? "AcceptanceCriteria" :
                               line.ToLower().Contains("given") ? "AcceptanceCriteria" :
                               "Description";
            
            sections.Add(new RequirementSection
            {
                Type = sectionType,
                Content = line,
                StartPosition = text.IndexOf(line),
                EndPosition = text.IndexOf(line) + line.Length
            });
        }
        
        return sections;
    }
}