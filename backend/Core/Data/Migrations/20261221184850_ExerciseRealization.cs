using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261221184850_ExerciseRealization : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "TestRecorded",
            table: "ExerciseSteps",
            type: "boolean",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "DataLossHours",
            table: "ExerciseServices",
            type: "numeric(7,1)",
            precision: 7,
            scale: 1,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "RecoveryHours",
            table: "ExerciseServices",
            type: "numeric(7,1)",
            precision: 7,
            scale: 1,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "Present",
            table: "ExerciseParticipants",
            type: "boolean",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "DurationHours",
            table: "ContinuityExercises",
            type: "numeric(7,1)",
            precision: 7,
            scale: 1,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "PerformedOn",
            table: "ContinuityExercises",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Result",
            table: "ContinuityExercises",
            type: "character varying(30)",
            maxLength: 30,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "TestRecorded",
            table: "ExerciseSteps");

        migrationBuilder.DropColumn(
            name: "DataLossHours",
            table: "ExerciseServices");

        migrationBuilder.DropColumn(
            name: "RecoveryHours",
            table: "ExerciseServices");

        migrationBuilder.DropColumn(
            name: "Present",
            table: "ExerciseParticipants");

        migrationBuilder.DropColumn(
            name: "DurationHours",
            table: "ContinuityExercises");

        migrationBuilder.DropColumn(
            name: "PerformedOn",
            table: "ContinuityExercises");

        migrationBuilder.DropColumn(
            name: "Result",
            table: "ContinuityExercises");
    }
}
