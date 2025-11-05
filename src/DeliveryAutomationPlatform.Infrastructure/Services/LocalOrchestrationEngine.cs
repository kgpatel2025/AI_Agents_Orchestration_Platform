using DeliveryAutomationPlatform.Core.Models.Platform;
using DeliveryAutomationPlatform.Core.Services;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace DeliveryAutomationPlatform.Infrastructure.Services;

/// <summary>
/// File-based orchestration engine with persistent workflow state
/// </summary>
public class LocalOrchestrationEngine : IOrchestrationEngine
{
    private readonly IStateManager _stateManager;
    private readonly ILogger<LocalOrchestrationEngine> _logger;

    public LocalOrchestrationEngine(
        IStateManager stateManager,
        ILogger<LocalOrchestrationEngine> logger)
    {
        _stateManager = stateManager;
        _logger = logger;
    }

    public async Task<string> StartWorkflowAsync(string workflowType, object context)
    {
        var workflowId = Guid.NewGuid().ToString();
        
        try
        {
            var workflow = new WorkflowState
            {
                WorkflowId = workflowId,
                WorkflowType = workflowType,
                Context = JsonSerializer.Serialize(context),
                Status = WorkflowStatus.Started,
                StartedAt = DateTime.UtcNow,
                LastUpdatedAt = DateTime.UtcNow,
                Steps = new List<WorkflowStep>()
            };

            await _stateManager.SetStateAsync($"workflow:{workflowId}", workflow);
            
            _logger.LogInformation("Started workflow {WorkflowType} with ID {WorkflowId} (local persistence)", 
                workflowType, workflowId);

            // Add initial step
            await AddWorkflowStepAsync(workflowId, "Initialized", "Workflow started", WorkflowStepStatus.Completed);
            
            return workflowId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start workflow {WorkflowType}", workflowType);
            throw new InvalidOperationException($"Failed to start workflow: {ex.Message}", ex);
        }
    }

    public async Task PublishEventAsync<T>(T eventData) where T : class
    {
        var eventId = Guid.NewGuid().ToString();
        
        try
        {
            var eventRecord = new EventRecord
            {
                EventId = eventId,
                EventType = typeof(T).Name,
                Data = JsonSerializer.Serialize(eventData),
                PublishedAt = DateTime.UtcNow,
                ProcessedAt = null
            };

            await _stateManager.SetStateAsync($"event:{eventId}", eventRecord);
            
            _logger.LogDebug("Published event {EventType} with ID {EventId} (local persistence)", 
                typeof(T).Name, eventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish event {EventType}", typeof(T).Name);
            throw new InvalidOperationException($"Failed to publish event: {ex.Message}", ex);
        }
    }

    public async Task<T?> GetProjectStateAsync<T>(string projectId) where T : class
    {
        try
        {
            return await _stateManager.GetStateAsync<T>($"project:{projectId}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get project state for {ProjectId}", projectId);
            return null;
        }
    }

    public async Task UpdateProjectStateAsync(string projectId, object state)
    {
        try
        {
            var projectState = new ProjectState
            {
                ProjectId = projectId,
                State = JsonSerializer.Serialize(state),
                UpdatedAt = DateTime.UtcNow,
                Version = Guid.NewGuid().ToString()
            };

            await _stateManager.SetStateAsync($"project:{projectId}", projectState);
            
            _logger.LogDebug("Updated project state for {ProjectId} (local persistence)", projectId);

            // Publish state change event
            await PublishEventAsync(new ProjectStateUpdatedEvent
            {
                ProjectId = projectId,
                UpdatedAt = DateTime.UtcNow,
                Version = projectState.Version
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update project state for {ProjectId}", projectId);
            throw new InvalidOperationException($"Failed to update project state: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Add a step to an existing workflow
    /// </summary>
    public async Task AddWorkflowStepAsync(string workflowId, string stepName, string description, WorkflowStepStatus status)
    {
        try
        {
            var workflow = await _stateManager.GetStateAsync<WorkflowState>($"workflow:{workflowId}");
            if (workflow == null)
            {
                _logger.LogWarning("Workflow {WorkflowId} not found when adding step", workflowId);
                return;
            }

            var step = new WorkflowStep
            {
                StepId = Guid.NewGuid().ToString(),
                StepName = stepName,
                Description = description,
                Status = status,
                StartedAt = DateTime.UtcNow,
                CompletedAt = status == WorkflowStepStatus.Completed ? DateTime.UtcNow : null
            };

            workflow.Steps.Add(step);
            workflow.LastUpdatedAt = DateTime.UtcNow;

            await _stateManager.SetStateAsync($"workflow:{workflowId}", workflow);
            
            _logger.LogDebug("Added step {StepName} to workflow {WorkflowId}", stepName, workflowId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add step {StepName} to workflow {WorkflowId}", stepName, workflowId);
        }
    }

    /// <summary>
    /// Get workflow state
    /// </summary>
    public async Task<WorkflowState?> GetWorkflowStateAsync(string workflowId)
    {
        try
        {
            return await _stateManager.GetStateAsync<WorkflowState>($"workflow:{workflowId}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get workflow state for {WorkflowId}", workflowId);
            return null;
        }
    }

    /// <summary>
    /// Update workflow status
    /// </summary>
    public async Task UpdateWorkflowStatusAsync(string workflowId, WorkflowStatus status, string? errorMessage = null)
    {
        try
        {
            var workflow = await _stateManager.GetStateAsync<WorkflowState>($"workflow:{workflowId}");
            if (workflow == null)
            {
                _logger.LogWarning("Workflow {WorkflowId} not found when updating status", workflowId);
                return;
            }

            workflow.Status = status;
            workflow.LastUpdatedAt = DateTime.UtcNow;
            workflow.ErrorMessage = errorMessage;

            if (status == WorkflowStatus.Completed || status == WorkflowStatus.Failed)
            {
                workflow.CompletedAt = DateTime.UtcNow;
            }

            await _stateManager.SetStateAsync($"workflow:{workflowId}", workflow);
            
            _logger.LogInformation("Updated workflow {WorkflowId} status to {Status}", workflowId, status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update workflow status for {WorkflowId}", workflowId);
        }
    }
}

// Supporting models for local orchestration
public class WorkflowState
{
    public string WorkflowId { get; set; } = string.Empty;
    public string WorkflowType { get; set; } = string.Empty;
    public string Context { get; set; } = string.Empty; // JSON serialized context
    public WorkflowStatus Status { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime LastUpdatedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public List<WorkflowStep> Steps { get; set; } = new();
}

public class WorkflowStep
{
    public string StepId { get; set; } = string.Empty;
    public string StepName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public WorkflowStepStatus Status { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
}

public enum WorkflowStatus
{
    Started = 0,
    InProgress = 1,
    Completed = 2,
    Failed = 3,
    Cancelled = 4
}

public enum WorkflowStepStatus
{
    Pending = 0,
    InProgress = 1,
    Completed = 2,
    Failed = 3,
    Skipped = 4
}

public class EventRecord
{
    public string EventId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty; // JSON serialized data
    public DateTime PublishedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
}

public class ProjectState
{
    public string ProjectId { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty; // JSON serialized state
    public DateTime UpdatedAt { get; set; }
    public string Version { get; set; } = string.Empty;
}

public class ProjectStateUpdatedEvent
{
    public string ProjectId { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
    public string Version { get; set; } = string.Empty;
}