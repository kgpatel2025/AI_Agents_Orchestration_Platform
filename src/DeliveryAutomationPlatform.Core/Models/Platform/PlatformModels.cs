namespace DeliveryAutomationPlatform.Core.Models.Platform;

public record Agent(
    string Id,
    string Name,
    string Purpose,
    AgentStatus Status,
    AgentCapabilities Capabilities,
    DateTime LastHealthCheck,
    Dictionary<string, object> Configuration
);

public enum AgentStatus
{
    Active,
    Inactive,
    Error,
    Maintenance
}

public record AgentCapabilities(
    List<string> InputTypes,
    List<string> OutputTypes,
    List<string> IntegrationPoints,
    TimeSpan AverageProcessingTime
);

public record ProjectContext(
    string ProjectId,
    string Name,
    string Organization,
    ProjectStatus Status,
    QualityMetrics Metrics,
    List<string> ActiveAgents,
    Dictionary<string, object> State
);

public enum ProjectStatus
{
    Planning,
    Active,
    OnHold,
    Completed,
    Cancelled
}

public record QualityMetrics(
    double RequirementQuality,
    double CodeQuality,
    double TestCoverage,
    double EstimationAccuracy,
    int ReworkRate
);

public record WorkflowStartedEvent
{
    public string WorkflowId { get; init; } = string.Empty;
    public string WorkflowType { get; init; } = string.Empty;
    public object Context { get; init; } = new();
    public DateTime StartedAt { get; init; }
}

public record PlatformEvent
{
    public string EventId { get; init; } = Guid.NewGuid().ToString();
    public string EventType { get; init; } = string.Empty;
    public string AgentId { get; init; } = string.Empty;
    public string ProjectId { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public object Data { get; init; } = new();
}