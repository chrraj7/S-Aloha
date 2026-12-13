using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;

#nullable disable

namespace SAloha.Api.Core.Data.Migrations
{
    /// <summary>
    /// English edition, search (RAG-05): the lexical part reads the passages with the PostgreSQL text search
    /// configuration “english” (stems and stop words of English) instead of “french”. A generated column cannot
    /// change its expression in PostgreSQL 16: the column and its GIN index are dropped and created again, and
    /// PostgreSQL computes the new vector of every passage already indexed. The embeddings do not change.
    /// </summary>
    public partial class EnglishSearchConfig : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => Rebuild(migrationBuilder, "english");

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => Rebuild(migrationBuilder, "french");

        private static void Rebuild(MigrationBuilder migrationBuilder, string config)
        {
            migrationBuilder.DropIndex(name: "IX_SearchPassages_SearchVector", table: "SearchPassages");
            migrationBuilder.DropColumn(name: "SearchVector", table: "SearchPassages");
            migrationBuilder.AddColumn<NpgsqlTsVector>(
                name: "SearchVector",
                table: "SearchPassages",
                type: "tsvector",
                nullable: false)
                .Annotation("Npgsql:TsVectorConfig", config)
                .Annotation("Npgsql:TsVectorProperties", new[] { "Title", "Text" });
            migrationBuilder.CreateIndex(
                name: "IX_SearchPassages_SearchVector",
                table: "SearchPassages",
                column: "SearchVector")
                .Annotation("Npgsql:IndexMethod", "GIN");
        }
    }
}
