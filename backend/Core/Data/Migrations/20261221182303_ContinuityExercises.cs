using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261221182303_ContinuityExercises : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ContinuityExercises",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Format = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                ScenarioKind = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                PlannedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                Objectives = table.Column<string>(type: "text", nullable: false),
                CancellationReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                PerimeterId = table.Column<int>(type: "integer", nullable: false),
                Reference = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                OwnerType = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                OwnerId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                OwnerDisplayName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                CreatedByDisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ContinuityExercises", x => x.Id);
                table.ForeignKey(
                    name: "FK_ContinuityExercises_Perimeters_PerimeterId",
                    column: x => x.PerimeterId,
                    principalTable: "Perimeters",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ExerciseParticipants",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ExerciseId = table.Column<int>(type: "integer", nullable: false),
                PrincipalType = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                PrincipalId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                PrincipalDisplayName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExerciseParticipants", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExerciseParticipants_ContinuityExercises_ExerciseId",
                    column: x => x.ExerciseId,
                    principalTable: "ContinuityExercises",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ExerciseServices",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ExerciseId = table.Column<int>(type: "integer", nullable: false),
                ServiceId = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExerciseServices", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExerciseServices_ContinuityExercises_ExerciseId",
                    column: x => x.ExerciseId,
                    principalTable: "ContinuityExercises",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ExerciseServices_Services_ServiceId",
                    column: x => x.ServiceId,
                    principalTable: "Services",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ContinuityExercises_PerimeterId",
            table: "ContinuityExercises",
            column: "PerimeterId");

        migrationBuilder.CreateIndex(
            name: "IX_ContinuityExercises_Reference",
            table: "ContinuityExercises",
            column: "Reference",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ExerciseParticipants_ExerciseId_PrincipalType_PrincipalId",
            table: "ExerciseParticipants",
            columns: new[] { "ExerciseId", "PrincipalType", "PrincipalId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ExerciseServices_ExerciseId_ServiceId",
            table: "ExerciseServices",
            columns: new[] { "ExerciseId", "ServiceId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ExerciseServices_ServiceId",
            table: "ExerciseServices",
            column: "ServiceId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ExerciseParticipants");

        migrationBuilder.DropTable(
            name: "ExerciseServices");

        migrationBuilder.DropTable(
            name: "ContinuityExercises");
    }
}
