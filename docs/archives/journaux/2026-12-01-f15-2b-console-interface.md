# 2026-12-01 — F15 step 2b: console with five rows, follow-ups in a table, first steps

<sub>[← Archives](../readme.md)</sub>

- **What**: step 2b of workstream F15 (#450), which closes step 2. The console requests five rows
  per list (`limit=5`, step 2a); the header of a list and the tiles count the totals,
  “See the N” reloads the whole console. New lists “Probable outages” (Urgent) and
  “Assisted CMDB: proposals to decide” (Decisions, per task), marked “Assisted”. The
  twelve follow-up reasons fit in one table (number, the oldest), each row
  expanding its list; personal follow-ups move into “My work” under a subheading,
  in the group's tone. The empty console offers the first steps; the date is computed at
  display; “assessments to renew” without “NIS 2”.
- **Why**: findings 1 to 6 of the [audit of the pages' content](../audit-contenus-2026-11-30.md).
- **Proof**: `Console.f15.test.jsx` (five rows requested, totals in the tiles and the
  table, “See the 214” which reloads everything; outages and proposals marked; first
  steps; today's date); `Console.test.jsx` adapted (the follow-up rows expand, same
  assertions); complete Vitest suite and build of the interface green.
- **Files**: `frontend/src/core/pages/Console.jsx`, `frontend/src/api.js`,
  `frontend/src/styles.css`
- **Documentation**: `docs/reference/frontend.md` (§ Design, Console), action plan (step 2)
- **Commit**: F15 step 2b
