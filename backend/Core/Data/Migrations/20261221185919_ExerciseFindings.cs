using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261221185919_ExerciseFindings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Feedback",
            table: "ContinuityExercises",
            type: "text",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ExerciseFindings",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ExerciseId = table.Column<int>(type: "integer", nullable: false),
                Text = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                Severity = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                FollowUp = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                LinkedType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                LinkedId = table.Column<int>(type: "integer", nullable: true),
                LinkedReference = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                AcceptanceReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                CreatedByDisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExerciseFindings", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExerciseFindings_ContinuityExercises_ExerciseId",
                    column: x => x.ExerciseId,
                    principalTable: "ContinuityExercises",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ExerciseFindings_ExerciseId",
            table: "ExerciseFindings",
            column: "ExerciseId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ExerciseFindings");

        migrationBuilder.DropColumn(
            name: "Feedback",
            table: "ContinuityExercises");
    }
}
