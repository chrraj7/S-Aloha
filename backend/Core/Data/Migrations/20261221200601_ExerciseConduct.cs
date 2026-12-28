using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261221200601_ExerciseConduct : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "AddedDuringOperation",
            table: "ExerciseSteps",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<int>(
            name: "Attempts",
            table: "ExerciseSteps",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<bool>(
            name: "BeforePrerequisites",
            table: "ExerciseSteps",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<DateTime>(
            name: "EndedAt",
            table: "ExerciseSteps",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "FinishedBy",
            table: "ExerciseSteps",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "StartedAt",
            table: "ExerciseSteps",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "EndedAt",
            table: "ContinuityExercises",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "StartedAt",
            table: "ContinuityExercises",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ExerciseLogEntries",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ExerciseId = table.Column<int>(type: "integer", nullable: false),
                At = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Text = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                Author = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                AuthorDisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Automatic = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExerciseLogEntries", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExerciseLogEntries_ContinuityExercises_ExerciseId",
                    column: x => x.ExerciseId,
                    principalTable: "ContinuityExercises",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ExerciseLogEntries_ExerciseId_At",
            table: "ExerciseLogEntries",
            columns: new[] { "ExerciseId", "At" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ExerciseLogEntries");

        migrationBuilder.DropColumn(
            name: "AddedDuringOperation",
            table: "ExerciseSteps");

        migrationBuilder.DropColumn(
            name: "Attempts",
            table: "ExerciseSteps");

        migrationBuilder.DropColumn(
            name: "BeforePrerequisites",
            table: "ExerciseSteps");

        migrationBuilder.DropColumn(
            name: "EndedAt",
            table: "ExerciseSteps");

        migrationBuilder.DropColumn(
            name: "FinishedBy",
            table: "ExerciseSteps");

        migrationBuilder.DropColumn(
            name: "StartedAt",
            table: "ExerciseSteps");

        migrationBuilder.DropColumn(
            name: "EndedAt",
            table: "ContinuityExercises");

        migrationBuilder.DropColumn(
            name: "StartedAt",
            table: "ContinuityExercises");
    }
}
