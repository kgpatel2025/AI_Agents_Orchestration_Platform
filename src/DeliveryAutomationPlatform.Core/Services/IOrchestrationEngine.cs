using DeliveryAutomationPlatform.Core.Models.Platform;

namespace DeliveryAutomationPlatform.Core.Services;

public interface IOrchestrationEngine
{
    Task<string> StartWorkflowAsync(string workflowType, object context);
    Task PublishEventAsync<T>(T eventData) where T : class;
    Task<T?> GetProjectStateAsync<T>(string projectId) where T : class;
    Task UpdateProjectStateAsync(string projectId, object state);
}

public interface IStateManager
{
    Task<T?> GetStateAsync<T>(string key) where T : class;
    Task SetStateAsync<T>(string key, T state) where T : class;
    Task DeleteStateAsync(string key);
}

public interface IAgentRegistry
{
    Task RegisterAgentAsync(Agent agent);
    Task<Agent?> GetAgentAsync(string agentId);
    Task<List<Agent>> GetAllAgentsAsync();
    Task UpdateAgentStatusAsync(string agentId, AgentStatus status);
    Task<List<Agent>> GetAgentsByCapabilityAsync(string capability);
}

public interface IAgentRepository
{
    Task<Agent?> GetByIdAsync(string id);
    Task<List<Agent>> GetAllAsync();
    Task CreateAsync(Agent agent);
    Task UpdateAsync(Agent agent);
    Task DeleteAsync(string id);
}