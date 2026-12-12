using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SAloha.Api.Core.Data.Migrations
{
    /// <summary>
    /// English edition, assisted features: the language model test traced by the settings page (OPT-26, OPT-27) is
    /// stored under the task name “test” instead of “essai”. The schema does not change.
    /// </summary>
    public partial class EnglishEssayTask : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""UPDATE "LanguageModelCalls" SET "Task" = 'test' WHERE "Feature" = 'language-model' AND "Task" = 'essai';""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""UPDATE "LanguageModelCalls" SET "Task" = 'essai' WHERE "Feature" = 'language-model' AND "Task" = 'test';""");
        }
    }
}
