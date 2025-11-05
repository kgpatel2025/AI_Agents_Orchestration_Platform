using Microsoft.EntityFrameworkCore.ChangeTracking;
using DeliveryAutomationPlatform.Core.Models.Requirements;
using System.Text.Json;

namespace DeliveryAutomationPlatform.Infrastructure.Data;

/// <summary>
/// Custom value comparers for Entity Framework collections and complex types
/// Ensures proper comparison of collections and dictionaries in change tracking
/// </summary>
public static class ValueComparers
{
    /// <summary>
    /// Value comparer for Dictionary<string, object> used in metadata fields
    /// </summary>
    public static readonly ValueComparer<Dictionary<string, object>> StringObjectDictionaryComparer = 
        new ValueComparer<Dictionary<string, object>>(
            (c1, c2) => c1!.SequenceEqual(c2!),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.ToDictionary(kvp => kvp.Key, kvp => kvp.Value));

    /// <summary>
    /// Value comparer for Dictionary<string, double> used in custom metrics
    /// </summary>
    public static readonly ValueComparer<Dictionary<string, double>> StringDoubleComparer = 
        new ValueComparer<Dictionary<string, double>>(
            (c1, c2) => c1!.SequenceEqual(c2!),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.ToDictionary(kvp => kvp.Key, kvp => kvp.Value));

    /// <summary>
    /// Value comparer for List<string> collections
    /// </summary>
    public static readonly ValueComparer<List<string>> StringListComparer = 
        new ValueComparer<List<string>>(
            (c1, c2) => c1!.SequenceEqual(c2!),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.ToList());

    /// <summary>
    /// Value comparer for Dictionary<QualityIssueType, int> used in issue type counts
    /// </summary>
    public static readonly ValueComparer<Dictionary<QualityIssueType, int>> QualityIssueTypeDictionaryComparer = 
        new ValueComparer<Dictionary<QualityIssueType, int>>(
            (c1, c2) => c1!.SequenceEqual(c2!),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.ToDictionary(kvp => kvp.Key, kvp => kvp.Value));

    /// <summary>
    /// Value comparer for List<RequirementSection> used in processed content
    /// </summary>
    public static readonly ValueComparer<List<RequirementSection>> RequirementSectionListComparer = 
        new ValueComparer<List<RequirementSection>>(
            (c1, c2) => c1!.SequenceEqual(c2!, new RequirementSectionComparer()),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.Select(rs => new RequirementSection 
            { 
                Type = rs.Type,
                Content = rs.Content, 
                StartPosition = rs.StartPosition,
                EndPosition = rs.EndPosition
            }).ToList());
}

/// <summary>
/// Custom equality comparer for RequirementSection
/// </summary>
public class RequirementSectionComparer : IEqualityComparer<RequirementSection>
{
    public bool Equals(RequirementSection? x, RequirementSection? y)
    {
        if (x == null && y == null) return true;
        if (x == null || y == null) return false;
        
        return x.Type == y.Type &&
               x.Content == y.Content &&
               x.StartPosition == y.StartPosition &&
               x.EndPosition == y.EndPosition;
    }

    public int GetHashCode(RequirementSection obj)
    {
        return HashCode.Combine(obj.Type, obj.Content, obj.StartPosition, obj.EndPosition);
    }
}