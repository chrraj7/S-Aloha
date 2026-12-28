using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261221202438_ExerciseActivation : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "IncidentId",
            table: "ContinuityExercises",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_ContinuityExercises_IncidentId",
            table: "ContinuityExercises",
            column: "IncidentId");

        migrationBuilder.AddForeignKey(
            name: "FK_ContinuityExercises_Incidents_IncidentId",
            table: "ContinuityExercises",
            column: "IncidentId",
            principalTable: "Incidents",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ContinuityExercises_Incidents_IncidentId",
            table: "ContinuityExercises");

        migrationBuilder.DropIndex(
            name: "IX_ContinuityExercises_IncidentId",
            table: "ContinuityExercises");

        migrationBuilder.DropColumn(
            name: "IncidentId",
            table: "ContinuityExercises");
    }
}
