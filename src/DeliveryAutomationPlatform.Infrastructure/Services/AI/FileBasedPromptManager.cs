using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using DeliveryAutomationPlatform.Core.Models.AI;
using DeliveryAutomationPlatform.Core.Services.AI;

namespace DeliveryAutomationPlatform.Infrastructure.Services.AI;

/// <summary>
/// File-based prompt management system with template storage, variable substitution, and versioning
/// </summary>
public class FileBasedPromptManager : IPromptManager
{
    private readonly ILogger<FileBasedPromptManager> _logger;
    private readonly string _templatesDirectory;
    private readonly JsonSerializerOptions _jsonOptions;

    public FileBasedPromptManager(
        IConfiguration configuration,
        ILogger<FileBasedPromptManager> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        var config = configuration.GetSection("AI:PromptManager").Get<PromptManagerConfiguration>()
                     ?? new PromptManagerConfiguration();
        
        _templatesDirectory = config.TemplatesDirectory;
        
        // Ensure templates directory exists
        Directory.CreateDirectory(_templatesDirectory);
        
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };

        _logger.LogInformation("FileBasedPromptManager initialized with templates directory: {TemplatesDirectory}", 
            _templatesDirectory);
    }

    public async Task<PromptTemplate?> GetTemplateAsync(
        string templateName, 
        string? version = null, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting template {TemplateName} version {Version}", templateName, version ?? "latest");

        try
        {
            var templatePath = GetTemplatePath(templateName, version);
            
            if (!File.Exists(templatePath))
            {
                // If specific version not found, try to get latest
                if (!string.IsNullOrEmpty(version))
                {
                    var latestPath = GetLatestVersionPath(templateName);
                    if (File.Exists(latestPath))
                    {
                        templatePath = latestPath;
                    }
                    else
                    {
                        _logger.LogWarning("Template {TemplateName} not found", templateName);
                        return null;
                    }
                }
                else
                {
                    _logger.LogWarning("Template {TemplateName} not found", templateName);
                    return null;
                }
            }

            var jsonContent = await File.ReadAllTextAsync(templatePath, cancellationToken);
            var template = JsonSerializer.Deserialize<PromptTemplate>(jsonContent, _jsonOptions);
            
            _logger.LogDebug("Successfully loaded template {TemplateName}", templateName);
            return template;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load template {TemplateName}", templateName);
            throw new InvalidOperationException($"Failed to load template {templateName}: {ex.Message}", ex);
        }
    }

    public async Task<PromptTemplate> SaveTemplateAsync(
        PromptTemplate template, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Saving template {TemplateName} version {Version}", template.Name, template.Version);

        try
        {
            // Validate template before saving
            var validation = await ValidateTemplateAsync(template, cancellationToken);
            if (!validation.IsValid)
            {
                throw new ArgumentException($"Template validation failed: {string.Join(", ", validation.Errors)}");
            }

            // Update timestamps
            var now = DateTime.UtcNow;
            var updatedTemplate = new PromptTemplate
            { 
                Name = template.Name,
                Version = template.Version,
                Content = template.Content,
                SystemPrompt = template.SystemPrompt,
                Description = template.Description,
                Variables = template.Variables,
                Tags = template.Tags,
                DefaultParameters = template.DefaultParameters,
                UpdatedAt = now,
                CreatedAt = template.CreatedAt == default ? now : template.CreatedAt,
                Author = template.Author
            };

            var templatePath = GetTemplatePath(template.Name, template.Version);
            var templateDirectory = Path.GetDirectoryName(templatePath);
            
            if (!string.IsNullOrEmpty(templateDirectory))
            {
                Directory.CreateDirectory(templateDirectory);
            }

            var jsonContent = JsonSerializer.Serialize(updatedTemplate, _jsonOptions);
            await File.WriteAllTextAsync(templatePath, jsonContent, cancellationToken);

            _logger.LogInformation("Successfully saved template {TemplateName} version {Version}", 
                template.Name, template.Version);
            
            return updatedTemplate;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save template {TemplateName}", template.Name);
            throw new InvalidOperationException($"Failed to save template {template.Name}: {ex.Message}", ex);
        }
    }

    public async Task<List<string>> GetTemplateNamesAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting all template names");

        try
        {
            var templateNames = new HashSet<string>();
            
            if (!Directory.Exists(_templatesDirectory))
            {
                return new List<string>();
            }

            var templateFiles = Directory.GetFiles(_templatesDirectory, "*.json", SearchOption.AllDirectories);
            
            foreach (var filePath in templateFiles)
            {
                try
                {
                    var jsonContent = await File.ReadAllTextAsync(filePath, cancellationToken);
                    var template = JsonSerializer.Deserialize<PromptTemplate>(jsonContent, _jsonOptions);
                    
                    if (template?.Name != null)
                    {
                        templateNames.Add(template.Name);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to read template file {FilePath}", filePath);
                }
            }

            var result = templateNames.OrderBy(name => name).ToList();
            _logger.LogDebug("Found {Count} templates", result.Count);
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get template names");
            throw new InvalidOperationException($"Failed to get template names: {ex.Message}", ex);
        }
    }

    public async Task<List<string>> GetTemplateVersionsAsync(
        string templateName, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting versions for template {TemplateName}", templateName);

        try
        {
            var versions = new List<string>();
            
            if (!Directory.Exists(_templatesDirectory))
            {
                return versions;
            }

            var templateFiles = Directory.GetFiles(_templatesDirectory, "*.json", SearchOption.AllDirectories);
            
            foreach (var filePath in templateFiles)
            {
                try
                {
                    var jsonContent = await File.ReadAllTextAsync(filePath, cancellationToken);
                    var template = JsonSerializer.Deserialize<PromptTemplate>(jsonContent, _jsonOptions);
                    
                    if (template?.Name == templateName && template.Version != null)
                    {
                        versions.Add(template.Version);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to read template file {FilePath}", filePath);
                }
            }

            // Sort versions semantically (newest first)
            var result = versions.Distinct().OrderByDescending(v => v).ToList();
            _logger.LogDebug("Found {Count} versions for template {TemplateName}", result.Count, templateName);
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get template versions for {TemplateName}", templateName);
            throw new InvalidOperationException($"Failed to get template versions for {templateName}: {ex.Message}", ex);
        }
    }

    public async Task<string> RenderTemplateAsync(
        string templateName, 
        Dictionary<string, object> variables, 
        string? version = null, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Rendering template {TemplateName} with {VariableCount} variables", 
            templateName, variables.Count);

        try
        {
            var template = await GetTemplateAsync(templateName, version, cancellationToken);
            if (template == null)
            {
                throw new ArgumentException($"Template {templateName} not found");
            }

            var rendered = RenderTemplateContentAsync(template, variables);
            
            _logger.LogDebug("Successfully rendered template {TemplateName}", templateName);
            return rendered;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to render template {TemplateName}", templateName);
            throw new InvalidOperationException($"Failed to render template {templateName}: {ex.Message}", ex);
        }
    }

    public async Task DeleteTemplateAsync(
        string templateName, 
        string? version = null, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deleting template {TemplateName} version {Version}", templateName, version ?? "all");

        try
        {
            if (string.IsNullOrEmpty(version))
            {
                // Delete all versions
                var versions = await GetTemplateVersionsAsync(templateName, cancellationToken);
                foreach (var v in versions)
                {
                    var templatePath = GetTemplatePath(templateName, v);
                    if (File.Exists(templatePath))
                    {
                        File.Delete(templatePath);
                        _logger.LogDebug("Deleted template {TemplateName} version {Version}", templateName, v);
                    }
                }
            }
            else
            {
                // Delete specific version
                var templatePath = GetTemplatePath(templateName, version);
                if (File.Exists(templatePath))
                {
                    File.Delete(templatePath);
                    _logger.LogDebug("Deleted template {TemplateName} version {Version}", templateName, version);
                }
                else
                {
                    _logger.LogWarning("Template {TemplateName} version {Version} not found for deletion", 
                        templateName, version);
                }
            }

            _logger.LogInformation("Successfully deleted template {TemplateName}", templateName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete template {TemplateName}", templateName);
            throw new InvalidOperationException($"Failed to delete template {templateName}: {ex.Message}", ex);
        }
    }

    public async Task<TemplateValidationResult> ValidateTemplateAsync(
        PromptTemplate template, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Validating template {TemplateName}", template.Name);

        var result = new TemplateValidationResult { IsValid = true };

        try
        {
            // Validate required fields
            if (string.IsNullOrWhiteSpace(template.Name))
            {
                result.Errors.Add("Template name is required");
            }

            if (string.IsNullOrWhiteSpace(template.Version))
            {
                result.Errors.Add("Template version is required");
            }

            if (string.IsNullOrWhiteSpace(template.Content))
            {
                result.Errors.Add("Template content is required");
            }

            // Validate template content and extract variables
            if (!string.IsNullOrWhiteSpace(template.Content))
            {
                var detectedVariables = ExtractVariablesFromContent(template.Content);
                result.DetectedVariables.AddRange(detectedVariables);

                // Check if all detected variables are defined
                var definedVariables = template.Variables.Select(v => v.Name).ToHashSet();
                var missingVariables = detectedVariables.Except(definedVariables).ToList();
                
                if (missingVariables.Any())
                {
                    result.Warnings.Add($"Variables used in template but not defined: {string.Join(", ", missingVariables)}");
                }

                // Check for unused defined variables
                var unusedVariables = definedVariables.Except(detectedVariables).ToList();
                if (unusedVariables.Any())
                {
                    result.Warnings.Add($"Variables defined but not used in template: {string.Join(", ", unusedVariables)}");
                }
            }

            // Validate variable definitions
            foreach (var variable in template.Variables)
            {
                if (string.IsNullOrWhiteSpace(variable.Name))
                {
                    result.Errors.Add("Variable name cannot be empty");
                }

                if (variable.IsRequired && variable.DefaultValue == null)
                {
                    result.Warnings.Add($"Required variable '{variable.Name}' has no default value");
                }
            }

            result.IsValid = !result.Errors.Any();
            
            _logger.LogDebug("Template validation completed for {TemplateName}: {IsValid}", 
                template.Name, result.IsValid);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to validate template {TemplateName}", template.Name);
            result.IsValid = false;
            result.Errors.Add($"Validation error: {ex.Message}");
            return result;
        }
    }

    private static string RenderTemplateContentAsync(
        PromptTemplate template, 
        Dictionary<string, object> variables)
    {
        var content = template.Content;

        // Substitute variables using {{variableName}} pattern
        var variablePattern = @"\{\{(\w+)\}\}";
        var matches = Regex.Matches(content, variablePattern);

        foreach (Match match in matches)
        {
            var variableName = match.Groups[1].Value;
            object? value = null;

            // Try to get value from provided variables
            if (variables.TryGetValue(variableName, out var providedValue))
            {
                value = providedValue;
            }
            // Fall back to default value from template definition
            else
            {
                var variableDefinition = template.Variables.FirstOrDefault(v => v.Name == variableName);
                if (variableDefinition != null)
                {
                    value = variableDefinition.DefaultValue;
                }
                else if (template.Variables.Any(v => v.Name == variableName && v.IsRequired))
                {
                    throw new ArgumentException($"Required variable '{variableName}' not provided");
                }
            }

            // Replace the placeholder with the value
            var valueString = value?.ToString() ?? string.Empty;
            content = content.Replace(match.Value, valueString);
        }

        return content;
    }

    private static List<string> ExtractVariablesFromContent(string content)
    {
        var variablePattern = @"\{\{(\w+)\}\}";
        var matches = Regex.Matches(content, variablePattern);
        
        return matches.Cast<Match>()
            .Select(m => m.Groups[1].Value)
            .Distinct()
            .ToList();
    }

    private string GetTemplatePath(string templateName, string? version)
    {
        var safeTemplateName = SanitizeFileName(templateName);
        var safeVersion = version != null ? SanitizeFileName(version) : "latest";
        
        return Path.Combine(_templatesDirectory, safeTemplateName, $"{safeVersion}.json");
    }

    private string GetLatestVersionPath(string templateName)
    {
        var safeTemplateName = SanitizeFileName(templateName);
        var templateDir = Path.Combine(_templatesDirectory, safeTemplateName);
        
        if (!Directory.Exists(templateDir))
        {
            return string.Empty;
        }

        var files = Directory.GetFiles(templateDir, "*.json")
            .OrderByDescending(f => File.GetLastWriteTime(f))
            .FirstOrDefault();

        return files ?? string.Empty;
    }

    private static string SanitizeFileName(string fileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = new string(fileName.Where(c => !invalidChars.Contains(c)).ToArray());
        return string.IsNullOrWhiteSpace(sanitized) ? "unnamed" : sanitized;
    }
}

/// <summary>
/// Configuration for prompt manager
/// </summary>
public class PromptManagerConfiguration
{
    public string TemplatesDirectory { get; set; } = "Data/PromptTemplates";
}