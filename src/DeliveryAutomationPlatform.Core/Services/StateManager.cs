using DeliveryAutomationPlatform.Core.Models.Platform;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace DeliveryAutomationPlatform.Core.Services;

public class InMemoryStateManager : IStateManager
{
    private readonly Dictionary<string, string> _stateStore = new();
    private readonly ILogger<InMemoryStateManager> _logger;

    public InMemoryStateManager(ILogger<InMemoryStateManager> logger)
    {
        _logger = logger;
    }

    public Task<T?> GetStateAsync<T>(string key) where T : class
    {
        if (_stateStore.TryGetValue(key, out var json))
        {
            try
            {
                var state = JsonSerializer.Deserialize<T>(json);
                _logger.LogDebug("Retrieved state for key {Key}", key);
                return Task.FromResult(state);
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Failed to deserialize state for key {Key}", key);
            }
        }
        
        return Task.FromResult<T?>(null);
    }

    public Task SetStateAsync<T>(string key, T state) where T : class
    {
        var json = JsonSerializer.Serialize(state);
        _stateStore[key] = json;
        _logger.LogDebug("Set state for key {Key}", key);
        return Task.CompletedTask;
    }

    public Task DeleteStateAsync(string key)
    {
        _stateStore.Remove(key);
        _logger.LogDebug("Deleted state for key {Key}", key);
        return Task.CompletedTask;
    }
}

public class AgentRegistry : IAgentRegistry
{
    private readonly IAgentRepository _repository;
    private readonly ILogger<AgentRegistry> _logger;

    public AgentRegistry(IAgentRepository repository, ILogger<AgentRegistry> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task RegisterAgentAsync(Agent agent)
    {
        await _repository.CreateAsync(agent);
        _logger.LogInformation("Registered agent {AgentName} with ID {AgentId}", 
            agent.Name, agent.Id);
    }

    public async Task<Agent?> GetAgentAsync(string agentId)
    {
        return await _repository.GetByIdAsync(agentId);
    }

    public async Task<List<Agent>> GetAllAgentsAsync()
    {
        return await _repository.GetAllAsync();
    }

    public async Task UpdateAgentStatusAsync(string agentId, AgentStatus status)
    {
        var agent = await _repository.GetByIdAsync(agentId);
        if (agent != null)
        {
            var updatedAgent = agent with { Status = status, LastHealthCheck = DateTime.UtcNow };
            await _repository.UpdateAsync(updatedAgent);
            _logger.LogDebug("Updated agent {AgentId} status to {Status}", agentId, status);
        }
    }

    public async Task<List<Agent>> GetAgentsByCapabilityAsync(string capability)
    {
        var allAgents = await _repository.GetAllAsync();
        return allAgents.Where(a => a.Capabilities.InputTypes.Contains(capability) || 
                                   a.Capabilities.OutputTypes.Contains(capability)).ToList();
    }
}

public class InMemoryAgentRepository : IAgentRepository
{
    private readonly Dictionary<string, Agent> _agents = new();
    private readonly ILogger<InMemoryAgentRepository> _logger;

    public InMemoryAgentRepository(ILogger<InMemoryAgentRepository> logger)
    {
        _logger = logger;
    }

    public Task<Agent?> GetByIdAsync(string id)
    {
        _agents.TryGetValue(id, out var agent);
        return Task.FromResult(agent);
    }

    public Task<List<Agent>> GetAllAsync()
    {
        return Task.FromResult(_agents.Values.ToList());
    }

    public Task CreateAsync(Agent agent)
    {
        _agents[agent.Id] = agent;
        _logger.LogDebug("Created agent {AgentId}", agent.Id);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Agent agent)
    {
        _agents[agent.Id] = agent;
        _logger.LogDebug("Updated agent {AgentId}", agent.Id);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string id)
    {
        _agents.Remove(id);
        _logger.LogDebug("Deleted agent {AgentId}", id);
        return Task.CompletedTask;
    }
}