using DeliveryAutomationPlatform.Core.Models.Platform;
using DeliveryAutomationPlatform.Core.Services;
using Microsoft.Extensions.Logging;

namespace DeliveryAutomationPlatform.Infrastructure.Repositories;

/// <summary>
/// File-based agent repository with persistent storage
/// Uses FileBasedStateManager for enterprise-grade agent state persistence
/// </summary>
public class FileBasedAgentRepository : IAgentRepository
{
    private readonly IStateManager _stateManager;
    private readonly ILogger<FileBasedAgentRepository> _logger;
    private const string AGENTS_INDEX_KEY = "agents:index";

    public FileBasedAgentRepository(IStateManager stateManager, ILogger<FileBasedAgentRepository> logger)
    {
        _stateManager = stateManager;
        _logger = logger;
    }

    /// <summary>
    /// Get agent by ID
    /// </summary>
    public async Task<Agent?> GetByIdAsync(string id)
    {
        try
        {
            var agent = await _stateManager.GetStateAsync<Agent>($"agent:{id}");
            if (agent != null)
            {
                _logger.LogDebug("Retrieved agent {AgentId} from file storage", id);
            }
            return agent;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get agent {AgentId} from file storage", id);
            return null;
        }
    }

    /// <summary>
    /// Get all agents
    /// </summary>
    public async Task<List<Agent>> GetAllAsync()
    {
        try
        {
            var agentIndex = await GetAgentIndexAsync();
            var agents = new List<Agent>();

            foreach (var agentId in agentIndex)
            {
                var agent = await GetByIdAsync(agentId);
                if (agent != null)
                {
                    agents.Add(agent);
                }
            }

            _logger.LogDebug("Retrieved {Count} agents from file storage", agents.Count);
            return agents;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get all agents from file storage");
            return new List<Agent>();
        }
    }

    /// <summary>
    /// Create a new agent
    /// </summary>
    public async Task CreateAsync(Agent agent)
    {
        try
        {
            // Store the agent
            await _stateManager.SetStateAsync($"agent:{agent.Id}", agent);
            
            // Update the agent index
            await AddToAgentIndexAsync(agent.Id);
            
            _logger.LogInformation("Created agent {AgentId} ({AgentName}) in file storage", 
                agent.Id, agent.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create agent {AgentId} in file storage", agent.Id);
            throw new InvalidOperationException($"Failed to create agent: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Update an existing agent
    /// </summary>
    public async Task UpdateAsync(Agent agent)
    {
        try
        {
            // Check if agent exists
            var existingAgent = await GetByIdAsync(agent.Id);
            if (existingAgent == null)
            {
                _logger.LogWarning("Attempted to update non-existent agent {AgentId}", agent.Id);
                throw new InvalidOperationException($"Agent {agent.Id} not found");
            }

            // Update the agent
            await _stateManager.SetStateAsync($"agent:{agent.Id}", agent);
            
            _logger.LogInformation("Updated agent {AgentId} ({AgentName}) in file storage", 
                agent.Id, agent.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update agent {AgentId} in file storage", agent.Id);
            throw new InvalidOperationException($"Failed to update agent: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Delete an agent
    /// </summary>
    public async Task DeleteAsync(string id)
    {
        try
        {
            // Check if agent exists
            var existingAgent = await GetByIdAsync(id);
            if (existingAgent == null)
            {
                _logger.LogWarning("Attempted to delete non-existent agent {AgentId}", id);
                return;
            }

            // Delete the agent
            await _stateManager.DeleteStateAsync($"agent:{id}");
            
            // Update the agent index
            await RemoveFromAgentIndexAsync(id);
            
            _logger.LogInformation("Deleted agent {AgentId} from file storage", id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete agent {AgentId} from file storage", id);
            throw new InvalidOperationException($"Failed to delete agent: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get the list of agent IDs from the index
    /// </summary>
    private async Task<List<string>> GetAgentIndexAsync()
    {
        try
        {
            var index = await _stateManager.GetStateAsync<List<string>>(AGENTS_INDEX_KEY);
            return index ?? new List<string>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get agent index from file storage");
            return new List<string>();
        }
    }

    /// <summary>
    /// Add an agent ID to the index
    /// </summary>
    private async Task AddToAgentIndexAsync(string agentId)
    {
        try
        {
            var index = await GetAgentIndexAsync();
            if (!index.Contains(agentId))
            {
                index.Add(agentId);
                await _stateManager.SetStateAsync(AGENTS_INDEX_KEY, index);
                _logger.LogDebug("Added agent {AgentId} to index", agentId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add agent {AgentId} to index", agentId);
            throw;
        }
    }

    /// <summary>
    /// Remove an agent ID from the index
    /// </summary>
    private async Task RemoveFromAgentIndexAsync(string agentId)
    {
        try
        {
            var index = await GetAgentIndexAsync();
            if (index.Remove(agentId))
            {
                await _stateManager.SetStateAsync(AGENTS_INDEX_KEY, index);
                _logger.LogDebug("Removed agent {AgentId} from index", agentId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to remove agent {AgentId} from index", agentId);
            throw;
        }
    }
}