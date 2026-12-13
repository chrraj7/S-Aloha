# 2026-12-12 — Build: two warnings cleared (CS9107, CS0618 in the migration tests)

<sub>[← Archives](../readme.md)</sub>

- **What**: `IncidentsController` reads the database through the `Db` property of `RecordController` instead of capturing the
  `db` parameter of its constructor, already passed to the base class (CS9107); `MigrationTests` builds its
  PostgreSQL container through the constructor that takes the image, like `ApiFixture` (CS0618 of the parameterless
  constructor). No behaviour changes.
- **Why**: a build without stray warnings lets the next one that matters show.
- **Test**: `dotnet build tests/SAloha.Api.Tests --no-incremental`: 0 errors, CS9107 and the CS0618 of
  `MigrationTests` are gone; `dotnet format whitespace --folder --verify-no-changes` exits with 0. Three
  warnings outside this issue remain: CS0108 and CS8604 (issue #503) and the CS0618 of `backend/Core/Auth/LdapTls.cs`.
- **Documentation**: none, the application's behaviour does not change.
- **Commit**: #527, build warnings
