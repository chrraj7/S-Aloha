using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261221210205_ContinuitySettings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "DurationReview",
            table: "ExerciseSteps",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "DurationReviewedBy",
            table: "ExerciseSteps",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "MeasuredHours",
            table: "ExerciseSteps",
            type: "numeric(7,1)",
            precision: 7,
            scale: 1,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "EstimateIncomplete",
            table: "ExerciseServices",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<decimal>(
            name: "EstimatedHours",
            table: "ExerciseServices",
            type: "numeric(9,1)",
            precision: 9,
            scale: 1,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ContinuitySettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                DurationGapPercent = table.Column<int>(type: "integer", nullable: false),
                OfflineKitDays = table.Column<int>(type: "integer", nullable: false),
                FeedbackDays = table.Column<int>(type: "integer", nullable: false),
                ProofCriticality = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                FourEyes = table.Column<bool>(type: "boolean", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ContinuitySettings", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ContinuitySettings");

        migrationBuilder.DropColumn(
            name: "DurationReview",
            table: "ExerciseSteps");

        migrationBuilder.DropColumn(
            name: "DurationReviewedBy",
            table: "ExerciseSteps");

        migrationBuilder.DropColumn(
            name: "MeasuredHours",
            table: "ExerciseSteps");

        migrationBuilder.DropColumn(
            name: "EstimateIncomplete",
            table: "ExerciseServices");

        migrationBuilder.DropColumn(
            name: "EstimatedHours",
            table: "ExerciseServices");
    }
}
