namespace DeliveryAutomationPlatform.Core.Services.Configuration;

public interface IQualityThresholdService
{
    Task<QualityThresholds> GetThresholdsAsync(string projectType);
    Task UpdateThresholdsAsync(string projectType, QualityThresholds thresholds);
    Task<List<string>> GetSupportedProjectTypesAsync();
}

public interface ITrendAnalysisService
{
    Task<QualityTrend> GetQualityTrendAsync(string projectId, TimeSpan period);
    Task<List<TrendDataPoint>> GetHistoricalDataAsync(string projectId, DateTime startDate, DateTime endDate);
    Task RecordQualityMetricAsync(string projectId, QualityMetricRecord record);
}

public record QualityThresholds(
    double PassingScore,
    double WarningScore,
    Dictionary<string, double> CategoryThresholds,
    Dictionary<string, double> CategoryWeights
);

public record QualityTrend(
    string ProjectId,
    TimeSpan Period,
    double AverageScore,
    double TrendDirection, // Positive = improving, Negative = declining
    List<TrendDataPoint> DataPoints
);

public record TrendDataPoint(
    DateTime Timestamp,
    double Score,
    Dictionary<string, double> CategoryScores,
    string AnalysisId
);

public record QualityMetricRecord(
    string ProjectId,
    DateTime Timestamp,
    double OverallScore,
    Dictionary<string, double> CategoryScores,
    string AnalysisId,
    string RequirementType
);