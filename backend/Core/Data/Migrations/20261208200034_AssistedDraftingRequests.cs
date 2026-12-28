using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class AssistedDraftingRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "After",
                table: "Proposals",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000);

            migrationBuilder.AddColumn<int>(
                name: "RequestId",
                table: "Proposals",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequestedBy",
                table: "Proposals",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AssistedDraftingRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Task = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TargetType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TargetId = table.Column<int>(type: "integer", nullable: false),
                    PerimeterId = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ProposalId = table.Column<int>(type: "integer", nullable: true),
                    DiscardedSchema = table.Column<int>(type: "integer", nullable: false),
                    DiscardedFacts = table.Column<int>(type: "integer", nullable: false),
                    RequestedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RequestedByDisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RequesterGlobal = table.Column<bool>(type: "boolean", nullable: false),
                    RequesterRolesJson = table.Column<string>(type: "text", nullable: false),
                    RequesterGroupsJson = table.Column<string>(type: "text", nullable: false),
                    RequestedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FinishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssistedDraftingRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssistedDraftingRequests_Perimeters_PerimeterId",
                        column: x => x.PerimeterId,
                        principalTable: "Perimeters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssistedDraftingRequests_PerimeterId",
                table: "AssistedDraftingRequests",
                column: "PerimeterId");

            migrationBuilder.CreateIndex(
                name: "IX_AssistedDraftingRequests_RequestedBy_RequestedAt",
                table: "AssistedDraftingRequests",
                columns: new[] { "RequestedBy", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AssistedDraftingRequests_Task_TargetType_TargetId",
                table: "AssistedDraftingRequests",
                columns: new[] { "Task", "TargetType", "TargetId" },
                unique: true,
                filter: "\"Status\" IN ('Demandée', 'En cours')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssistedDraftingRequests");

            migrationBuilder.DropColumn(
                name: "RequestId",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "RequestedBy",
                table: "Proposals");

            migrationBuilder.AlterColumn<string>(
                name: "After",
                table: "Proposals",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");
        }
    }
}
