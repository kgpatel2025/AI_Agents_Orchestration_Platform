using DeliveryAutomationPlatform.Core.Models.Platform;
using DeliveryAutomationPlatform.Core.Services;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace DeliveryAutomationPlatform.Infrastructure.Services;

/// <summary>
/// File-based state manager for local persistence without requiring external dependencies
/// </summary>
public class FileBasedStateManager : IStateManager
{
    private readonly string _stateDirectory;
    private readonly ILogger<FileBasedStateManager> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public FileBasedStateManager(ILogger<FileBasedStateManager> logger)
    {
        _logger = logger;
        _stateDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), 
            "DeliveryAutomationPlatform", "State");
        
        // Ensure state directory exists
        Directory.CreateDirectory(_stateDirectory);
        
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };
        
        _logger.LogInformation("Initialized FileBasedStateManager with directory: {StateDirectory}", _stateDirectory);
    }

    public async Task<T?> GetStateAsync<T>(string key) where T : class
    {
        try
        {
            var fileName = GetFileName(key);
            var filePath = Path.Combine(_stateDirectory, fileName);
            
            if (!File.Exists(filePath))
            {
                _logger.LogDebug("State file not found for key {Key}", key);
                return null;
            }

            var json = await File.ReadAllTextAsync(filePath);
            var state = JsonSerializer.Deserialize<T>(json, _jsonOptions);
            
            _logger.LogDebug("Retrieved state for key {Key} from file {FileName}", key, fileName);
            return state;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve state for key {Key}", key);
            return null;
        }
    }

    public async Task SetStateAsync<T>(string key, T state) where T : class
    {
        try
        {
            var fileName = GetFileName(key);
            var filePath = Path.Combine(_stateDirectory, fileName);
            
            var json = JsonSerializer.Serialize(state, _jsonOptions);
            await File.WriteAllTextAsync(filePath, json);
            
            _logger.LogDebug("Set state for key {Key} to file {FileName}", key, fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to set state for key {Key}", key);
            throw;
        }
    }

    public async Task DeleteStateAsync(string key)
    {
        try
        {
            var fileName = GetFileName(key);
            var filePath = Path.Combine(_stateDirectory, fileName);
            
            if (File.Exists(filePath))
            {
                await Task.Run(() => File.Delete(filePath));
                _logger.LogDebug("Deleted state for key {Key} from file {FileName}", key, fileName);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete state for key {Key}", key);
            throw;
        }
    }

    /// <summary>
    /// Convert state key to safe filename
    /// </summary>
    private static string GetFileName(string key)
    {
        // Replace invalid file name characters with underscores
        var invalidChars = Path.GetInvalidFileNameChars();
        var safeKey = new string(key.Select(c => invalidChars.Contains(c) ? '_' : c).ToArray());
        
        // Add .json extension and ensure reasonable length
        return $"{safeKey.Substring(0, Math.Min(safeKey.Length, 200))}.json";
    }

    /// <summary>
    /// Get all state keys (for debugging/maintenance)
    /// </summary>
    public async Task<List<string>> GetAllKeysAsync()
    {
        try
        {
            var files = Directory.GetFiles(_stateDirectory, "*.json");
            return await Task.FromResult(files.Select(f => Path.GetFileNameWithoutExtension(f)
                .Replace('_', ':')).ToList());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get all state keys");
            return new List<string>();
        }
    }

    /// <summary>
    /// Clean up old state files (for maintenance)
    /// </summary>
    public async Task CleanupOldStateAsync(TimeSpan maxAge)
    {
        try
        {
            var cutoffTime = DateTime.UtcNow - maxAge;
            var files = Directory.GetFiles(_stateDirectory, "*.json");
            var deletedCount = 0;

            foreach (var file in files)
            {
                var fileInfo = new FileInfo(file);
                if (fileInfo.LastWriteTimeUtc < cutoffTime)
                {
                    await Task.Run(() => File.Delete(file));
                    deletedCount++;
                }
            }

            if (deletedCount > 0)
            {
                _logger.LogInformation("Cleaned up {DeletedCount} old state files older than {MaxAge}", 
                    deletedCount, maxAge);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cleanup old state files");
        }
    }
}