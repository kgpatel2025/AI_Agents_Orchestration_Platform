using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace DeliveryAutomationPlatform.Core.Services.Templates;

public class TemplateService : ITemplateService
{
    private readonly Dictionary<string, RequirementTemplate> _templates;
    private readonly ILogger<TemplateService> _logger;

    public TemplateService(ILogger<TemplateService> logger)
    {
        _logger = logger;
        _templates = InitializeDefaultTemplates();
    }

    public Task<List<RequirementTemplate>> GetTemplatesAsync(string category = "")
    {
        var templates = string.IsNullOrEmpty(category) 
            ? _templates.Values.ToList()
            : _templates.Values.Where(t => t.Category.Equals(category, StringComparison.OrdinalIgnoreCase)).ToList();
        
        return Task.FromResult(templates);
    }

    public Task<RequirementTemplate?> GetTemplateAsync(string templateId)
    {
        _templates.TryGetValue(templateId, out var template);
        return Task.FromResult(template);
    }

    public Task<string> CreateTemplateAsync(RequirementTemplate template)
    {
        var id = Guid.NewGuid().ToString();
        var newTemplate = template with { Id = id, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        _templates[id] = newTemplate;
        
        _logger.LogInformation("Created template {TemplateId} with name {Name}", id, template.Name);
        return Task.FromResult(id);
    }

    public Task UpdateTemplateAsync(string templateId, RequirementTemplate template)
    {
        if (_templates.ContainsKey(templateId))
        {
            var updatedTemplate = template with { Id = templateId, UpdatedAt = DateTime.UtcNow };
            _templates[templateId] = updatedTemplate;
            _logger.LogInformation("Updated template {TemplateId}", templateId);
        }
        
        return Task.CompletedTask;
    }

    public Task DeleteTemplateAsync(string templateId)
    {
        _templates.Remove(templateId);
        _logger.LogInformation("Deleted template {TemplateId}", templateId);
        return Task.CompletedTask;
    }

    public Task<string> GenerateRequirementFromTemplateAsync(string templateId, Dictionary<string, object> parameters)
    {
        if (!_templates.TryGetValue(templateId, out var template))
        {
            throw new ArgumentException($"Template {templateId} not found");
        }

        var result = template.Template;
        
        foreach (var parameter in template.Parameters)
        {
            var value = parameters.TryGetValue(parameter.Name, out var paramValue) 
                ? paramValue?.ToString() ?? parameter.DefaultValue?.ToString() ?? ""
                : parameter.DefaultValue?.ToString() ?? "";
            
            result = result.Replace($"{{{parameter.Name}}}", value);
        }

        _logger.LogDebug("Generated requirement from template {TemplateId}", templateId);
        return Task.FromResult(result);
    }

    private static Dictionary<string, RequirementTemplate> InitializeDefaultTemplates()
    {
        var templates = new Dictionary<string, RequirementTemplate>();

        // User Story Template
        var userStoryTemplate = new RequirementTemplate(
            Id: "user-story-basic",
            Name: "Basic User Story",
            Category: "User Story",
            Description: "Standard user story template following INVEST principles",
            Template: @"As a {UserRole}, I want {Functionality} so that {Benefit}.

Acceptance Criteria:
{AcceptanceCriteria}

Definition of Done:
- [ ] Functionality implemented
- [ ] Unit tests written and passing
- [ ] Code reviewed
- [ ] Documentation updated",
            Parameters: new List<TemplateParameter>
            {
                new("UserRole", "text", "The type of user for this story", true, "user"),
                new("Functionality", "text", "What the user wants to do", true, ""),
                new("Benefit", "text", "Why the user wants this functionality", true, ""),
                new("AcceptanceCriteria", "text", "Given-When-Then criteria", true, "")
            },
            Metadata: new Dictionary<string, object> { ["category"] = "agile", ["complexity"] = "simple" },
            CreatedAt: DateTime.UtcNow,
            UpdatedAt: DateTime.UtcNow
        );

        // Epic Template
        var epicTemplate = new RequirementTemplate(
            Id: "epic-basic",
            Name: "Basic Epic",
            Category: "Epic",
            Description: "Template for defining epics with clear scope and value",
            Template: @"Epic: {EpicTitle}

Business Value: {BusinessValue}

Description: {Description}

Success Criteria:
{SuccessCriteria}

User Stories:
{UserStories}

Dependencies:
{Dependencies}",
            Parameters: new List<TemplateParameter>
            {
                new("EpicTitle", "text", "The title of the epic", true, ""),
                new("BusinessValue", "text", "Business value and rationale", true, ""),
                new("Description", "text", "Detailed description of the epic", true, ""),
                new("SuccessCriteria", "text", "How success will be measured", true, ""),
                new("UserStories", "text", "List of related user stories", false, ""),
                new("Dependencies", "text", "Dependencies and constraints", false, "")
            },
            Metadata: new Dictionary<string, object> { ["category"] = "agile", ["complexity"] = "complex" },
            CreatedAt: DateTime.UtcNow,
            UpdatedAt: DateTime.UtcNow
        );

        // Feature Request Template
        var featureTemplate = new RequirementTemplate(
            Id: "feature-request",
            Name: "Feature Request",
            Category: "Feature",
            Description: "Template for detailed feature requests",
            Template: @"Feature: {FeatureName}

Problem Statement: {ProblemStatement}

Proposed Solution: {ProposedSolution}

Requirements:
{Requirements}

Non-Functional Requirements:
{NonFunctionalRequirements}

Testing Requirements:
{TestingRequirements}",
            Parameters: new List<TemplateParameter>
            {
                new("FeatureName", "text", "Name of the feature", true, ""),
                new("ProblemStatement", "text", "What problem does this solve", true, ""),
                new("ProposedSolution", "text", "How will this be solved", true, ""),
                new("Requirements", "text", "Functional requirements", true, ""),
                new("NonFunctionalRequirements", "text", "Performance, security, etc.", false, ""),
                new("TestingRequirements", "text", "How will this be tested", false, "")
            },
            Metadata: new Dictionary<string, object> { ["category"] = "enterprise", ["complexity"] = "medium" },
            CreatedAt: DateTime.UtcNow,
            UpdatedAt: DateTime.UtcNow
        );

        templates[userStoryTemplate.Id] = userStoryTemplate;
        templates[epicTemplate.Id] = epicTemplate;
        templates[featureTemplate.Id] = featureTemplate;

        return templates;
    }
}

public class LanguageImprovementService : ILanguageImprovementService
{
    private readonly ILogger<LanguageImprovementService> _logger;
    private readonly Dictionary<string, string> _ambiguousTerms;
    private readonly Dictionary<string, string> _clarityReplacements;

