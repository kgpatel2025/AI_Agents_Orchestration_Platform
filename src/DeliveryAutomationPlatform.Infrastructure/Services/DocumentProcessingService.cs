using DeliveryAutomationPlatform.Core.Models.Requirements;
using DeliveryAutomationPlatform.Core.Services;
using Microsoft.Extensions.Logging;

namespace DeliveryAutomationPlatform.Infrastructure.Services;

/// <summary>
/// Simplified document processing service for extracting requirements from various file formats
/// </summary>
public class DocumentProcessingService : IDocumentProcessingService
{
    private readonly ILogger<DocumentProcessingService> _logger;

    public DocumentProcessingService(ILogger<DocumentProcessingService> logger)
    {
        _logger = logger;
    }

    public async Task<IEnumerable<Requirement>> ExtractRequirementsFromTextAsync(string content, string projectId, string source)
    {
        try
        {
            _logger.LogInformation("Extracting requirements from text content for project {ProjectId}", projectId);

            var requirements = new List<Requirement>();
            
            // Simple text parsing for demonstration
            var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            var requirementLines = lines.Where(line => 
                line.ToLower().Contains("requirement") || 
                line.ToLower().Contains("shall") || 
                line.ToLower().Contains("must"));

            foreach (var line in requirementLines.Take(5)) // Limit to 5 for demo
            {
                var requirement = new Requirement
                {
                    Id = Guid.NewGuid().ToString(),
                    Title = line.Length > 100 ? line.Substring(0, 100) + "..." : line,
                    Description = line,
                    Type = RequirementType.Functional,
                    Priority = RequirementPriority.Medium,
                    Status = RequirementStatus.Draft,
                    ProjectId = projectId,
                    CreatedAt = DateTime.UtcNow,
                    LastModifiedAt = DateTime.UtcNow,
                    AcceptanceCriteria = new List<AcceptanceCriterion>(),
                    BusinessRules = new List<BusinessRule>()
                };

                requirements.Add(requirement);
            }

            _logger.LogInformation("Extracted {Count} requirements from text content", requirements.Count);
            return requirements;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to extract requirements from text content");
            return Enumerable.Empty<Requirement>();
        }
    }

    public async Task<IEnumerable<Requirement>> ExtractRequirementsFromPdfAsync(byte[] pdfContent, string projectId, string fileName)
    {
        try
        {
            _logger.LogInformation("Extracting requirements from PDF file {FileName}", fileName);

            // Simulate PDF text extraction
            var simulatedText = "This is a simulated PDF extraction. User shall be able to login. System must validate credentials.";
            
            return await ExtractRequirementsFromTextAsync(simulatedText, projectId, $"PDF: {fileName}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to extract requirements from PDF file {FileName}", fileName);
            return Enumerable.Empty<Requirement>();
        }
    }

    public async Task<IEnumerable<Requirement>> ExtractRequirementsFromWordAsync(byte[] wordContent, string projectId, string fileName)
    {
        try
        {
            _logger.LogInformation("Extracting requirements from Word file {FileName}", fileName);

            // Simulate Word document text extraction
            var simulatedText = "This is a simulated Word extraction. Application shall provide user authentication. System must store user preferences.";
            
            return await ExtractRequirementsFromTextAsync(simulatedText, projectId, $"Word: {fileName}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to extract requirements from Word file {FileName}", fileName);
            return Enumerable.Empty<Requirement>();
        }
    }

    public async Task<IEnumerable<Requirement>> ExtractRequirementsFromMarkdownAsync(string markdownContent, string projectId, string fileName)
    {
        try
        {
            _logger.LogInformation("Extracting requirements from Markdown file {FileName}", fileName);

            return await ExtractRequirementsFromTextAsync(markdownContent, projectId, $"Markdown: {fileName}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to extract requirements from Markdown file {FileName}", fileName);
            return Enumerable.Empty<Requirement>();
        }
    }

