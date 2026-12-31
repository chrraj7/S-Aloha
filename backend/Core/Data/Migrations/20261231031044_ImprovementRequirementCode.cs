using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class ImprovementRequirementCode : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "RequirementCode",
            table: "Improvements",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        // Remplit la seule colonne nouvelle pour les actions déjà créées par NIS-15 : reliées à
        // une évaluation (dans un sens ou l'autre) et titrées « NIS 2 <code> — … » d'une exigence
        // connue. Une action déjà renommée ne se retrouve pas (décision du mainteneur, option A).
        migrationBuilder.Sql("""
            UPDATE "Improvements" i
            SET "RequirementCode" = r."Code"
            FROM "SecurityRequirements" r
            WHERE i."RequirementCode" IS NULL
              AND i."Title" LIKE 'NIS 2 %'
              AND r."Code" = split_part(substr(i."Title", 7), ' — ', 1)
              AND EXISTS (
                  SELECT 1 FROM "ItemLinks" l
                  WHERE (l."FromType" = 'assessment' AND l."ToType" = 'improvement' AND l."ToId" = i."Id")
                     OR (l."ToType" = 'assessment' AND l."FromType" = 'improvement' AND l."FromId" = i."Id"));
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "RequirementCode",
            table: "Improvements");
    }
}
