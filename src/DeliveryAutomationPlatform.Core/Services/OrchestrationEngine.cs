using Azure.Messaging.ServiceBus;
using DeliveryAutomationPlatform.Core.Models.Platform;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace DeliveryAutomationPlatform.Core.Services;

public class OrchestrationEngine : IOrchestrationEngine
{
    private readonly ServiceBusClient _serviceBusClient;
    private readonly IStateManager _stateManager;
    private readonly ILogger<OrchestrationEngine> _logger;

    public OrchestrationEngine(
        ServiceBusClient serviceBusClient,
        IStateManager stateManager,
        ILogger<OrchestrationEngine> logger)
    {
        _serviceBusClient = serviceBusClient;
        _stateManager = stateManager;
        _logger = logger;
    }

    public async Task<string> StartWorkflowAsync(string workflowType, object context)
    {
        var workflowId = Guid.NewGuid().ToString();
        
        var workflowEvent = new WorkflowStartedEvent
        {
            WorkflowId = workflowId,
            WorkflowType = workflowType,
            Context = context,
            StartedAt = DateTime.UtcNow
        };

        await PublishEventAsync(workflowEvent);
        
        _logger.LogInformation("Started workflow {WorkflowType} with ID {WorkflowId}", 
            workflowType, workflowId);
        
        return workflowId;
    }

    public async Task PublishEventAsync<T>(T eventData) where T : class
    {
        var sender = _serviceBusClient.CreateSender("platform-events");
        var message = new ServiceBusMessage(JsonSerializer.Serialize(eventData))
        {
            Subject = typeof(T).Name,
            ContentType = "application/json"
        };

        await sender.SendMessageAsync(message);
        
        _logger.LogDebug("Published event {EventType}", typeof(T).Name);
    }

    public async Task<T?> GetProjectStateAsync<T>(string projectId) where T : class
    {
        return await _stateManager.GetStateAsync<T>($"project:{projectId}");
    }

    public async Task UpdateProjectStateAsync(string projectId, object state)
    {
        await _stateManager.SetStateAsync($"project:{projectId}", state);
        
        // Publish state change event
        await PublishEventAsync(new PlatformEvent
        {
            EventType = "ProjectStateUpdated",
            ProjectId = projectId,
            Data = state
        });
    }
}