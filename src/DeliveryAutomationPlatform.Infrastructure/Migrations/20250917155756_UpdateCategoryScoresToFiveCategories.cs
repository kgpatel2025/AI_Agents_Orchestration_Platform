using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeliveryAutomationPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateCategoryScoresToFiveCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CategoryScores_Consistency",
                table: "RequirementAnalysisResults",
                newName: "CategoryScores_Traceability");

            migrationBuilder.RenameColumn(
                name: "CategoryScores_Completeness",
                table: "RequirementAnalysisResults",
                newName: "CategoryScores_Dependencies");

            migrationBuilder.AddColumn<double>(
                name: "CategoryScores_BusinessValue",
                table: "RequirementAnalysisResults",
                type: "REAL",
                nullable: false,
                defaultValue: 0.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CategoryScores_BusinessValue",
                table: "RequirementAnalysisResults");

            migrationBuilder.RenameColumn(
                name: "CategoryScores_Traceability",
                table: "RequirementAnalysisResults",
                newName: "CategoryScores_Consistency");

            migrationBuilder.RenameColumn(
                name: "CategoryScores_Dependencies",
                table: "RequirementAnalysisResults",
                newName: "CategoryScores_Completeness");
        }
    }
}
