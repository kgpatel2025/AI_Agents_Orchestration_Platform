using Microsoft.Extensions.Logging;

namespace DeliveryAutomationPlatform.Core.Services.Configuration;

public class QualityThresholdService : IQualityThresholdService
{
    private readonly Dictionary<string, QualityThresholds> _thresholds;
    private readonly ILogger<QualityThresholdService> _logger;

    public QualityThresholdService(ILogger<QualityThresholdService> logger)
    {
        _logger = logger;
        _thresholds = InitializeDefaultThresholds();
    }

    public Task<QualityThresholds> GetThresholdsAsync(string projectType)
    {
        if (_thresholds.TryGetValue(projectType.ToLower(), out var thresholds))
        {
            return Task.FromResult(thresholds);
        }

        // Return default thresholds if project type not found
        return Task.FromResult(_thresholds["default"]);
    }

    public Task UpdateThresholdsAsync(string projectType, QualityThresholds thresholds)
    {
        _thresholds[projectType.ToLower()] = thresholds;
        _logger.LogInformation("Updated quality thresholds for project type {ProjectType}", projectType);
        return Task.CompletedTask;
    }

    public Task<List<string>> GetSupportedProjectTypesAsync()
    {
        return Task.FromResult(_thresholds.Keys.ToList());
    }

    private static Dictionary<string, QualityThresholds> InitializeDefaultThresholds()
    {
        return new Dictionary<string, QualityThresholds>
        {
            ["default"] = new QualityThresholds(
                PassingScore: 80.0,
                WarningScore: 70.0,
                CategoryThresholds: new Dictionary<string, double>
                {
                    ["BusinessValue"] = 80.0,
                    ["Clarity"] = 75.0,
                    ["Testability"] = 80.0,
                    ["Dependencies"] = 70.0,
                    ["Traceability"] = 75.0
                },
                CategoryWeights: new Dictionary<string, double>
                {
                    ["BusinessValue"] = 0.25,
                    ["Clarity"] = 0.20,
                    ["Testability"] = 0.25,
                    ["Dependencies"] = 0.15,
                    ["Traceability"] = 0.15
                }
            ),
            ["enterprise"] = new QualityThresholds(
                PassingScore: 90.0,
                WarningScore: 80.0,
                CategoryThresholds: new Dictionary<string, double>
                {
                    ["BusinessValue"] = 85.0,
                    ["Clarity"] = 85.0,
                    ["Testability"] = 90.0,
                    ["Dependencies"] = 80.0,
                    ["Traceability"] = 85.0
                },
                CategoryWeights: new Dictionary<string, double>
                {
                    ["BusinessValue"] = 0.25,
                    ["Clarity"] = 0.20,
                    ["Testability"] = 0.25,
                    ["Dependencies"] = 0.15,
                    ["Traceability"] = 0.15
                }
            ),
            ["agile"] = new QualityThresholds(
                PassingScore: 75.0,
                WarningScore: 65.0,
                CategoryThresholds: new Dictionary<string, double>
                {
                    ["BusinessValue"] = 75.0,
                    ["Clarity"] = 70.0,
                    ["Testability"] = 85.0,
                    ["Dependencies"] = 65.0,
                    ["Traceability"] = 70.0
                },
                CategoryWeights: new Dictionary<string, double>
                {
                    ["BusinessValue"] = 0.20,
                    ["Clarity"] = 0.20,
                    ["Testability"] = 0.35,
                    ["Dependencies"] = 0.15,
                    ["Traceability"] = 0.10
                }
            ),
            ["prototype"] = new QualityThresholds(
                PassingScore: 65.0,
                WarningScore: 55.0,
                CategoryThresholds: new Dictionary<string, double>
                {
                    ["BusinessValue"] = 60.0,
                    ["Clarity"] = 60.0,
                    ["Testability"] = 65.0,
                    ["Dependencies"] = 50.0,
                    ["Traceability"] = 55.0
                },
                CategoryWeights: new Dictionary<string, double>
                {
                    ["BusinessValue"] = 0.15,
                    ["Clarity"] = 0.30,
                    ["Testability"] = 0.25,
                    ["Dependencies"] = 0.15,
                    ["Traceability"] = 0.15
                }
            )
        };
    }
}

