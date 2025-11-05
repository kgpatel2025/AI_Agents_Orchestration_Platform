namespace DeliveryAutomationPlatform.Core.Models.Requirements;

public record RequirementAnalysisRequest
{
    public string RequestId { get; init; } = Guid.NewGuid().ToString();
    public string ProjectId { get; init; } = string.Empty;
    public RequirementInputType InputType { get; init; }
    public string? AzureDevOpsWorkItemId { get; init; }
    public byte[]? DocumentContent { get; init; }
    public string? DocumentType { get; init; }
    public string? TextContent { get; init; }
    public Dictionary<string, object> Configuration { get; init; } = new();
    public DateTime RequestedAt { get; init; } = DateTime.UtcNow;
}

public enum RequirementInputType
{
    Text,
    Document,
    AzureDevOpsWorkItem,
    ConfluencePage
}

public record RequirementAnalysisResult
{
    public string AnalysisId { get; init; } = string.Empty;
    public string WorkflowId { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; }
    public double OverallQualityScore { get; init; }
    public double QualityScore => OverallQualityScore; // Alias for backward compatibility
    public CategoryScores CategoryScores { get; init; } = new();
    public List<string> GapAnalysis { get; init; } = new();
    public List<string> Recommendations { get; init; } = new();
    public List<string> Issues { get; init; } = new(); // Quality issues found
    public DependencyAnalysis DependencyAnalysis { get; init; } = new();
    public ExtractedContent ProcessedContent { get; init; } = new();
    public AnalysisStatus Status { get; init; }
    public string? ErrorMessage { get; init; }
    public Dictionary<string, object> Metadata { get; init; } = new();
}

public record CategoryScores : IReadOnlyDictionary<string, double>
{
    public double BusinessValue { get; init; }
    public double Clarity { get; init; }
    public double Testability { get; init; }
    public double Dependencies { get; init; }
    public double Traceability { get; init; }

    private Dictionary<string, double> _scores => new()
    {
        [nameof(BusinessValue)] = BusinessValue,
        [nameof(Clarity)] = Clarity,
        [nameof(Testability)] = Testability,
        [nameof(Dependencies)] = Dependencies,
        [nameof(Traceability)] = Traceability
    };

    public double this[string key] => _scores[key];
    public IEnumerable<string> Keys => _scores.Keys;
    public IEnumerable<double> Values => _scores.Values;
    public int Count => _scores.Count;
    public bool ContainsKey(string key) => _scores.ContainsKey(key);
    public IEnumerator<KeyValuePair<string, double>> GetEnumerator() => _scores.GetEnumerator();
    public bool TryGetValue(string key, out double value) => _scores.TryGetValue(key, out value);
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}

public record DependencyAnalysis
{
    public List<string> Dependencies { get; init; } = new();
    public List<string> CircularDependencies { get; init; } = new();
    public List<string> MissingDependencies { get; init; } = new();
    public int DependencyRiskScore { get; init; }
}

public record ExtractedContent
{
    public string RawText { get; init; } = string.Empty;
    public List<RequirementSection> RequirementSections { get; init; } = new();
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string AcceptanceCriteria { get; init; } = string.Empty;
    public List<string> BusinessRules { get; init; } = new();
    public string Version { get; init; } = string.Empty;
    public Dictionary<string, object> Metadata { get; init; } = new();
}

public record RequirementSection
{
    public string Type { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public int StartPosition { get; init; }
    public int EndPosition { get; init; }
    public Dictionary<string, string> Properties { get; init; } = new();
}

public enum AnalysisStatus
{
    Pending,
    InProgress,
    Completed,
    Failed
}

public record RequirementAnalysisCompletedEvent
{
    public string AnalysisId { get; init; } = string.Empty;
    public string WorkflowId { get; init; } = string.Empty;
    public double QualityScore { get; init; }
    public string ProjectId { get; init; } = string.Empty;
    public DateTime CompletedAt { get; init; } = DateTime.UtcNow;
}

public record QualityThresholds
{
    public string ProjectType { get; init; } = string.Empty;
    public double MinimumOverallScore { get; init; } = 75.0;
    public CategoryThresholds CategoryThresholds { get; init; } = new();
    public bool StrictMode { get; init; } = false;
    public DateTime LastUpdated { get; init; } = DateTime.UtcNow;
}

public record CategoryThresholds
{
    public double BusinessValue { get; init; } = 70.0;
    public double Clarity { get; init; } = 80.0;
    public double Testability { get; init; } = 75.0;
    public double Dependencies { get; init; } = 70.0;
    public double Traceability { get; init; } = 75.0;
}