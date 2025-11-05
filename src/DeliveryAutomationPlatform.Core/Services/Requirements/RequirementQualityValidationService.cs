using DeliveryAutomationPlatform.Core.Models.Requirements;
using DeliveryAutomationPlatform.Core.Services.Requirements;
using Microsoft.Extensions.Logging;

namespace DeliveryAutomationPlatform.Core.Services.Requirements;

/// <summary>
/// Implementation of requirement quality validation service
/// Provides comprehensive validation rules and quality checks for requirements
/// </summary>
public class RequirementQualityValidationService : IRequirementQualityValidationService
{
    private readonly ILogger<RequirementQualityValidationService> _logger;

    public RequirementQualityValidationService(ILogger<RequirementQualityValidationService> logger)
    {
        _logger = logger;
    }

    public async Task<ValidationResult> ValidateRequirementAsync(Requirement requirement)
    {
        var result = new ValidationResult { IsValid = true };
        var errors = new List<ValidationError>();
        var warnings = new List<ValidationWarning>();

        // Validate basic properties
        if (string.IsNullOrWhiteSpace(requirement.Title))
        {
            errors.Add(new ValidationError 
            { 
                Code = "REQ001", 
                Message = "Title is required", 
                Property = nameof(requirement.Title),
                Severity = ValidationSeverity.Error 
            });
        }

        if (string.IsNullOrWhiteSpace(requirement.Description))
        {
            errors.Add(new ValidationError 
            { 
                Code = "REQ002", 
                Message = "Description is required", 
                Property = nameof(requirement.Description),
                Severity = ValidationSeverity.Error 
            });
        }

        // Validate business value indicators
        if (!requirement.Description.ToLower().Contains("business") && 
            !requirement.Description.ToLower().Contains("value") &&
            !requirement.Description.ToLower().Contains("benefit"))
        {
            warnings.Add(new ValidationWarning
            {
                Code = "REQ003",
                Message = "Business value not clearly articulated",
                Property = nameof(requirement.Description),
                Suggestion = "Include explicit business value or benefit statements"
            });
        }

        return await Task.FromResult(new ValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors,
            Warnings = warnings,
            Summary = errors.Count == 0 ? "Validation passed" : $"Found {errors.Count} errors and {warnings.Count} warnings"
        });
    }

    public async Task<ValidationResult> ValidateAcceptanceCriteriaAsync(IEnumerable<AcceptanceCriterion> criteria)
    {
        var result = new ValidationResult { IsValid = true };
        var errors = new List<ValidationError>();

        if (!criteria.Any())
        {
            errors.Add(new ValidationError
            {
                Code = "AC001",
                Message = "At least one acceptance criterion is required",
                Property = "AcceptanceCriteria",
                Severity = ValidationSeverity.Error
            });
        }

        foreach (var criterion in criteria)
        {
            if (string.IsNullOrWhiteSpace(criterion.Description))
            {
                errors.Add(new ValidationError
                {
                    Code = "AC002",
                    Message = "Acceptance criterion description cannot be empty",
                    Property = $"AcceptanceCriteria[{criterion.Id}].Description",
                    Severity = ValidationSeverity.Error
                });
            }
        }

        return await Task.FromResult(new ValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors
        });
    }

    public async Task<ValidationResult> ValidateBusinessRulesAsync(IEnumerable<BusinessRule> businessRules)
    {
        var result = new ValidationResult { IsValid = true };
        var errors = new List<ValidationError>();

        foreach (var rule in businessRules)
        {
            if (string.IsNullOrWhiteSpace(rule.Condition))
            {
                errors.Add(new ValidationError
                {
                    Code = "BR001",
                    Message = "Business rule condition is required",
                    Property = $"BusinessRules[{rule.Id}].Condition",
                    Severity = ValidationSeverity.Error
                });
            }

            if (string.IsNullOrWhiteSpace(rule.Action))
            {
                errors.Add(new ValidationError
                {
                    Code = "BR002",
                    Message = "Business rule action is required",
                    Property = $"BusinessRules[{rule.Id}].Action",
                    Severity = ValidationSeverity.Error
                });
            }
        }

        return await Task.FromResult(new ValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors
        });
    }

    public async Task<ValidationResult> ValidateDependenciesAsync(IEnumerable<RequirementDependency> dependencies)
    {
        var result = new ValidationResult { IsValid = true };
        var errors = new List<ValidationError>();

        // Check for circular dependencies
        var dependencyMap = dependencies.ToDictionary(d => d.SourceRequirementId, d => d.TargetRequirementId);
        foreach (var dependency in dependencies)
        {
            if (HasCircularDependency(dependency.SourceRequirementId, dependency.TargetRequirementId, dependencyMap))
            {
                errors.Add(new ValidationError
                {
                    Code = "DEP001",
                    Message = "Circular dependency detected",
                    Property = $"Dependencies[{dependency.SourceRequirementId}]",
                    Severity = ValidationSeverity.Error
                });
            }
        }

        return await Task.FromResult(new ValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors
        });
    }

    public async Task<bool> MeetsQualityStandardsAsync(Requirement requirement, double threshold = 75.0)
    {
        // Simple quality check based on latest quality metrics
        if (requirement.LatestQualityMetrics == null)
            return false;

        return await Task.FromResult(requirement.LatestQualityMetrics.OverallScore >= threshold);
    }

    public async Task<IEnumerable<string>> GetImprovementSuggestionsAsync(ValidationResult validationResult)
    {
        var suggestions = new List<string>();

        foreach (var error in validationResult.Errors)
        {
            suggestions.Add($"Fix error {error.Code}: {error.Message}");
        }

        foreach (var warning in validationResult.Warnings)
        {
            if (!string.IsNullOrEmpty(warning.Suggestion))
            {
                suggestions.Add(warning.Suggestion);
            }
        }

        return await Task.FromResult(suggestions);
    }

    public async Task<QualityThresholds?> GetQualityThresholdsAsync(string projectType)
    {
        // Default quality thresholds - in a real implementation this would come from configuration
        var thresholds = new QualityThresholds
        {
            ProjectType = projectType,
            MinimumOverallScore = 75.0,
            StrictMode = false,
            CategoryThresholds = new CategoryThresholds
            {
                BusinessValue = 70.0,
                Clarity = 75.0,
                Testability = 80.0,
                Dependencies = 65.0,
                Traceability = 70.0
            }
        };

        return await Task.FromResult(thresholds);
    }

    private static bool HasCircularDependency(string requirementId, string dependsOnId, Dictionary<string, string> dependencyMap)
    {
        var visited = new HashSet<string>();
        var current = dependsOnId;

        while (current != null && !visited.Contains(current))
        {
            if (current == requirementId)
                return true;

            visited.Add(current);
            dependencyMap.TryGetValue(current, out current);
        }

        return false;
    }
}