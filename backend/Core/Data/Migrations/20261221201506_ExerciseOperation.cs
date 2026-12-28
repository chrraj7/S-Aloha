using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261221201506_ExerciseOperation : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "EnteredAfterwards",
            table: "ExerciseSteps",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "EnteredAfterwards",
            table: "ExerciseServices",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "NotRecovered",
            table: "ExerciseServices",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "NotRecoveredReason",
            table: "ExerciseServices",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "Partial",
            table: "ExerciseServices",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "RecoveredAs",
            table: "ExerciseServices",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "RecoveredAt",
            table: "ExerciseServices",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "RecoveredBy",
            table: "ExerciseServices",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "RecoveredByDisplayName",
            table: "ExerciseServices",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "RecoveryComment",
            table: "ExerciseServices",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "RestoredAt",
            table: "ExerciseServices",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "EnteredAfterwards",
            table: "ExerciseLogEntries",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "StartEnteredAfterwards",
            table: "ContinuityExercises",
            type: "boolean",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "EnteredAfterwards",
            table: "ExerciseSteps");

        migrationBuilder.DropColumn(
            name: "EnteredAfterwards",
            table: "ExerciseServices");

        migrationBuilder.DropColumn(
            name: "NotRecovered",
            table: "ExerciseServices");

        migrationBuilder.DropColumn(
            name: "NotRecoveredReason",
            table: "ExerciseServices");

        migrationBuilder.DropColumn(
            name: "Partial",
            table: "ExerciseServices");

        migrationBuilder.DropColumn(
            name: "RecoveredAs",
            table: "ExerciseServices");

        migrationBuilder.DropColumn(
            name: "RecoveredAt",
            table: "ExerciseServices");

        migrationBuilder.DropColumn(
            name: "RecoveredBy",
            table: "ExerciseServices");

        migrationBuilder.DropColumn(
            name: "RecoveredByDisplayName",
            table: "ExerciseServices");

        migrationBuilder.DropColumn(
            name: "RecoveryComment",
            table: "ExerciseServices");

        migrationBuilder.DropColumn(
            name: "RestoredAt",
            table: "ExerciseServices");

        migrationBuilder.DropColumn(
            name: "EnteredAfterwards",
            table: "ExerciseLogEntries");

        migrationBuilder.DropColumn(
            name: "StartEnteredAfterwards",
            table: "ContinuityExercises");
    }
}