public class TrendAnalysisService : ITrendAnalysisService
{
    private readonly List<QualityMetricRecord> _metricsStore;
    private readonly ILogger<TrendAnalysisService> _logger;

    public TrendAnalysisService(ILogger<TrendAnalysisService> logger)
    {
        _logger = logger;
        _metricsStore = new List<QualityMetricRecord>();
    }

    public Task<QualityTrend> GetQualityTrendAsync(string projectId, TimeSpan period)
    {
        var endDate = DateTime.UtcNow;
        var startDate = endDate - period;
        
        var projectMetrics = _metricsStore
            .Where(m => m.ProjectId == projectId && m.Timestamp >= startDate && m.Timestamp <= endDate)
            .OrderBy(m => m.Timestamp)
            .ToList();

        if (!projectMetrics.Any())
        {
            return Task.FromResult(new QualityTrend(
                ProjectId: projectId,
                Period: period,
                AverageScore: 0,
                TrendDirection: 0,
                DataPoints: new List<TrendDataPoint>()
            ));
        }

        var dataPoints = projectMetrics.Select(m => new TrendDataPoint(
            Timestamp: m.Timestamp,
            Score: m.OverallScore,
            CategoryScores: m.CategoryScores,
            AnalysisId: m.AnalysisId
        )).ToList();

        var averageScore = projectMetrics.Average(m => m.OverallScore);
        var trendDirection = CalculateTrendDirection(projectMetrics);

        var trend = new QualityTrend(
            ProjectId: projectId,
            Period: period,
            AverageScore: Math.Round(averageScore, 2),
            TrendDirection: trendDirection,
            DataPoints: dataPoints
        );

        _logger.LogDebug("Generated quality trend for project {ProjectId}: Average={Average}, Direction={Direction}", 
            projectId, averageScore, trendDirection);

        return Task.FromResult(trend);
    }

    public Task<List<TrendDataPoint>> GetHistoricalDataAsync(string projectId, DateTime startDate, DateTime endDate)
    {
        var data = _metricsStore
            .Where(m => m.ProjectId == projectId && m.Timestamp >= startDate && m.Timestamp <= endDate)
            .OrderBy(m => m.Timestamp)
            .Select(m => new TrendDataPoint(
                Timestamp: m.Timestamp,
                Score: m.OverallScore,
                CategoryScores: m.CategoryScores,
                AnalysisId: m.AnalysisId
            ))
            .ToList();

        return Task.FromResult(data);
    }

    public Task RecordQualityMetricAsync(string projectId, QualityMetricRecord record)
    {
        _metricsStore.Add(record);
        
        // Keep only last 1000 records per project to prevent memory issues
        var projectRecords = _metricsStore.Where(m => m.ProjectId == projectId).ToList();
        if (projectRecords.Count > 1000)
        {
            var oldestRecords = projectRecords.OrderBy(m => m.Timestamp).Take(projectRecords.Count - 1000);
            foreach (var oldRecord in oldestRecords)
            {
                _metricsStore.Remove(oldRecord);
            }
        }

        _logger.LogDebug("Recorded quality metric for project {ProjectId} with score {Score}", 
            projectId, record.OverallScore);

        return Task.CompletedTask;
    }

    private static double CalculateTrendDirection(List<QualityMetricRecord> metrics)
    {
        if (metrics.Count < 2) return 0;

        var firstHalf = metrics.Take(metrics.Count / 2);
        var secondHalf = metrics.Skip(metrics.Count / 2);

        var firstHalfAverage = firstHalf.Average(m => m.OverallScore);
        var secondHalfAverage = secondHalf.Average(m => m.OverallScore);

        return Math.Round(secondHalfAverage - firstHalfAverage, 2);
    }
}