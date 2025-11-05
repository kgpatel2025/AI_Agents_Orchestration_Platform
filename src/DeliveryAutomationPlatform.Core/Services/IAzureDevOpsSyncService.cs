using DeliveryAutomationPlatform.Core.Models.AzureDevOps;

namespace DeliveryAutomationPlatform.Core.Services;

/// <summary>
/// Interface for Azure DevOps synchronization service
/// Handles initial pull and incremental sync from Azure DevOps to local database
/// </summary>
public interface IAzureDevOpsSyncService
{
    /// <summary>
    /// Performs an initial full sync of all projects and work items from Azure DevOps
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Sync session result</returns>
    Task<AzureDevOpsSyncSession> PerformInitialSyncAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Performs an incremental sync of changes since the last sync
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Sync session result</returns>
    Task<AzureDevOpsSyncSession> PerformIncrementalSyncAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Performs a full sync of a specific project
    /// </summary>
    /// <param name="projectId">Azure DevOps project ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Sync session result</returns>
    Task<AzureDevOpsSyncSession> SyncProjectAsync(string projectId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Gets the status of the last sync operation
    /// </summary>
    /// <returns>Last sync session</returns>
    Task<AzureDevOpsSyncSession?> GetLastSyncStatusAsync();
    
    /// <summary>
    /// Gets all sync sessions with optional filtering
    /// </summary>
    /// <param name="syncType">Optional sync type filter</param>
    /// <param name="status">Optional status filter</param>
    /// <param name="limit">Maximum number of sessions to return</param>
    /// <returns>List of sync sessions</returns>
    Task<IEnumerable<AzureDevOpsSyncSession>> GetSyncHistoryAsync(string? syncType = null, string? status = null, int limit = 50);
    
    /// <summary>
    /// Checks if an initial sync has been performed
    /// </summary>
    /// <returns>True if initial sync has been completed</returns>
    Task<bool> HasPerformedInitialSyncAsync();
    
    /// <summary>
    /// Gets sync metadata for a specific entity
    /// </summary>
    /// <param name="entityType">Entity type (Projects or WorkItems)</param>
    /// <param name="entityId">Entity ID</param>
    /// <returns>Sync metadata</returns>
    Task<AzureDevOpsSyncMetadata?> GetSyncMetadataAsync(string entityType, string entityId);
    
    /// <summary>
    /// Updates sync metadata for an entity
    /// </summary>
    /// <param name="metadata">Sync metadata to update</param>
    /// <returns>Task</returns>
    Task UpdateSyncMetadataAsync(AzureDevOpsSyncMetadata metadata);
}