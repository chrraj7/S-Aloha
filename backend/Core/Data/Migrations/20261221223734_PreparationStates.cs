using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261221223734_PreparationStates : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int[]>(
            name: "OwnPreparationPerimeters",
            table: "ContinuitySettings",
            type: "integer[]",
            nullable: false,
            defaultValue: new int[0]);

        migrationBuilder.CreateTable(
            name: "PreparationStates",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                PerimeterId = table.Column<int>(type: "integer", nullable: false),
                PointId = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                OwnerType = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                OwnerId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                OwnerDisplayName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                ArticleIds = table.Column<int[]>(type: "integer[]", nullable: false),
                ReviewedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedBy = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PreparationStates", x => x.Id);
                table.ForeignKey(
                    name: "FK_PreparationStates_Perimeters_PerimeterId",
                    column: x => x.PerimeterId,
                    principalTable: "Perimeters",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_PreparationStates_PreparationPoints_PointId",
                    column: x => x.PointId,
                    principalTable: "PreparationPoints",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PreparationStates_PerimeterId_PointId",
            table: "PreparationStates",
            columns: new[] { "PerimeterId", "PointId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PreparationStates_PointId",
            table: "PreparationStates",
            column: "PointId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PreparationStates");

        migrationBuilder.DropColumn(
            name: "OwnPreparationPerimeters",
            table: "ContinuitySettings");
    }
}
