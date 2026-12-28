using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class NisConfigurableReferential : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Level",
                table: "SecurityRequirements",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Retired",
                table: "SecurityRequirements",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "ReferentialStates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Imported = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ImportedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ImportedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EmbeddedVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReferentialStates", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReferentialStates");

            migrationBuilder.DropColumn(
                name: "Level",
                table: "SecurityRequirements");

            migrationBuilder.DropColumn(
                name: "Retired",
                table: "SecurityRequirements");
        }
    }
}