    public LanguageImprovementService(ILogger<LanguageImprovementService> logger)
    {
        _logger = logger;
        _ambiguousTerms = InitializeAmbiguousTerms();
        _clarityReplacements = InitializeClarityReplacements();
    }

    public Task<List<LanguageSuggestion>> GetLanguageSuggestionsAsync(string text)
    {
        var suggestions = new List<LanguageSuggestion>();
        
        // Check for ambiguous terms
        foreach (var term in _ambiguousTerms)
        {
            var regex = new Regex($@"\b{Regex.Escape(term.Key)}\b", RegexOptions.IgnoreCase);
            var matches = regex.Matches(text);
            
            foreach (Match match in matches)
            {
                suggestions.Add(new LanguageSuggestion(
                    OriginalText: match.Value,
                    SuggestedText: term.Value,
                    Reason: $"'{match.Value}' is ambiguous. Consider using '{term.Value}' for clarity.",
                    Type: SuggestionType.Clarity,
                    StartPosition: match.Index,
                    EndPosition: match.Index + match.Length
                ));
            }
        }

        // Check for clarity improvements
        foreach (var replacement in _clarityReplacements)
        {
            var regex = new Regex($@"\b{Regex.Escape(replacement.Key)}\b", RegexOptions.IgnoreCase);
            var matches = regex.Matches(text);
            
            foreach (Match match in matches)
            {
                suggestions.Add(new LanguageSuggestion(
                    OriginalText: match.Value,
                    SuggestedText: replacement.Value,
                    Reason: $"Consider using '{replacement.Value}' instead of '{match.Value}' for better clarity.",
                    Type: SuggestionType.Specificity,
                    StartPosition: match.Index,
                    EndPosition: match.Index + match.Length
                ));
            }
        }

        // Check for passive voice
        var passiveVoicePattern = @"\b(is|was|are|were|been|being)\s+\w+ed\b";
        var passiveMatches = Regex.Matches(text, passiveVoicePattern, RegexOptions.IgnoreCase);
        
        foreach (Match match in passiveMatches)
        {
            suggestions.Add(new LanguageSuggestion(
                OriginalText: match.Value,
                SuggestedText: "Use active voice",
                Reason: "Consider using active voice for clearer requirements.",
                Type: SuggestionType.Clarity,
                StartPosition: match.Index,
                EndPosition: match.Index + match.Length
            ));
        }

        return Task.FromResult(suggestions);
    }

