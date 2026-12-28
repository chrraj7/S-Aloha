using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261221183931_ExerciseSteps : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ExerciseSteps",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ExerciseId = table.Column<int>(type: "integer", nullable: false),
                ConfigurationItemId = table.Column<int>(type: "integer", nullable: true),
                CiPerimeterId = table.Column<int>(type: "integer", nullable: true),
                Title = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                Wave = table.Column<int>(type: "integer", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false),
                InCycle = table.Column<bool>(type: "boolean", nullable: false),
                PlannedHours = table.Column<decimal>(type: "numeric(7,1)", precision: 7, scale: 1, nullable: true),
                ProcedureArticleId = table.Column<int>(type: "integer", nullable: true),
                ProcedureTitle = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                RecoverySite = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                AssigneeId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                AssigneeDisplayName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                ExclusionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                ServiceIds = table.Column<int[]>(type: "integer[]", nullable: false),
                Prerequisites = table.Column<int[]>(type: "integer[]", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExerciseSteps", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExerciseSteps_ConfigurationItems_ConfigurationItemId",
                    column: x => x.ConfigurationItemId,
                    principalTable: "ConfigurationItems",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_ExerciseSteps_ContinuityExercises_ExerciseId",
                    column: x => x.ExerciseId,
                    principalTable: "ContinuityExercises",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ExerciseSteps_ConfigurationItemId",
            table: "ExerciseSteps",
            column: "ConfigurationItemId");

        migrationBuilder.CreateIndex(
            name: "IX_ExerciseSteps_ExerciseId_Wave_Position",
            table: "ExerciseSteps",
            columns: new[] { "ExerciseId", "Wave", "Position" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ExerciseSteps");
    }
}
