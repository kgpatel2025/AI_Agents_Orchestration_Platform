using System.ComponentModel.DataAnnotations;

namespace DeliveryAutomationPlatform.API.Controllers;

/// <summary>
/// Request model for creating a new requirement
/// </summary>
public record CreateRequirementRequest
{
    [Required]
    public string Title { get; init; } = string.Empty;
    
    [Required] 
    public string Description { get; init; } = string.Empty;
    
    public string Priority { get; init; } = "Medium";
    
    public string ProjectId { get; init; } = string.Empty;
    
    public List<string>? AcceptanceCriteria { get; init; }
}