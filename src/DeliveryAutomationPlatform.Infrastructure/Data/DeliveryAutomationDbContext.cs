using Microsoft.EntityFrameworkCore;
using DeliveryAutomationPlatform.Core.Models.Requirements;
using DeliveryAutomationPlatform.Core.Models.AzureDevOps;

namespace DeliveryAutomationPlatform.Infrastructure.Data;

/// <summary>
/// Entity Framework DbContext for the Delivery Automation Platform
/// Implements complete data model for Requirements Quality Analyzer
/// </summary>
public class DeliveryAutomationDbContext : DbContext
{
    public DeliveryAutomationDbContext(DbContextOptions<DeliveryAutomationDbContext> options)
        : base(options)
    {
    }

    // DbSets for all entities
    public DbSet<Requirement> Requirements { get; set; } = null!;
    public DbSet<AcceptanceCriterion> AcceptanceCriteria { get; set; } = null!;
    public DbSet<BusinessRule> BusinessRules { get; set; } = null!;
    public DbSet<RequirementDependency> RequirementDependencies { get; set; } = null!;
    public DbSet<RequirementAnalysisHistory> RequirementAnalysisHistory { get; set; } = null!;
    public DbSet<RequirementAnalysisSession> RequirementAnalysisSessions { get; set; } = null!;
    public DbSet<RequirementAnalysisResult> RequirementAnalysisResults { get; set; } = null!;
    public DbSet<QualityIssue> QualityIssues { get; set; } = null!;

    // Azure DevOps entities
    public DbSet<AzureDevOpsProject> AzureDevOpsProjects { get; set; } = null!;
    public DbSet<AzureDevOpsWorkItem> AzureDevOpsWorkItems { get; set; } = null!;
    public DbSet<AzureDevOpsSyncMetadata> AzureDevOpsSyncMetadata { get; set; } = null!;
    public DbSet<AzureDevOpsSyncSession> AzureDevOpsSyncSessions { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Requirement entity
        modelBuilder.Entity<Requirement>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Id).HasMaxLength(50);
            entity.Property(r => r.ProjectId).HasMaxLength(50).IsRequired();
            entity.Property(r => r.Title).HasMaxLength(500).IsRequired();
            entity.Property(r => r.Description).IsRequired();
            entity.Property(r => r.Version).HasMaxLength(20);
            entity.Property(r => r.AzureDevOpsWorkItemId).HasMaxLength(50);
            entity.Property(r => r.SourceDocumentId).HasMaxLength(50);
            entity.Property(r => r.CreatedBy).HasMaxLength(100);
            
            // Convert enums to strings for better readability
            entity.Property(r => r.Type).HasConversion<string>();
            entity.Property(r => r.Priority).HasConversion<string>();
            entity.Property(r => r.Status).HasConversion<string>();
            
            // Configure JSON column for metadata
            entity.Property(r => r.Metadata)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                .Metadata.SetValueComparer(ValueComparers.StringObjectDictionaryComparer);
            
