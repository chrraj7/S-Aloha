using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SAloha.Api.Core.Data.Migrations
{
    /// <summary>
    /// English edition, NIS 2 framework (NIS-18, NIS-26): the label of the built-in ReCyF version reads
    /// “ReCyF v2.5 of 17/03/2026 (working version)”. The assessments that evaluated it under the French label,
    /// and the state of the framework (version in force, built-in version recorded at an import), take the
    /// English label, so that they still name the built-in version. The titles, pillars and themes of the
    /// built-in structure are realigned at start-up (NIS-22); an imported structure keeps its own labels.
    /// The schema does not change.
    /// </summary>
    public partial class EnglishReferentialVersion : Migration
    {
        private const string French = "ReCyF v2.5 du 17/03/2026 (version de travail)";
        private const string English = "ReCyF v2.5 of 17/03/2026 (working version)";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => Replace(migrationBuilder, French, English);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => Replace(migrationBuilder, English, French);

        private static void Replace(MigrationBuilder migrationBuilder, string from, string to)
        {
            migrationBuilder.Sql($"""UPDATE "Assessments" SET "ReferentialVersion" = '{to}' WHERE "ReferentialVersion" = '{from}';""");
            migrationBuilder.Sql($"""UPDATE "ReferentialStates" SET "Version" = '{to}' WHERE "Version" = '{from}';""");
            migrationBuilder.Sql($"""UPDATE "ReferentialStates" SET "EmbeddedVersion" = '{to}' WHERE "EmbeddedVersion" = '{from}';""");
        }
    }
}
