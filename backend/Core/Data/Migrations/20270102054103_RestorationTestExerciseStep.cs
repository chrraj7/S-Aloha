using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class RestorationTestExerciseStep : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "ExerciseStepId",
            table: "RestorationTests",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_RestorationTests_ExerciseStepId",
            table: "RestorationTests",
            column: "ExerciseStepId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_RestorationTests_ExerciseStepId",
            table: "RestorationTests");

        migrationBuilder.DropColumn(
            name: "ExerciseStepId",
            table: "RestorationTests");
    }
}
