using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;

#nullable disable

namespace Tafarina.Api.Core.Data.Migrations;

/// <summary>
/// #937 : la recherche plein texte ignore les accents. Configuration « french_unaccent » copiée de
/// « french », le dictionnaire <c>unaccent</c> avant <c>french_stem</c> ; la colonne générée
/// <c>SearchVector</c> passe sur elle et PostgreSQL la recalcule : aucune donnée à migrer.
/// </summary>
public partial class SearchUnaccent : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:unaccent", ",,")
            .Annotation("Npgsql:PostgresExtension:vector", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:vector", ",,");

        // PostgreSQL n'a pas de CREATE TEXT SEARCH CONFIGURATION IF NOT EXISTS.
        migrationBuilder.Sql("""
            DO $$
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM pg_ts_config WHERE cfgname = 'french_unaccent') THEN
                    CREATE TEXT SEARCH CONFIGURATION french_unaccent (COPY = french);
                    ALTER TEXT SEARCH CONFIGURATION french_unaccent
                        ALTER MAPPING FOR hword, hword_part, word WITH unaccent, french_stem;
                END IF;
            END $$;
            """);

        migrationBuilder.AlterColumn<NpgsqlTsVector>(
            name: "SearchVector",
            table: "SearchPassages",
            type: "tsvector",
            nullable: false,
            oldClrType: typeof(NpgsqlTsVector),
            oldType: "tsvector")
            .Annotation("Npgsql:TsVectorConfig", "french_unaccent")
            .Annotation("Npgsql:TsVectorProperties", new[] { "Title", "Text" })
            .OldAnnotation("Npgsql:TsVectorConfig", "french")
            .OldAnnotation("Npgsql:TsVectorProperties", new[] { "Title", "Text" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:vector", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:unaccent", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:vector", ",,");

        migrationBuilder.AlterColumn<NpgsqlTsVector>(
            name: "SearchVector",
            table: "SearchPassages",
            type: "tsvector",
            nullable: false,
            oldClrType: typeof(NpgsqlTsVector),
            oldType: "tsvector")
            .Annotation("Npgsql:TsVectorConfig", "french")
            .Annotation("Npgsql:TsVectorProperties", new[] { "Title", "Text" })
            .OldAnnotation("Npgsql:TsVectorConfig", "french_unaccent")
            .OldAnnotation("Npgsql:TsVectorProperties", new[] { "Title", "Text" });

        migrationBuilder.Sql("DROP TEXT SEARCH CONFIGURATION IF EXISTS french_unaccent;");
    }
}
