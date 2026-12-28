using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class CartographyResilience : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RpoHours",
                table: "Services",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RtoHours",
                table: "Services",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AutomationTool",
                table: "ConfigurationItems",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProcedureArticleId",
                table: "ConfigurationItems",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RebuildAutomation",
                table: "ConfigurationItems",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RebuildConfidence",
                table: "ConfigurationItems",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RebuildHours",
                table: "ConfigurationItems",
                type: "numeric(7,1)",
                precision: 7,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecoverySite",
                table: "ConfigurationItems",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RestorationTests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ConfigurationItemId = table.Column<int>(type: "integer", nullable: false),
                    TestedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Result = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    RecordedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RecordedByDisplayName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestorationTests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RestorationTests_ConfigurationItems_ConfigurationItemId",
                        column: x => x.ConfigurationItemId,
                        principalTable: "ConfigurationItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RestorationTests_ConfigurationItemId_TestedOn",
                table: "RestorationTests",
                columns: new[] { "ConfigurationItemId", "TestedOn" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RestorationTests");

            migrationBuilder.DropColumn(
                name: "RpoHours",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "RtoHours",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "AutomationTool",
                table: "ConfigurationItems");

            migrationBuilder.DropColumn(
                name: "ProcedureArticleId",
                table: "ConfigurationItems");

            migrationBuilder.DropColumn(
                name: "RebuildAutomation",
                table: "ConfigurationItems");

            migrationBuilder.DropColumn(
                name: "RebuildConfidence",
                table: "ConfigurationItems");

            migrationBuilder.DropColumn(
                name: "RebuildHours",
                table: "ConfigurationItems");

            migrationBuilder.DropColumn(
                name: "RecoverySite",
                table: "ConfigurationItems");
        }
    }
}