    public Task<string> ImproveTextClarityAsync(string text)
    {
        var improvedText = text;
        
        // Apply clarity replacements
        foreach (var replacement in _clarityReplacements)
        {
            var regex = new Regex($@"\b{Regex.Escape(replacement.Key)}\b", RegexOptions.IgnoreCase);
            improvedText = regex.Replace(improvedText, replacement.Value);
        }

        // Remove redundant words
        var redundantPatterns = new[]
        {
            @"\b(very|really|quite|rather)\s+",
            @"\bin order to\b",
            @"\bdue to the fact that\b"
        };

        foreach (var pattern in redundantPatterns)
        {
            improvedText = Regex.Replace(improvedText, pattern, "", RegexOptions.IgnoreCase);
        }

        // Clean up extra spaces
        improvedText = Regex.Replace(improvedText, @"\s+", " ").Trim();

        _logger.LogDebug("Improved text clarity");
        return Task.FromResult(improvedText);
    }

    public Task<List<string>> DetectAmbiguousTermsAsync(string text)
    {
        var ambiguousTermsFound = _ambiguousTerms.Keys
            .Where(term => Regex.IsMatch(text, $@"\b{Regex.Escape(term)}\b", RegexOptions.IgnoreCase))
            .ToList();

        return Task.FromResult(ambiguousTermsFound);
    }

    public Task<string> SuggestAlternativeWordingAsync(string text, string context)
    {
        // Simple implementation - in real scenario, this would use NLP/ML
        var suggestions = new List<string>();
        
        if (text.ToLower().Contains("should"))
        {
            suggestions.Add(text.Replace("should", "must", StringComparison.OrdinalIgnoreCase));
            suggestions.Add(text.Replace("should", "will", StringComparison.OrdinalIgnoreCase));
        }

        if (text.ToLower().Contains("user"))
        {
            suggestions.Add(text.Replace("user", "customer", StringComparison.OrdinalIgnoreCase));
            suggestions.Add(text.Replace("user", "end user", StringComparison.OrdinalIgnoreCase));
        }

        var bestSuggestion = suggestions.FirstOrDefault() ?? text;
        return Task.FromResult(bestSuggestion);
    }

    private static Dictionary<string, string> InitializeAmbiguousTerms()
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["user"] = "end user/customer/administrator",
            ["system"] = "application/platform/service",
            ["data"] = "user data/system data/configuration data",
            ["information"] = "user information/system information/error information",
            ["process"] = "business process/system process/workflow",
            ["handle"] = "process/manage/validate",
            ["deal with"] = "process/manage/handle",
            ["stuff"] = "data/information/items",
            ["thing"] = "item/element/component"
        };
    }

    private static Dictionary<string, string> InitializeClarityReplacements()
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["utilize"] = "use",
            ["facilitate"] = "enable",
            ["implement"] = "build",
            ["functionality"] = "feature",
            ["capability"] = "ability",
            ["solution"] = "fix/feature",
            ["enhancement"] = "improvement",
            ["modification"] = "change",
            ["optimization"] = "improvement",
            ["ameliorate"] = "improve"
        };
    }
}