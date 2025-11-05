using DeliveryAutomationPlatform.Core.Models.Platform;
using DeliveryAutomationPlatform.Core.Services;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace DeliveryAutomationPlatform.API.Controllers;

/// <summary>
/// Orchestration Engine API for workflow management and agent coordination
/// Provides enterprise-grade orchestration capabilities with Azure Service Bus integration
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class OrchestrationController : ControllerBase
{
    private readonly IOrchestrationEngine _orchestrationEngine;
    private readonly IAgentRegistry _agentRegistry;
    private readonly ILogger<OrchestrationController> _logger;

    public OrchestrationController(
        IOrchestrationEngine orchestrationEngine,
        IAgentRegistry agentRegistry,
        ILogger<OrchestrationController> logger)
    {
        _orchestrationEngine = orchestrationEngine;
        _agentRegistry = agentRegistry;
        _logger = logger;
    }

    /// <summary>
    /// Start a new workflow with specified type and context
    /// </summary>
    /// <param name="request">Workflow initiation request</param>
    /// <returns>Workflow ID for tracking</returns>
    [HttpPost("workflows/start")]
    [ProducesResponseType(typeof(WorkflowStartResponse), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 500)]
    public async Task<IActionResult> StartWorkflow([FromBody] StartWorkflowRequest request)
    {
        try
        {
            _logger.LogInformation("Starting workflow {WorkflowType} with context: {Context}",
                request.WorkflowType, request.Context);

            var workflowId = await _orchestrationEngine.StartWorkflowAsync(request.WorkflowType, request.Context);

            return Ok(new WorkflowStartResponse
            {
                WorkflowId = workflowId,
                WorkflowType = request.WorkflowType,
                Status = "Started",
                StartedAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start workflow {WorkflowType}", request.WorkflowType);
            return StatusCode(500, new ProblemDetails
            {
                Title = "Failed to start workflow",
                Detail = ex.Message,
                Status = 500
            });
        }
    }

    /// <summary>
    /// Publish an event to the orchestration engine
    /// </summary>
    /// <param name="request">Event publishing request</param>
    /// <returns>Event publishing confirmation</returns>
    [HttpPost("events/publish")]
    [ProducesResponseType(typeof(EventPublishResponse), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 500)]
    public async Task<IActionResult> PublishEvent([FromBody] PublishEventRequest request)
    {
        try
        {
            _logger.LogInformation("Publishing event {EventType} with data: {Data}",
                request.EventType, request.Data);

            // Create a dynamic event object
            var eventData = new
            {
                EventType = request.EventType,
                Data = request.Data,
                PublishedAt = DateTime.UtcNow,
                PublishedBy = "API"
            };

            await _orchestrationEngine.PublishEventAsync(eventData);

            return Ok(new EventPublishResponse
            {
                EventType = request.EventType,
                Status = "Published",
                PublishedAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish event {EventType}", request.EventType);
            return StatusCode(500, new ProblemDetails
            {
                Title = "Failed to publish event",
                Detail = ex.Message,
                Status = 500
            });
        }
    }

    /// <summary>
    /// Get project state by project ID
    /// </summary>
    /// <param name="projectId">Project identifier</param>
    /// <returns>Current project state</returns>
    [HttpGet("projects/{projectId}/state")]
    [ProducesResponseType(typeof(ProjectStateResponse), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 500)]
    public async Task<IActionResult> GetProjectState([FromRoute] string projectId)
    {
        try
        {
            var state = await _orchestrationEngine.GetProjectStateAsync<object>(projectId);
            
            if (state == null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Project state not found",
                    Detail = $"No state found for project {projectId}",
                    Status = 404
                });
            }

            return Ok(new ProjectStateResponse
            {
                ProjectId = projectId,
                State = state,
                RetrievedAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get project state for {ProjectId}", projectId);
            return StatusCode(500, new ProblemDetails
            {
                Title = "Failed to get project state",
                Detail = ex.Message,
                Status = 500
            });
        }
    }

    /// <summary>
    /// Update project state
    /// </summary>
    /// <param name="projectId">Project identifier</param>
    /// <param name="request">Project state update request</param>
    /// <returns>Update confirmation</returns>
    [HttpPut("projects/{projectId}/state")]
    [ProducesResponseType(typeof(ProjectStateUpdateResponse), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 500)]
    public async Task<IActionResult> UpdateProjectState([FromRoute] string projectId, [FromBody] UpdateProjectStateRequest request)
    {
        try
        {
            _logger.LogInformation("Updating project state for {ProjectId}", projectId);

            await _orchestrationEngine.UpdateProjectStateAsync(projectId, request.State);

            return Ok(new ProjectStateUpdateResponse
            {
                ProjectId = projectId,
                Status = "Updated",
                UpdatedAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update project state for {ProjectId}", projectId);
            return StatusCode(500, new ProblemDetails
            {
                Title = "Failed to update project state",
                Detail = ex.Message,
                Status = 500
            });
        }
    }

    /// <summary>
    /// Register a new agent in the system
    /// </summary>
    /// <param name="request">Agent registration request</param>
    /// <returns>Agent registration confirmation</returns>
    [HttpPost("agents/register")]
    [ProducesResponseType(typeof(AgentRegistrationResponse), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 500)]
    public async Task<IActionResult> RegisterAgent([FromBody] RegisterAgentRequest request)
    {
        try
        {
            _logger.LogInformation("Registering agent {AgentName} with capabilities: {Capabilities}",
                request.Name, string.Join(", ", request.Capabilities?.InputTypes ?? new List<string>()));

            var agent = new Agent(
                Id: request.Id ?? $"agent_{Guid.NewGuid():N}",
                Name: request.Name,
                Purpose: request.Description,
                Status: AgentStatus.Active,
                Capabilities: request.Capabilities ?? new AgentCapabilities(
                    InputTypes: new List<string>(),
                    OutputTypes: new List<string>(),
                    IntegrationPoints: new List<string>(),
                    AverageProcessingTime: TimeSpan.FromMinutes(1)
                ),
                LastHealthCheck: DateTime.UtcNow,
                Configuration: new Dictionary<string, object>
                {
                    {"Version", request.Version ?? "1.0.0"},
                    {"HealthCheckEndpoint", request.HealthCheckEndpoint ?? ""},
                    {"RegisteredAt", DateTime.UtcNow}
                }
            );

            await _agentRegistry.RegisterAgentAsync(agent);

            return Ok(new AgentRegistrationResponse
            {
                AgentId = agent.Id,
                Name = agent.Name,
                Status = "Registered",
                RegisteredAt = (DateTime)agent.Configuration["RegisteredAt"]
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register agent {AgentName}", request.Name);
            return StatusCode(500, new ProblemDetails
            {
                Title = "Failed to register agent",
                Detail = ex.Message,
                Status = 500
            });
        }
    }

    /// <summary>
    /// Get all registered agents
    /// </summary>
    /// <returns>List of all registered agents</returns>
    [HttpGet("agents")]
    [ProducesResponseType(typeof(AgentListResponse), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 500)]
    public async Task<IActionResult> GetAllAgents()
    {
        try
        {
            var agents = await _agentRegistry.GetAllAgentsAsync();

            return Ok(new AgentListResponse
            {
                Agents = agents,
                Count = agents.Count,
                RetrievedAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get all agents");
            return StatusCode(500, new ProblemDetails
            {
                Title = "Failed to get agents",
                Detail = ex.Message,
                Status = 500
            });
        }
    }

    /// <summary>
    /// Get agent by ID
    /// </summary>
    /// <param name="agentId">Agent identifier</param>
    /// <returns>Agent details</returns>
    [HttpGet("agents/{agentId}")]
    [ProducesResponseType(typeof(AgentResponse), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 500)]
    public async Task<IActionResult> GetAgent([FromRoute] string agentId)
    {
        try
        {
            var agent = await _agentRegistry.GetAgentAsync(agentId);
            
            if (agent == null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Agent not found",
                    Detail = $"No agent found with ID {agentId}",
                    Status = 404
                });
            }

            return Ok(new AgentResponse
            {
                Agent = agent,
                RetrievedAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get agent {AgentId}", agentId);
            return StatusCode(500, new ProblemDetails
            {
                Title = "Failed to get agent",
                Detail = ex.Message,
                Status = 500
            });
        }
    }

    /// <summary>
    /// Update agent status
    /// </summary>
    /// <param name="agentId">Agent identifier</param>
    /// <param name="request">Status update request</param>
    /// <returns>Status update confirmation</returns>
    [HttpPut("agents/{agentId}/status")]
    [ProducesResponseType(typeof(AgentStatusUpdateResponse), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 500)]
    public async Task<IActionResult> UpdateAgentStatus([FromRoute] string agentId, [FromBody] UpdateAgentStatusRequest request)
    {
        try
        {
            _logger.LogInformation("Updating agent {AgentId} status to {Status}", agentId, request.Status);

            await _agentRegistry.UpdateAgentStatusAsync(agentId, request.Status);

            return Ok(new AgentStatusUpdateResponse
            {
                AgentId = agentId,
                Status = request.Status.ToString(),
                UpdatedAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update agent status for {AgentId}", agentId);
            return StatusCode(500, new ProblemDetails
            {
                Title = "Failed to update agent status",
                Detail = ex.Message,
                Status = 500
            });
        }
    }

    /// <summary>
    /// Get agents by capability
    /// </summary>
    /// <param name="capability">Capability to search for</param>
    /// <returns>List of agents with the specified capability</returns>
    [HttpGet("agents/capability/{capability}")]
    [ProducesResponseType(typeof(AgentListResponse), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 500)]
    public async Task<IActionResult> GetAgentsByCapability([FromRoute] string capability)
    {
        try
        {
            var agents = await _agentRegistry.GetAgentsByCapabilityAsync(capability);

            return Ok(new AgentListResponse
            {
                Agents = agents,
                Count = agents.Count,
                RetrievedAt = DateTime.UtcNow,
                FilteredBy = $"Capability: {capability}"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get agents by capability {Capability}", capability);
            return StatusCode(500, new ProblemDetails
            {
                Title = "Failed to get agents by capability",
                Detail = ex.Message,
                Status = 500
            });
        }
    }
}

#region Request/Response Models

/// <summary>
/// Request model for starting a new workflow
/// </summary>
public class StartWorkflowRequest
{
    [Required]
    public string WorkflowType { get; set; } = string.Empty;
    
    public object Context { get; set; } = new();
}

/// <summary>
/// Response model for workflow start operation
/// </summary>
public class WorkflowStartResponse
{
    public string WorkflowId { get; set; } = string.Empty;
    public string WorkflowType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
}

/// <summary>
/// Request model for publishing events
/// </summary>
public class PublishEventRequest
{
    [Required]
    public string EventType { get; set; } = string.Empty;
    
    public object Data { get; set; } = new();
}

/// <summary>
/// Response model for event publishing
/// </summary>
public class EventPublishResponse
{
    public string EventType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime PublishedAt { get; set; }
}

/// <summary>
/// Response model for project state retrieval
/// </summary>
public class ProjectStateResponse
{
    public string ProjectId { get; set; } = string.Empty;
    public object State { get; set; } = new();
    public DateTime RetrievedAt { get; set; }
}

/// <summary>
/// Request model for updating project state
/// </summary>
public class UpdateProjectStateRequest
{
    [Required]
    public object State { get; set; } = new();
}

/// <summary>
/// Response model for project state update
/// </summary>
public class ProjectStateUpdateResponse
{
    public string ProjectId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Request model for agent registration
/// </summary>
public class RegisterAgentRequest
{
    public string? Id { get; set; }
    
    [Required]
    public string Name { get; set; } = string.Empty;
    
    public string Description { get; set; } = string.Empty;
    public string? Version { get; set; }
    public AgentCapabilities? Capabilities { get; set; }
    public string? HealthCheckEndpoint { get; set; }
}

/// <summary>
/// Response model for agent registration
/// </summary>
public class AgentRegistrationResponse
{
    public string AgentId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime RegisteredAt { get; set; }
}

/// <summary>
/// Response model for agent retrieval
/// </summary>
public class AgentResponse
{
    public Agent Agent { get; set; } = new Agent("", "", "", AgentStatus.Active, 
        new AgentCapabilities(new List<string>(), new List<string>(), new List<string>(), TimeSpan.Zero), 
        DateTime.UtcNow, new Dictionary<string, object>());
    public DateTime RetrievedAt { get; set; }
}

/// <summary>
/// Response model for agent list operations
/// </summary>
public class AgentListResponse
{
    public List<Agent> Agents { get; set; } = new();
    public int Count { get; set; }
    public DateTime RetrievedAt { get; set; }
    public string? FilteredBy { get; set; }
}

/// <summary>
/// Request model for updating agent status
/// </summary>
public class UpdateAgentStatusRequest
{
    [Required]
    public AgentStatus Status { get; set; }
}

/// <summary>
/// Response model for agent status update
/// </summary>
public class AgentStatusUpdateResponse
{
    public string AgentId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}

#endregion