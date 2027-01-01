using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class RegisterIndexes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_Services_CreatedAt",
            table: "Services",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Services_PerimeterId_CreatedAt",
            table: "Services",
            columns: new[] { "PerimeterId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ServiceRequests_CreatedAt",
            table: "ServiceRequests",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_ServiceRequests_PerimeterId_CreatedAt",
            table: "ServiceRequests",
            columns: new[] { "PerimeterId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_RegulatoryNotifications_CreatedAt",
            table: "RegulatoryNotifications",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_RegulatoryNotifications_PerimeterId_CreatedAt",
            table: "RegulatoryNotifications",
            columns: new[] { "PerimeterId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Projects_CreatedAt",
            table: "Projects",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Projects_PerimeterId_CreatedAt",
            table: "Projects",
            columns: new[] { "PerimeterId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Problems_CreatedAt",
            table: "Problems",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Problems_PerimeterId_CreatedAt",
            table: "Problems",
            columns: new[] { "PerimeterId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_KnowledgeArticles_CreatedAt",
            table: "KnowledgeArticles",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_KnowledgeArticles_PerimeterId_CreatedAt",
            table: "KnowledgeArticles",
            columns: new[] { "PerimeterId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Incidents_CreatedAt",
            table: "Incidents",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Incidents_PerimeterId_CreatedAt",
            table: "Incidents",
            columns: new[] { "PerimeterId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Improvements_CreatedAt",
            table: "Improvements",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Improvements_PerimeterId_CreatedAt",
            table: "Improvements",
            columns: new[] { "PerimeterId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ContinuityExercises_CreatedAt",
            table: "ContinuityExercises",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_ContinuityExercises_PerimeterId_CreatedAt",
            table: "ContinuityExercises",
            columns: new[] { "PerimeterId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ConfigurationItems_CreatedAt",
            table: "ConfigurationItems",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_ConfigurationItems_PerimeterId_CreatedAt",
            table: "ConfigurationItems",
            columns: new[] { "PerimeterId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Changes_CreatedAt",
            table: "Changes",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Changes_PerimeterId_CreatedAt",
            table: "Changes",
            columns: new[] { "PerimeterId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Assessments_CreatedAt",
            table: "Assessments",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Assessments_PerimeterId_CreatedAt",
            table: "Assessments",
            columns: new[] { "PerimeterId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Agreements_CreatedAt",
            table: "Agreements",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Agreements_PerimeterId_CreatedAt",
            table: "Agreements",
            columns: new[] { "PerimeterId", "CreatedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Services_CreatedAt",
            table: "Services");

        migrationBuilder.DropIndex(
            name: "IX_Services_PerimeterId_CreatedAt",
            table: "Services");

        migrationBuilder.DropIndex(
            name: "IX_ServiceRequests_CreatedAt",
            table: "ServiceRequests");

        migrationBuilder.DropIndex(
            name: "IX_ServiceRequests_PerimeterId_CreatedAt",
            table: "ServiceRequests");

        migrationBuilder.DropIndex(
            name: "IX_RegulatoryNotifications_CreatedAt",
            table: "RegulatoryNotifications");

        migrationBuilder.DropIndex(
            name: "IX_RegulatoryNotifications_PerimeterId_CreatedAt",
            table: "RegulatoryNotifications");

        migrationBuilder.DropIndex(
            name: "IX_Projects_CreatedAt",
            table: "Projects");

        migrationBuilder.DropIndex(
            name: "IX_Projects_PerimeterId_CreatedAt",
            table: "Projects");

        migrationBuilder.DropIndex(
            name: "IX_Problems_CreatedAt",
            table: "Problems");

        migrationBuilder.DropIndex(
            name: "IX_Problems_PerimeterId_CreatedAt",
            table: "Problems");

        migrationBuilder.DropIndex(
            name: "IX_KnowledgeArticles_CreatedAt",
            table: "KnowledgeArticles");

        migrationBuilder.DropIndex(
            name: "IX_KnowledgeArticles_PerimeterId_CreatedAt",
            table: "KnowledgeArticles");

        migrationBuilder.DropIndex(
            name: "IX_Incidents_CreatedAt",
            table: "Incidents");

        migrationBuilder.DropIndex(
            name: "IX_Incidents_PerimeterId_CreatedAt",
            table: "Incidents");

        migrationBuilder.DropIndex(
            name: "IX_Improvements_CreatedAt",
            table: "Improvements");

        migrationBuilder.DropIndex(
            name: "IX_Improvements_PerimeterId_CreatedAt",
            table: "Improvements");

        migrationBuilder.DropIndex(
            name: "IX_ContinuityExercises_CreatedAt",
            table: "ContinuityExercises");

        migrationBuilder.DropIndex(
            name: "IX_ContinuityExercises_PerimeterId_CreatedAt",
            table: "ContinuityExercises");

        migrationBuilder.DropIndex(
            name: "IX_ConfigurationItems_CreatedAt",
            table: "ConfigurationItems");

        migrationBuilder.DropIndex(
            name: "IX_ConfigurationItems_PerimeterId_CreatedAt",
            table: "ConfigurationItems");

        migrationBuilder.DropIndex(
            name: "IX_Changes_CreatedAt",
            table: "Changes");

        migrationBuilder.DropIndex(
            name: "IX_Changes_PerimeterId_CreatedAt",
            table: "Changes");

        migrationBuilder.DropIndex(
            name: "IX_Assessments_CreatedAt",
            table: "Assessments");

        migrationBuilder.DropIndex(
            name: "IX_Assessments_PerimeterId_CreatedAt",
            table: "Assessments");

        migrationBuilder.DropIndex(
            name: "IX_Agreements_CreatedAt",
            table: "Agreements");

        migrationBuilder.DropIndex(
            name: "IX_Agreements_PerimeterId_CreatedAt",
            table: "Agreements");
    }
}
