using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261221224703_OfflineKitExports : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "OfflineKitExports",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                PerimeterId = table.Column<int>(type: "integer", nullable: false),
                ProducedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ProducedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                ProducedByDisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OfflineKitExports", x => x.Id);
                table.ForeignKey(
                    name: "FK_OfflineKitExports_Perimeters_PerimeterId",
                    column: x => x.PerimeterId,
                    principalTable: "Perimeters",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_OfflineKitExports_PerimeterId_ProducedAt",
            table: "OfflineKitExports",
            columns: new[] { "PerimeterId", "ProducedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "OfflineKitExports");
    }
}
