using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class AgentEnrollmentApproval : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "ApprovedAt",
            table: "DiscoveryAgents",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ApprovedBy",
            table: "DiscoveryAgents",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "PendingSince",
            table: "DiscoveryAgents",
            type: "timestamp with time zone",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ApprovedAt",
            table: "DiscoveryAgents");

        migrationBuilder.DropColumn(
            name: "ApprovedBy",
            table: "DiscoveryAgents");

        migrationBuilder.DropColumn(
            name: "PendingSince",
            table: "DiscoveryAgents");
    }
}
