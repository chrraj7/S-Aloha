# ADR-0008 — EF migrations instead of EnsureCreated, with the take-over of existing databases

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-06
- **Status**: accepted
- **Decision-maker**: Leipa

## Context

The schema was created at start-up by `Database.EnsureCreated()`, which does nothing on an
existing database. The ITIL modules ([ADR-0007](adr-0007-itil-practices-and-common-core.md))
add ten tables: on every installation in service, they were missing, and the new
practices — console included — answered 500. The existing databases have no migration
history table.

## Decision

- The schema is maintained by the **EF migrations** (`backend/Core/Data/Migrations`), applied
  when the API starts.
- First migration, `Initial`, generated from the model before the modules (`5b14dee`):
  it reproduces exactly what `EnsureCreated` created. Second, `ItilModules`: the ten
  new tables, without changing the existing ones.
- **Take-over**: at start-up, a database without `__EFMigrationsHistory` but with the
  `Problems` table is an `EnsureCreated` database. `DatabaseSchema.Migrate` records `Initial`
  there as applied — and `ItilModules` if the `Incidents` table already exists —, then applies
  the rest.

## Consequences

- Updating an installation comes down to redeploying (after a backup); the data
  is kept.
- Every change of the model comes with a generated migration, reviewed and committed with
  the code (procedure in [`operations.md`](../reference/operations.md#schema-changes)).
- The migrations and the detection of the tables (`to_regclass`) are specific to PostgreSQL:
  changing DBMS requires regenerating them.
- The `Microsoft.EntityFrameworkCore.Design` package is added (tooling only, not
  published). The `dotnet-ef` tool runs the API: on a workstation without the .NET 8 runtime,
  `DOTNET_ROLL_FORWARD=Major`.
- The take-over relies on two marker tables (`Problems`, `Incidents`): a database in an
  unforeseen intermediate state (tables created by hand) is not recognised.

## Alternatives considered

- **Keep EnsureCreated and document the reset** — set aside: data loss
  on every installation up to date with the modules.
- **A single migration containing the whole schema** — set aside: impossible to apply to a
  database from before the modules (`Problems` tables already present) without recording a false
  history there; two migrations match the two real states of the installations.
- **Manual SQL script supplied to the operator** — set aside: a manual step at each version,
  a source of drift between installations.
