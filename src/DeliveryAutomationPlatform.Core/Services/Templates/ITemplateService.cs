namespace DeliveryAutomationPlatform.Core.Services.Templates;

public interface ITemplateService
{
    Task<List<RequirementTemplate>> GetTemplatesAsync(string category = "");
    Task<RequirementTemplate?> GetTemplateAsync(string templateId);
    Task<string> CreateTemplateAsync(RequirementTemplate template);
    Task UpdateTemplateAsync(string templateId, RequirementTemplate template);
    Task DeleteTemplateAsync(string templateId);
    Task<string> GenerateRequirementFromTemplateAsync(string templateId, Dictionary<string, object> parameters);
}

public interface ILanguageImprovementService
{
    Task<List<LanguageSuggestion>> GetLanguageSuggestionsAsync(string text);
    Task<string> ImproveTextClarityAsync(string text);
    Task<List<string>> DetectAmbiguousTermsAsync(string text);
    Task<string> SuggestAlternativeWordingAsync(string text, string context);
}

public record RequirementTemplate(
    string Id,
    string Name,
    string Category,
    string Description,
    string Template,
    List<TemplateParameter> Parameters,
    Dictionary<string, object> Metadata,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record TemplateParameter(
    string Name,
    string Type, // text, number, boolean, list
    string Description,
    bool Required,
    object? DefaultValue
);

public record LanguageSuggestion(
    string OriginalText,
    string SuggestedText,
    string Reason,
    SuggestionType Type,
    int StartPosition,
    int EndPosition
);

public enum SuggestionType
{
    Clarity,
    Conciseness,
    Specificity,
    Formality,
    Consistency
}