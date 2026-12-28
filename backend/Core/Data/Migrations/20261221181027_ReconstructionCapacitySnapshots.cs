using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261221181027_ReconstructionCapacitySnapshots : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ReconstructionCapacitySnapshots",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                WeekOf = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ServiceId = table.Column<int>(type: "integer", nullable: false),
                ServiceReference = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                ServiceTitle = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Criticality = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                PerimeterId = table.Column<int>(type: "integer", nullable: false),
                Perimeters = table.Column<int[]>(type: "integer[]", nullable: false),
                Level = table.Column<int>(type: "integer", nullable: false),
                RtoHours = table.Column<int>(type: "integer", nullable: true),
                EstimatedHours = table.Column<decimal>(type: "numeric(9,1)", precision: 9, scale: 1, nullable: true),
                FormulaVersion = table.Column<int>(type: "integer", nullable: false),
                TakenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReconstructionCapacitySnapshots", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ReconstructionCapacitySnapshots_WeekOf_ServiceId",
            table: "ReconstructionCapacitySnapshots",
            columns: new[] { "WeekOf", "ServiceId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ReconstructionCapacitySnapshots");
    }
}
