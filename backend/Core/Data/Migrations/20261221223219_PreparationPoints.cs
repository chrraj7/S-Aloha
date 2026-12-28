using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Tafarina.Api.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261221223219_PreparationPoints : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PreparationPoints",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Position = table.Column<int>(type: "integer", nullable: false),
                Reference = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Theme = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                Origin = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Sensitive = table.Column<bool>(type: "boolean", nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PreparationPoints", x => x.Id);
            });

        migrationBuilder.InsertData(
            table: "PreparationPoints",
            columns: new[] { "Id", "Active", "Description", "Origin", "Position", "Reference", "Sensitive", "Theme", "Title" },
            values: new object[,]
            {
                { 1, true, "", "Guide de l'ANSSI", 1, "II.c", false, "La situation", "Pilotage" },
                { 2, true, "", "Guide de l'ANSSI", 2, "II.d", false, "La situation", "Moyens de supervision" },
                { 3, true, "", "Guide de l'ANSSI", 3, "III.a", false, "Les plans", "Plans de continuité et de reprise d'activité" },
                { 4, true, "", "Guide de l'ANSSI", 4, "III.b", false, "Les plans", "Plans de restauration de données" },
                { 5, true, "", "Guide de l'ANSSI", 5, "III.c", false, "Les plans", "Kits de continuité" },
                { 6, true, "", "Guide de l'ANSSI", 6, "IV.a", true, "Communication", "Posture de discrétion" },
                { 7, true, "", "Guide de l'ANSSI", 7, "IV.b", false, "Communication", "La communication avec l'écosystème de l'organisation" },
                { 8, true, "", "Guide de l'ANSSI", 8, "V.a", false, "La connaissance du SI et des actifs métier", "Cartographies métiers" },
                { 9, true, "", "Guide de l'ANSSI", 9, "V.b", false, "La connaissance du SI et des actifs métier", "Cartographies techniques" },
                { 10, true, "", "Guide de l'ANSSI", 10, "V.c", false, "La connaissance du SI et des actifs métier", "Localisation" },
                { 11, true, "", "Guide de l'ANSSI", 11, "V.d", false, "La connaissance du SI et des actifs métier", "Interconnexions et accès partenaires" },
                { 12, true, "", "Guide de l'ANSSI", 12, "VI.a", false, "Les moyens de coordination dans la crise", "Moyens de communication" },
                { 13, true, "", "Guide de l'ANSSI", 13, "VI.b", true, "Les moyens de coordination dans la crise", "Moyens de chiffrement" },
                { 14, true, "", "Guide de l'ANSSI", 14, "VI.c", false, "Les moyens de coordination dans la crise", "Accès Internet" },
                { 15, true, "", "Guide de l'ANSSI", 15, "VI.d", false, "Les moyens de coordination dans la crise", "Carnet d'adresses des intervenants de crise" },
                { 16, true, "", "Guide de l'ANSSI", 16, "VII.a", false, "Les parties prenantes externes à l'organisation", "Assurance" },
                { 17, true, "", "Guide de l'ANSSI", 17, "VII.b", false, "Les parties prenantes externes à l'organisation", "Prestataires" },
                { 18, true, "", "Guide de l'ANSSI", 18, "VII.c", false, "Les parties prenantes externes à l'organisation", "Contacts externes" },
                { 19, true, "", "Guide de l'ANSSI", 19, "VIII.a", false, "Les moyens d'accès", "Accès physiques" },
                { 20, true, "", "Guide de l'ANSSI", 20, "VIII.b", true, "Les moyens d'accès", "Accès logiques" },
                { 21, true, "", "Guide de l'ANSSI", 21, "VIII.c", true, "Les moyens d'accès", "Cas des identifiants « bris de glace »" },
                { 22, true, "", "Guide de l'ANSSI", 22, "IX.a", false, "Les indispensables techniques", "Médias d'installation" },
                { 23, true, "", "Guide de l'ANSSI", 23, "IX.b", false, "Les indispensables techniques", "Licences" },
                { 24, true, "", "Guide de l'ANSSI", 24, "IX.c", false, "Les indispensables techniques", "Matériel informatique" },
                { 25, true, "", "Guide de l'ANSSI", 25, "X.a", false, "La dimension humaine", "Identification des acteurs" },
                { 26, true, "", "Guide de l'ANSSI", 26, "X.b", false, "La dimension humaine", "Préparation des ressources humaines" },
                { 27, true, "", "Guide de l'ANSSI", 27, "X.c", false, "La dimension humaine", "Logistique des personnes" }
            });

        // Les identifiants 1 à 27 sont imposés : la séquence doit repartir après eux.
        migrationBuilder.Sql("SELECT setval(pg_get_serial_sequence('\"PreparationPoints\"', 'Id'), (SELECT MAX(\"Id\") FROM \"PreparationPoints\"));");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PreparationPoints");
    }
}