    public async Task<bool> ValidateFileFormatAsync(string fileName, byte[] content)
    {
        try
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            
            return extension switch
            {
                ".txt" => true,
                ".md" => true,
                ".markdown" => true,
                ".pdf" => ValidatePdfContent(content),
                ".doc" => ValidateWordContent(content),
                ".docx" => ValidateWordContent(content),
                _ => false
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to validate file format for {FileName}", fileName);
            return false;
        }
    }

    public async Task<DocumentAnalysisResult> AnalyzeDocumentStructureAsync(string content, string fileName)
    {
        try
        {
            _logger.LogInformation("Analyzing document structure for {FileName}", fileName);

            var result = new DocumentAnalysisResult
            {
                FileName = fileName,
                AnalyzedAt = DateTime.UtcNow,
                TotalSections = CountSections(content),
                PotentialRequirements = CountPotentialRequirements(content),
                HasAcceptanceCriteria = content.ToLower().Contains("acceptance criteria"),
                HasBusinessRules = content.ToLower().Contains("business rule"),
                StructureScore = CalculateStructureScore(content),
                RecommendedImprovements = GenerateStructureRecommendations(content)
            };

            _logger.LogInformation("Document structure analysis completed for {FileName}. Score: {Score}", 
                fileName, result.StructureScore);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to analyze document structure for {FileName}", fileName);
            throw;
        }
    }

    private bool ValidatePdfContent(byte[] content)
    {
        // Simple PDF validation - check for PDF signature
        if (content.Length < 4) return false;
        return content[0] == 0x25 && content[1] == 0x50 && content[2] == 0x44 && content[3] == 0x46;
    }

    private bool ValidateWordContent(byte[] content)
    {
        // Simple Word validation - check for common signatures
        if (content.Length < 8) return false;
        
        // Check for .docx (ZIP-based)
        if (content[0] == 0x50 && content[1] == 0x4B) return true;
        
        // Check for .doc (OLE-based)
        if (content[0] == 0xD0 && content[1] == 0xCF) return true;
        
        return false;
    }

    private int CountSections(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return 0;
        
        var sections = content.Split(new[] { "\n\n", "\r\n\r\n" }, StringSplitOptions.RemoveEmptyEntries);
        return sections.Length;
    }

    private int CountPotentialRequirements(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return 0;
        
        var keywords = new[] { "shall", "must", "should", "will", "requirement" };
        var contentLower = content.ToLower();
        
        return keywords.Sum(keyword => 
            (contentLower.Length - contentLower.Replace(keyword, "").Length) / keyword.Length);
    }

    private double CalculateStructureScore(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return 0;
        
        double score = 0;
        
        // Base score for having content
        score += 20;
        
        // Score for sections
        var sectionCount = CountSections(content);
        score += Math.Min(sectionCount * 10, 30);
        
        // Score for requirements
        var requirementCount = CountPotentialRequirements(content);
        score += Math.Min(requirementCount * 5, 25);
        
        // Score for acceptance criteria
        if (content.ToLower().Contains("acceptance criteria")) score += 15;
        
        // Score for business rules
        if (content.ToLower().Contains("business rule")) score += 10;
        
        return Math.Min(score, 100);
    }

    private List<string> GenerateStructureRecommendations(string content)
    {
        var recommendations = new List<string>();
        
        if (CountSections(content) < 3)
        {
            recommendations.Add("Consider organizing content into more distinct sections");
        }
        
        if (!content.ToLower().Contains("acceptance criteria"))
        {
            recommendations.Add("Add acceptance criteria to make requirements more testable");
        }
        
        if (!content.ToLower().Contains("business rule"))
        {
            recommendations.Add("Include business rules and constraints for better clarity");
        }
        
        if (CountPotentialRequirements(content) == 0)
        {
            recommendations.Add("No clear requirements found - consider using more specific language");
        }
        
        return recommendations;
    }
}