using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261221170009_ReconstructionCapacityTargets : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ReconstructionCapacityTargets",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                PerimeterId = table.Column<int>(type: "integer", nullable: false),
                Index = table.Column<int>(type: "integer", nullable: false),
                DueOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                UpdatedByDisplayName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReconstructionCapacityTargets", x => x.Id);
                table.ForeignKey(
                    name: "FK_ReconstructionCapacityTargets_Perimeters_PerimeterId",
                    column: x => x.PerimeterId,
                    principalTable: "Perimeters",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ReconstructionCapacityTargets_PerimeterId",
            table: "ReconstructionCapacityTargets",
            column: "PerimeterId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ReconstructionCapacityTargets");
    }
}
