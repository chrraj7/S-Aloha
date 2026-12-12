# 2026-12-12 — Construction : deux avertissements levés (CS9107, CS0618 des tests de migration)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `IncidentsController` lit la base par la propriété `Db` de `RecordController` au lieu de capturer le
  paramètre `db` de son constructeur, déjà passé à la classe de base (CS9107) ; `MigrationTests` construit son
  conteneur PostgreSQL par le constructeur qui reçoit l'image, comme `ApiFixture` (CS0618 du constructeur sans
  paramètre). Aucun comportement ne change.
- **Pourquoi** : une construction sans avertissement parasite laisse voir le prochain qui compte.
- **Test** : `dotnet build tests/SAloha.Api.Tests --no-incremental` : 0 erreur, CS9107 et le CS0618 de
  `MigrationTests` ont disparu ; `dotnet format whitespace --folder --verify-no-changes` sort en 0. Restent trois
  avertissements hors de cette issue : CS0108 et CS8604 (issue #503) et le CS0618 de `backend/Core/Auth/LdapTls.cs`.
- **Documentation** : aucune, le comportement de l'application ne change pas.
- **Commit** : #527, avertissements de la construction
