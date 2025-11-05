using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeliveryAutomationPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialSQLiteCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RequirementAnalysisResults",
                columns: table => new
                {
                    AnalysisId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    WorkflowId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    OverallQualityScore = table.Column<double>(type: "REAL", nullable: false),
                    CategoryScores_Completeness = table.Column<double>(type: "REAL", nullable: false),
                    CategoryScores_Clarity = table.Column<double>(type: "REAL", nullable: false),
                    CategoryScores_Testability = table.Column<double>(type: "REAL", nullable: false),
                    CategoryScores_Consistency = table.Column<double>(type: "REAL", nullable: false),
                    GapAnalysis = table.Column<string>(type: "TEXT", nullable: false),
                    Recommendations = table.Column<string>(type: "TEXT", nullable: false),
                    Issues = table.Column<string>(type: "TEXT", nullable: false),
                    DependencyAnalysis_Dependencies = table.Column<string>(type: "TEXT", nullable: false),
                    DependencyAnalysis_CircularDependencies = table.Column<string>(type: "TEXT", nullable: false),
                    DependencyAnalysis_MissingDependencies = table.Column<string>(type: "TEXT", nullable: false),
                    DependencyAnalysis_RiskScore = table.Column<int>(type: "INTEGER", nullable: false),
                    ProcessedContent_RawText = table.Column<string>(type: "TEXT", nullable: false),
                    ProcessedContent_RequirementSections = table.Column<string>(type: "TEXT", nullable: false),
                    ProcessedContent_Title = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    ProcessedContent_Description = table.Column<string>(type: "TEXT", nullable: false),
                    ProcessedContent_AcceptanceCriteria = table.Column<string>(type: "TEXT", nullable: false),
                    ProcessedContent_BusinessRules = table.Column<string>(type: "TEXT", nullable: false),
                    ProcessedContent_Version = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ProcessedContent_Metadata = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    ErrorMessage = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Metadata = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RequirementAnalysisResults", x => x.AnalysisId);
                });

            migrationBuilder.CreateTable(
                name: "RequirementAnalysisSessions",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    WorkflowId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    ProjectId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    RequirementIds = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    InitiatedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    StartedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Config_IncludeCompletenessCheck = table.Column<bool>(type: "INTEGER", nullable: false),
                    Config_IncludeClarityCheck = table.Column<bool>(type: "INTEGER", nullable: false),
                    Config_IncludeTestabilityCheck = table.Column<bool>(type: "INTEGER", nullable: false),
                    Config_IncludeConsistencyCheck = table.Column<bool>(type: "INTEGER", nullable: false),
                    Config_IncludeTraceabilityCheck = table.Column<bool>(type: "INTEGER", nullable: false),
                    Config_IncludeDependencyAnalysis = table.Column<bool>(type: "INTEGER", nullable: false),
                    Config_QualityThreshold = table.Column<double>(type: "REAL", nullable: false),
                    Config_AutoGenerateRecommendations = table.Column<bool>(type: "INTEGER", nullable: false),
                    Config_UpdateAzureDevOps = table.Column<bool>(type: "INTEGER", nullable: false),
                    Config_CustomSettings = table.Column<string>(type: "TEXT", nullable: false),
                    AnalysisIds = table.Column<string>(type: "TEXT", nullable: false),
                    Summary_TotalRequirementsAnalyzed = table.Column<int>(type: "INTEGER", nullable: true),
                    Summary_AverageQualityScore = table.Column<double>(type: "REAL", nullable: true),
                    Summary_TotalIssuesFound = table.Column<int>(type: "INTEGER", nullable: true),
                    Summary_CriticalIssuesCount = table.Column<int>(type: "INTEGER", nullable: true),
                    Summary_HighIssuesCount = table.Column<int>(type: "INTEGER", nullable: true),
                    Summary_MediumIssuesCount = table.Column<int>(type: "INTEGER", nullable: true),
                    Summary_LowIssuesCount = table.Column<int>(type: "INTEGER", nullable: true),
                    Summary_AnalysisDuration = table.Column<TimeSpan>(type: "TEXT", nullable: true),
                    Summary_IssueTypeCounts = table.Column<string>(type: "TEXT", nullable: true),
                    Summary_TopRecommendations = table.Column<string>(type: "TEXT", nullable: true),
                    ErrorMessage = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RequirementAnalysisSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Requirements",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    ProjectId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    Type = table.Column<string>(type: "TEXT", nullable: false),
                    Priority = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    Version = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    AzureDevOpsWorkItemId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    SourceDocumentId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Metadata = table.Column<string>(type: "TEXT", nullable: false),
                    QualityScore_Overall = table.Column<double>(type: "REAL", nullable: true),
                    QualityScore_Completeness = table.Column<double>(type: "REAL", nullable: true),
                    QualityScore_Clarity = table.Column<double>(type: "REAL", nullable: true),
                    QualityScore_Testability = table.Column<double>(type: "REAL", nullable: true),
                    QualityScore_Consistency = table.Column<double>(type: "REAL", nullable: true),
                    QualityScore_Traceability = table.Column<double>(type: "REAL", nullable: true),
                    QualityScore_AcceptanceReadiness = table.Column<double>(type: "REAL", nullable: true),
                    QualityScore_CalculatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    QualityScore_CustomMetrics = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Requirements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AcceptanceCriteria",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    Given = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    When = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    Then = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    Priority = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RequirementId = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcceptanceCriteria", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AcceptanceCriteria_Requirements_RequirementId",
                        column: x => x.RequirementId,
                        principalTable: "Requirements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BusinessRules",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    Type = table.Column<string>(type: "TEXT", nullable: false),
                    Condition = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    Action = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    Priority = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RequirementId = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BusinessRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BusinessRules_Requirements_RequirementId",
                        column: x => x.RequirementId,
                        principalTable: "Requirements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RequirementAnalysisHistory",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    RequirementId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    AnalysisId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    AnalyzedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    AnalyzedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    QualityScore = table.Column<double>(type: "REAL", nullable: false),
                    Metrics_OverallScore = table.Column<double>(type: "REAL", nullable: false),
                    Metrics_CompletenessScore = table.Column<double>(type: "REAL", nullable: false),
                    Metrics_ClarityScore = table.Column<double>(type: "REAL", nullable: false),
                    Metrics_TestabilityScore = table.Column<double>(type: "REAL", nullable: false),
                    Metrics_ConsistencyScore = table.Column<double>(type: "REAL", nullable: false),
                    Metrics_TraceabilityScore = table.Column<double>(type: "REAL", nullable: false),
                    Metrics_AcceptanceReadinessScore = table.Column<double>(type: "REAL", nullable: false),
                    Metrics_CalculatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Metrics_CustomMetrics = table.Column<string>(type: "TEXT", nullable: false),
                    Recommendations = table.Column<string>(type: "TEXT", nullable: false),
                    Version = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    AnalysisConfiguration = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RequirementAnalysisHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RequirementAnalysisHistory_Requirements_RequirementId",
                        column: x => x.RequirementId,
                        principalTable: "Requirements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RequirementDependencies",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    SourceRequirementId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    TargetRequirementId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Type = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RequirementId = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RequirementDependencies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RequirementDependencies_Requirements_RequirementId",
                        column: x => x.RequirementId,
                        principalTable: "Requirements",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RequirementDependencies_Requirements_SourceRequirementId",
                        column: x => x.SourceRequirementId,
                        principalTable: "Requirements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RequirementDependencies_Requirements_TargetRequirementId",
                        column: x => x.TargetRequirementId,
                        principalTable: "Requirements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QualityIssues",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Type = table.Column<string>(type: "TEXT", nullable: false),
                    Severity = table.Column<string>(type: "TEXT", nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    Location = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Recommendation = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    IsBlocking = table.Column<bool>(type: "INTEGER", nullable: false),
                    DetectedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RequirementAnalysisHistoryId = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QualityIssues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QualityIssues_RequirementAnalysisHistory_RequirementAnalysisHistoryId",
                        column: x => x.RequirementAnalysisHistoryId,
                        principalTable: "RequirementAnalysisHistory",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AcceptanceCriteria_RequirementId",
                table: "AcceptanceCriteria",
                column: "RequirementId");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessRules_RequirementId",
                table: "BusinessRules",
                column: "RequirementId");

            migrationBuilder.CreateIndex(
                name: "IX_QualityIssues_DetectedAt",
                table: "QualityIssues",
                column: "DetectedAt");

            migrationBuilder.CreateIndex(
                name: "IX_QualityIssues_IsBlocking",
                table: "QualityIssues",
                column: "IsBlocking");

            migrationBuilder.CreateIndex(
                name: "IX_QualityIssues_RequirementAnalysisHistoryId",
                table: "QualityIssues",
                column: "RequirementAnalysisHistoryId");

            migrationBuilder.CreateIndex(
                name: "IX_QualityIssues_Severity",
                table: "QualityIssues",
                column: "Severity");

            migrationBuilder.CreateIndex(
                name: "IX_QualityIssues_Type",
                table: "QualityIssues",
                column: "Type");

            migrationBuilder.CreateIndex(
                name: "IX_RequirementAnalysisHistory_AnalysisId",
                table: "RequirementAnalysisHistory",
                column: "AnalysisId");

            migrationBuilder.CreateIndex(
                name: "IX_RequirementAnalysisHistory_AnalyzedAt",
                table: "RequirementAnalysisHistory",
                column: "AnalyzedAt");

            migrationBuilder.CreateIndex(
                name: "IX_RequirementAnalysisHistory_RequirementId",
                table: "RequirementAnalysisHistory",
                column: "RequirementId");

            migrationBuilder.CreateIndex(
                name: "IX_RequirementAnalysisResults_OverallQualityScore",
                table: "RequirementAnalysisResults",
                column: "OverallQualityScore");

            migrationBuilder.CreateIndex(
                name: "IX_RequirementAnalysisResults_Status",
                table: "RequirementAnalysisResults",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_RequirementAnalysisResults_Timestamp",
                table: "RequirementAnalysisResults",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_RequirementAnalysisResults_WorkflowId",
                table: "RequirementAnalysisResults",
                column: "WorkflowId");

            migrationBuilder.CreateIndex(
                name: "IX_RequirementAnalysisSessions_InitiatedBy",
                table: "RequirementAnalysisSessions",
                column: "InitiatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_RequirementAnalysisSessions_ProjectId",
                table: "RequirementAnalysisSessions",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_RequirementAnalysisSessions_StartedAt",
                table: "RequirementAnalysisSessions",
                column: "StartedAt");

            migrationBuilder.CreateIndex(
                name: "IX_RequirementAnalysisSessions_Status",
                table: "RequirementAnalysisSessions",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_RequirementDependencies_RequirementId",
                table: "RequirementDependencies",
                column: "RequirementId");

            migrationBuilder.CreateIndex(
                name: "IX_RequirementDependencies_SourceRequirementId",
                table: "RequirementDependencies",
                column: "SourceRequirementId");

            migrationBuilder.CreateIndex(
                name: "IX_RequirementDependencies_SourceRequirementId_TargetRequirementId",
                table: "RequirementDependencies",
                columns: new[] { "SourceRequirementId", "TargetRequirementId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RequirementDependencies_TargetRequirementId",
                table: "RequirementDependencies",
                column: "TargetRequirementId");

            migrationBuilder.CreateIndex(
                name: "IX_Requirements_AzureDevOpsWorkItemId",
                table: "Requirements",
                column: "AzureDevOpsWorkItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Requirements_CreatedAt",
                table: "Requirements",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Requirements_ProjectId",
                table: "Requirements",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_Requirements_Status",
                table: "Requirements",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Requirements_Type",
                table: "Requirements",
                column: "Type");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AcceptanceCriteria");

            migrationBuilder.DropTable(
                name: "BusinessRules");

            migrationBuilder.DropTable(
                name: "QualityIssues");

            migrationBuilder.DropTable(
                name: "RequirementAnalysisResults");

            migrationBuilder.DropTable(
                name: "RequirementAnalysisSessions");

            migrationBuilder.DropTable(
                name: "RequirementDependencies");

            migrationBuilder.DropTable(
                name: "RequirementAnalysisHistory");

            migrationBuilder.DropTable(
                name: "Requirements");
        }
    }
}
