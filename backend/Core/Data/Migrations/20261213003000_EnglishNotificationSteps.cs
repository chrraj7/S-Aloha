using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SAloha.Api.Core.Data.Migrations
{
    /// <summary>
    /// English edition, regulatory notifications (DRG-07): the content frozen at each sending keeps the name of its legal
    /// step in English, “Early warning” and “Final report”, like the steps the API computes. A sent version recorded
    /// under the earlier names (“Alerte précoce”, stored escaped by the JSON serialiser, and “Rapport final”) takes the
    /// English name; the backslash of the escaped form is written chr(92), so that the SQL keeps it as a plain character.
    /// The schema does not change.
    /// </summary>
    public partial class EnglishNotificationSteps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "RegulatoryNotifications" SET "SentVersions" =
                    replace(replace(replace("SentVersions",
                        '"Step":"Alerte pr' || chr(92) || 'u00E9coce"', '"Step":"Early warning"'),
                        '"Step":"Alerte précoce"', '"Step":"Early warning"'),
                        '"Step":"Rapport final"', '"Step":"Final report"')
                WHERE "SentVersions" LIKE '%"Step":"Alerte pr%' OR "SentVersions" LIKE '%"Step":"Rapport final"%';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "RegulatoryNotifications" SET "SentVersions" =
                    replace(replace("SentVersions",
                        '"Step":"Early warning"', '"Step":"Alerte pr' || chr(92) || 'u00E9coce"'),
                        '"Step":"Final report"', '"Step":"Rapport final"')
                WHERE "SentVersions" LIKE '%"Step":"Early warning"%' OR "SentVersions" LIKE '%"Step":"Final report"%';
                """);
        }
    }
}