            // Configure owned type for quality metrics
            entity.OwnsOne(r => r.LatestQualityMetrics, qm =>
            {
                qm.Property(m => m.OverallScore).HasColumnName("QualityScore_Overall");
                qm.Property(m => m.BusinessValueScore).HasColumnName("QualityScore_BusinessValue");
                qm.Property(m => m.ClarityScore).HasColumnName("QualityScore_Clarity");
                qm.Property(m => m.TestabilityScore).HasColumnName("QualityScore_Testability");
                qm.Property(m => m.DependenciesScore).HasColumnName("QualityScore_Dependencies");
                qm.Property(m => m.TraceabilityScore).HasColumnName("QualityScore_Traceability");
                qm.Property(m => m.AcceptanceReadinessScore).HasColumnName("QualityScore_AcceptanceReadiness");
                qm.Property(m => m.CalculatedAt).HasColumnName("QualityScore_CalculatedAt");
                qm.Property(m => m.CustomMetrics)
                    .HasColumnName("QualityScore_CustomMetrics")
                    .HasConversion(
                        v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                        v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, double>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                    .Metadata.SetValueComparer(ValueComparers.StringDoubleComparer);
            });
            
            // Configure indexes
            entity.HasIndex(r => r.ProjectId);
            entity.HasIndex(r => r.Status);
            entity.HasIndex(r => r.Type);
            entity.HasIndex(r => r.AzureDevOpsWorkItemId);
            entity.HasIndex(r => r.CreatedAt);
        });

        // Configure AcceptanceCriterion entity
        modelBuilder.Entity<AcceptanceCriterion>(entity =>
        {
            entity.HasKey(ac => ac.Id);
            entity.Property(ac => ac.Id).HasMaxLength(50);
            entity.Property(ac => ac.Title).HasMaxLength(200);
            entity.Property(ac => ac.Description).HasMaxLength(1000);
            entity.Property(ac => ac.Given).HasMaxLength(1000);
            entity.Property(ac => ac.When).HasMaxLength(1000);
            entity.Property(ac => ac.Then).HasMaxLength(1000);
            entity.Property(ac => ac.Status).HasConversion<string>();
            
            // This will be configured as a collection navigation in Requirement
        });

        // Configure BusinessRule entity
        modelBuilder.Entity<BusinessRule>(entity =>
        {
            entity.HasKey(br => br.Id);
            entity.Property(br => br.Id).HasMaxLength(50);
            entity.Property(br => br.Name).HasMaxLength(200).IsRequired();
            entity.Property(br => br.Description).HasMaxLength(2000);
            entity.Property(br => br.Condition).HasMaxLength(1000);
            entity.Property(br => br.Action).HasMaxLength(1000);
            entity.Property(br => br.Type).HasConversion<string>();
            entity.Property(br => br.Priority).HasConversion<string>();
        });

        // Configure RequirementDependency entity
        modelBuilder.Entity<RequirementDependency>(entity =>
        {
            entity.HasKey(rd => rd.Id);
            entity.Property(rd => rd.Id).HasMaxLength(50);
            entity.Property(rd => rd.SourceRequirementId).HasMaxLength(50).IsRequired();
            entity.Property(rd => rd.TargetRequirementId).HasMaxLength(50).IsRequired();
            entity.Property(rd => rd.Description).HasMaxLength(1000);
            entity.Property(rd => rd.Type).HasConversion<string>();
            entity.Property(rd => rd.Status).HasConversion<string>();
            
            // Configure foreign key relationships
            entity.HasOne<Requirement>()
                .WithMany()
                .HasForeignKey(rd => rd.SourceRequirementId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne<Requirement>()
                .WithMany()
                .HasForeignKey(rd => rd.TargetRequirementId)
                .OnDelete(DeleteBehavior.Restrict);
            
            // Configure indexes
            entity.HasIndex(rd => rd.SourceRequirementId);
            entity.HasIndex(rd => rd.TargetRequirementId);
            entity.HasIndex(rd => new { rd.SourceRequirementId, rd.TargetRequirementId }).IsUnique();
        });

        // Configure RequirementAnalysisHistory entity
        modelBuilder.Entity<RequirementAnalysisHistory>(entity =>
        {
            entity.HasKey(rah => rah.Id);
            entity.Property(rah => rah.Id).HasMaxLength(50);
            entity.Property(rah => rah.RequirementId).HasMaxLength(50).IsRequired();
            entity.Property(rah => rah.AnalysisId).HasMaxLength(50).IsRequired();
            entity.Property(rah => rah.AnalyzedBy).HasMaxLength(100);
            entity.Property(rah => rah.Version).HasMaxLength(20);
            
            // Configure owned type for metrics
            entity.OwnsOne(rah => rah.Metrics, m =>
            {
                m.Property(x => x.OverallScore).HasColumnName("Metrics_OverallScore");
                m.Property(x => x.BusinessValueScore).HasColumnName("Metrics_BusinessValueScore");
                m.Property(x => x.ClarityScore).HasColumnName("Metrics_ClarityScore");
                m.Property(x => x.TestabilityScore).HasColumnName("Metrics_TestabilityScore");
                m.Property(x => x.DependenciesScore).HasColumnName("Metrics_DependenciesScore");
                m.Property(x => x.TraceabilityScore).HasColumnName("Metrics_TraceabilityScore");
                m.Property(x => x.AcceptanceReadinessScore).HasColumnName("Metrics_AcceptanceReadinessScore");
                m.Property(x => x.CalculatedAt).HasColumnName("Metrics_CalculatedAt");
                m.Property(x => x.CustomMetrics)
                    .HasColumnName("Metrics_CustomMetrics")
                    .HasConversion(
                        v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                        v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, double>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                    .Metadata.SetValueComparer(ValueComparers.StringDoubleComparer);
            });
            
            // Configure JSON columns
            entity.Property(rah => rah.Recommendations)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                .Metadata.SetValueComparer(ValueComparers.StringListComparer);
            
            entity.Property(rah => rah.AnalysisConfiguration)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                .Metadata.SetValueComparer(ValueComparers.StringObjectDictionaryComparer);
            
            // Configure foreign key
            entity.HasOne<Requirement>()
                .WithMany(r => r.AnalysisHistory)
                .HasForeignKey(rah => rah.RequirementId)
                .OnDelete(DeleteBehavior.Cascade);
            
            // Configure indexes
            entity.HasIndex(rah => rah.RequirementId);
            entity.HasIndex(rah => rah.AnalysisId);
            entity.HasIndex(rah => rah.AnalyzedAt);
        });

        // Configure RequirementAnalysisSession entity
        modelBuilder.Entity<RequirementAnalysisSession>(entity =>
        {
            entity.HasKey(ras => ras.Id);
            entity.Property(ras => ras.Id).HasMaxLength(50);
            entity.Property(ras => ras.WorkflowId).HasMaxLength(50);
            entity.Property(ras => ras.ProjectId).HasMaxLength(50).IsRequired();
            entity.Property(ras => ras.InitiatedBy).HasMaxLength(100);
            entity.Property(ras => ras.Status).HasConversion<string>();
            entity.Property(ras => ras.ErrorMessage).HasMaxLength(2000);
            
            // Configure JSON columns for collections
            entity.Property(ras => ras.RequirementIds)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                .Metadata.SetValueComparer(ValueComparers.StringListComparer);
            
            entity.Property(ras => ras.AnalysisIds)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                .Metadata.SetValueComparer(ValueComparers.StringListComparer);
            
            // Configure owned types
            entity.OwnsOne(ras => ras.Configuration, c =>
            {
                c.Property(x => x.IncludeCompletenessCheck).HasColumnName("Config_IncludeCompletenessCheck");
                c.Property(x => x.IncludeClarityCheck).HasColumnName("Config_IncludeClarityCheck");
                c.Property(x => x.IncludeTestabilityCheck).HasColumnName("Config_IncludeTestabilityCheck");
                c.Property(x => x.IncludeConsistencyCheck).HasColumnName("Config_IncludeConsistencyCheck");
                c.Property(x => x.IncludeTraceabilityCheck).HasColumnName("Config_IncludeTraceabilityCheck");
                c.Property(x => x.IncludeDependencyAnalysis).HasColumnName("Config_IncludeDependencyAnalysis");
                c.Property(x => x.QualityThreshold).HasColumnName("Config_QualityThreshold");
                c.Property(x => x.AutoGenerateRecommendations).HasColumnName("Config_AutoGenerateRecommendations");
                c.Property(x => x.UpdateAzureDevOps).HasColumnName("Config_UpdateAzureDevOps");
                c.Property(x => x.CustomSettings)
                    .HasColumnName("Config_CustomSettings")
                    .HasConversion(
                        v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                        v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                    .Metadata.SetValueComparer(ValueComparers.StringObjectDictionaryComparer);
            });
            
            entity.OwnsOne(ras => ras.Summary, s =>
            {
                s.Property(x => x.TotalRequirementsAnalyzed).HasColumnName("Summary_TotalRequirementsAnalyzed");
                s.Property(x => x.AverageQualityScore).HasColumnName("Summary_AverageQualityScore");
                s.Property(x => x.TotalIssuesFound).HasColumnName("Summary_TotalIssuesFound");
                s.Property(x => x.CriticalIssuesCount).HasColumnName("Summary_CriticalIssuesCount");
                s.Property(x => x.HighIssuesCount).HasColumnName("Summary_HighIssuesCount");
                s.Property(x => x.MediumIssuesCount).HasColumnName("Summary_MediumIssuesCount");
                s.Property(x => x.LowIssuesCount).HasColumnName("Summary_LowIssuesCount");
                s.Property(x => x.AnalysisDuration).HasColumnName("Summary_AnalysisDuration");
                s.Property(x => x.IssueTypeCounts)
                    .HasColumnName("Summary_IssueTypeCounts")
                    .HasConversion(
                        v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                        v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<QualityIssueType, int>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                    .Metadata.SetValueComparer(ValueComparers.QualityIssueTypeDictionaryComparer);
                s.Property(x => x.TopRecommendations)
                    .HasColumnName("Summary_TopRecommendations")
                    .HasConversion(
                        v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                        v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                    .Metadata.SetValueComparer(ValueComparers.StringListComparer);
            });
            
            // Configure indexes
            entity.HasIndex(ras => ras.ProjectId);
            entity.HasIndex(ras => ras.Status);
            entity.HasIndex(ras => ras.StartedAt);
            entity.HasIndex(ras => ras.InitiatedBy);
        });

        // Configure RequirementAnalysisResult entity
        modelBuilder.Entity<RequirementAnalysisResult>(entity =>
        {
            entity.HasKey(rar => rar.AnalysisId);
            entity.Property(rar => rar.AnalysisId).HasMaxLength(50);
            entity.Property(rar => rar.WorkflowId).HasMaxLength(50);
            entity.Property(rar => rar.Status).HasConversion<string>();
            entity.Property(rar => rar.ErrorMessage).HasMaxLength(2000);
            
            // Configure owned type for category scores - updated to 5 categories per specification
            entity.OwnsOne(rar => rar.CategoryScores, cs =>
            {
                cs.Property(x => x.BusinessValue).HasColumnName("CategoryScores_BusinessValue");
                cs.Property(x => x.Clarity).HasColumnName("CategoryScores_Clarity");
                cs.Property(x => x.Testability).HasColumnName("CategoryScores_Testability");
                cs.Property(x => x.Dependencies).HasColumnName("CategoryScores_Dependencies");
                cs.Property(x => x.Traceability).HasColumnName("CategoryScores_Traceability");
            });
            
            // Configure owned type for dependency analysis
            entity.OwnsOne(rar => rar.DependencyAnalysis, da =>
            {
                da.Property(x => x.DependencyRiskScore).HasColumnName("DependencyAnalysis_RiskScore");
                da.Property(x => x.Dependencies)
                    .HasColumnName("DependencyAnalysis_Dependencies")
                    .HasConversion(
                        v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                        v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                    .Metadata.SetValueComparer(ValueComparers.StringListComparer);
                da.Property(x => x.CircularDependencies)
                    .HasColumnName("DependencyAnalysis_CircularDependencies")
                    .HasConversion(
                        v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                        v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                    .Metadata.SetValueComparer(ValueComparers.StringListComparer);
                da.Property(x => x.MissingDependencies)
                    .HasColumnName("DependencyAnalysis_MissingDependencies")
                    .HasConversion(
                        v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                        v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                    .Metadata.SetValueComparer(ValueComparers.StringListComparer);
            });
            
            // Configure owned type for processed content
            entity.OwnsOne(rar => rar.ProcessedContent, pc =>
            {
                pc.Property(x => x.RawText).HasColumnName("ProcessedContent_RawText");
                pc.Property(x => x.Title).HasColumnName("ProcessedContent_Title").HasMaxLength(500);
                pc.Property(x => x.Description).HasColumnName("ProcessedContent_Description");
                pc.Property(x => x.AcceptanceCriteria).HasColumnName("ProcessedContent_AcceptanceCriteria");
                pc.Property(x => x.Version).HasColumnName("ProcessedContent_Version").HasMaxLength(20);
                pc.Property(x => x.RequirementSections)
                    .HasColumnName("ProcessedContent_RequirementSections")
                    .HasConversion(
                        v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                        v => System.Text.Json.JsonSerializer.Deserialize<List<RequirementSection>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                    .Metadata.SetValueComparer(ValueComparers.RequirementSectionListComparer);
                pc.Property(x => x.BusinessRules)
                    .HasColumnName("ProcessedContent_BusinessRules")
                    .HasConversion(
                        v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                        v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                    .Metadata.SetValueComparer(ValueComparers.StringListComparer);
                pc.Property(x => x.Metadata)
                    .HasColumnName("ProcessedContent_Metadata")
                    .HasConversion(
                        v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                        v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                    .Metadata.SetValueComparer(ValueComparers.StringObjectDictionaryComparer);
            });
            
            // Configure JSON columns
            entity.Property(rar => rar.GapAnalysis)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                .Metadata.SetValueComparer(ValueComparers.StringListComparer);
            
            entity.Property(rar => rar.Recommendations)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                .Metadata.SetValueComparer(ValueComparers.StringListComparer);
            
            entity.Property(rar => rar.Issues)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                .Metadata.SetValueComparer(ValueComparers.StringListComparer);
            
            entity.Property(rar => rar.Metadata)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                .Metadata.SetValueComparer(ValueComparers.StringObjectDictionaryComparer);
            
            // Configure indexes
            entity.HasIndex(rar => rar.WorkflowId);
            entity.HasIndex(rar => rar.Status);
            entity.HasIndex(rar => rar.Timestamp);
            entity.HasIndex(rar => rar.OverallQualityScore);
        });

        // Configure QualityIssue entity
        modelBuilder.Entity<QualityIssue>(entity =>
        {
            entity.HasKey(qi => qi.Id);
            entity.Property(qi => qi.Id).HasMaxLength(50);
            entity.Property(qi => qi.Title).HasMaxLength(200).IsRequired();
            entity.Property(qi => qi.Description).HasMaxLength(2000);
            entity.Property(qi => qi.Location).HasMaxLength(500);
            entity.Property(qi => qi.Recommendation).HasMaxLength(1000);
            entity.Property(qi => qi.Type).HasConversion<string>();
            entity.Property(qi => qi.Severity).HasConversion<string>();
            
            // Configure indexes
            entity.HasIndex(qi => qi.Type);
            entity.HasIndex(qi => qi.Severity);
            entity.HasIndex(qi => qi.DetectedAt);
            entity.HasIndex(qi => qi.IsBlocking);
        });

        // Configure many-to-many relationships
        modelBuilder.Entity<Requirement>()
            .HasMany(r => r.AcceptanceCriteria)
            .WithOne()
            .HasForeignKey("RequirementId")
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Requirement>()
            .HasMany(r => r.BusinessRules)
            .WithOne()
            .HasForeignKey("RequirementId")
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RequirementAnalysisHistory>()
            .HasMany(rah => rah.IssuesFound)
            .WithOne()
            .HasForeignKey("RequirementAnalysisHistoryId")
            .OnDelete(DeleteBehavior.Cascade);

        // Configure Azure DevOps entities
        ConfigureAzureDevOpsEntities(modelBuilder);
    }

    private static void ConfigureAzureDevOpsEntities(ModelBuilder modelBuilder)
    {
        // Configure AzureDevOpsProject entity
        modelBuilder.Entity<AzureDevOpsProject>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Id).HasMaxLength(50);
            entity.Property(p => p.Name).HasMaxLength(200).IsRequired();
            entity.Property(p => p.Description).HasMaxLength(2000);
            entity.Property(p => p.Url).HasMaxLength(500);
            entity.Property(p => p.State).HasMaxLength(50);
            entity.Property(p => p.Visibility).HasMaxLength(50);
            
            entity.HasIndex(p => p.Name);
            entity.HasIndex(p => p.State);
            entity.HasIndex(p => p.SyncedAt);
        });

        // Configure AzureDevOpsWorkItem entity
        modelBuilder.Entity<AzureDevOpsWorkItem>(entity =>
        {
            entity.HasKey(wi => wi.Id);
            entity.Property(wi => wi.ProjectId).HasMaxLength(50).IsRequired();
            entity.Property(wi => wi.Title).HasMaxLength(500).IsRequired();
            entity.Property(wi => wi.WorkItemType).HasMaxLength(100);
            entity.Property(wi => wi.State).HasMaxLength(100);
            entity.Property(wi => wi.AssignedTo).HasMaxLength(200);
            entity.Property(wi => wi.Description);
            entity.Property(wi => wi.AcceptanceCriteria);
            entity.Property(wi => wi.CreatedBy).HasMaxLength(200);
            entity.Property(wi => wi.ChangedBy).HasMaxLength(200);
            entity.Property(wi => wi.Url).HasMaxLength(500);
            entity.Property(wi => wi.Tags).HasMaxLength(1000);
            entity.Property(wi => wi.Priority).HasMaxLength(50);
            entity.Property(wi => wi.Severity).HasMaxLength(50);
            entity.Property(wi => wi.AreaPath).HasMaxLength(500);
            entity.Property(wi => wi.IterationPath).HasMaxLength(500);
            
            // Configure JSON column for additional fields
            entity.Property(wi => wi.AdditionalFields)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                .Metadata.SetValueComparer(ValueComparers.StringObjectDictionaryComparer);
            
            // Configure relationship
            entity.HasOne(wi => wi.Project)
                .WithMany(p => p.WorkItems)
                .HasForeignKey(wi => wi.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasIndex(wi => wi.ProjectId);
            entity.HasIndex(wi => wi.WorkItemType);
            entity.HasIndex(wi => wi.State);
            entity.HasIndex(wi => wi.AssignedTo);
            entity.HasIndex(wi => wi.ChangedDate);
            entity.HasIndex(wi => wi.SyncedAt);
            entity.HasIndex(wi => wi.IsDeleted);
        });

        // Configure AzureDevOpsSyncMetadata entity
        modelBuilder.Entity<AzureDevOpsSyncMetadata>(entity =>
        {
            entity.HasKey(sm => sm.Id);
            entity.Property(sm => sm.Id).HasMaxLength(50);
            entity.Property(sm => sm.EntityType).HasMaxLength(50).IsRequired();
            entity.Property(sm => sm.EntityId).HasMaxLength(50).IsRequired();
            entity.Property(sm => sm.SyncStatus).HasMaxLength(50);
            entity.Property(sm => sm.ErrorMessage).HasMaxLength(2000);
            
            entity.Property(sm => sm.SyncConfiguration)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                .Metadata.SetValueComparer(ValueComparers.StringObjectDictionaryComparer);
            
            entity.HasIndex(sm => new { sm.EntityType, sm.EntityId }).IsUnique();
            entity.HasIndex(sm => sm.LastSyncTime);
            entity.HasIndex(sm => sm.SyncStatus);
        });

        // Configure AzureDevOpsSyncSession entity
        modelBuilder.Entity<AzureDevOpsSyncSession>(entity =>
        {
            entity.HasKey(ss => ss.Id);
            entity.Property(ss => ss.Id).HasMaxLength(50);
            entity.Property(ss => ss.SyncType).HasMaxLength(50).IsRequired();
            entity.Property(ss => ss.Status).HasMaxLength(50);
            entity.Property(ss => ss.ErrorMessage).HasMaxLength(2000);
            
            entity.Property(ss => ss.Configuration)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                .Metadata.SetValueComparer(ValueComparers.StringObjectDictionaryComparer);
            
            entity.Property(ss => ss.ProcessingLog)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new())
                .Metadata.SetValueComparer(ValueComparers.StringListComparer);
            
            entity.HasIndex(ss => ss.StartTime);
            entity.HasIndex(ss => ss.SyncType);
            entity.HasIndex(ss => ss.Status);
        });
    }
}