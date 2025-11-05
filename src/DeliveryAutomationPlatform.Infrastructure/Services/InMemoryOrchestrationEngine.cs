using DeliveryAutomationPlatform.Core.Models.Platform;
using DeliveryAutomationPlatform.Core.Services;
using Microsoft.Extensions.Logging;

namespace DeliveryAutomationPlatform.Infrastructure.Services;

/// <summary>
/// In-memory orchestration engine for development and testing environments
/// </summary>
public class InMemoryOrchestrationEngine : IOrchestrationEngine
{
    private readonly IStateManager _stateManager;
    private readonly ILogger<InMemoryOrchestrationEngine> _logger;

    public InMemoryOrchestrationEngine(
        IStateManager stateManager,
        ILogger<InMemoryOrchestrationEngine> logger)
    {
        _stateManager = stateManager;
        _logger = logger;
    }

    public async Task<string> StartWorkflowAsync(string workflowType, object context)
    {
        var workflowId = Guid.NewGuid().ToString();
        
        _logger.LogInformation("Started workflow {WorkflowType} with ID {WorkflowId} (in-memory)", 
            workflowType, workflowId);

        // Store workflow context for potential retrieval
        await _stateManager.SetStateAsync($"workflow:{workflowId}", new
        {
            WorkflowId = workflowId,
            WorkflowType = workflowType,
            Context = context,
            StartedAt = DateTime.UtcNow,
            Status = "Started"
        });
        
        return workflowId;
    }

    public async Task PublishEventAsync<T>(T eventData) where T : class
    {
        var eventId = Guid.NewGuid().ToString();
        
        _logger.LogDebug("Published event {EventType} with ID {EventId} (in-memory)", 
            typeof(T).Name, eventId);

        // Store event for potential retrieval/debugging
        await _stateManager.SetStateAsync($"event:{eventId}", new
        {
            EventId = eventId,
            EventType = typeof(T).Name,
            Data = eventData,
            PublishedAt = DateTime.UtcNow
        });
    }

    public async Task<T?> GetProjectStateAsync<T>(string projectId) where T : class
    {
        return await _stateManager.GetStateAsync<T>($"project:{projectId}");
    }

    public async Task UpdateProjectStateAsync(string projectId, object state)
    {
        await _stateManager.SetStateAsync($"project:{projectId}", state);
        
        _logger.LogDebug("Updated project state for {ProjectId} (in-memory)", projectId);

        // Publish state change event (in-memory)
        await PublishEventAsync(new
        {
            EventType = "ProjectStateUpdated",
            ProjectId = projectId,
            Data = state,
            UpdatedAt = DateTime.UtcNow
        });
    }
}