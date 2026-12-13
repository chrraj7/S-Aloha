# 2026-11-30 — F15 step 2a: console capped, probable outages, Assisted CMDB proposals

<sub>[← Archives](../readme.md)</sub>

- **What**: step 2a of workstream F15 (#450), API side. `GET /api/console` accepts `limit` (1 to
  50): each list, personal or steering, keeps its first rows and its total goes
  into `totals` (“my actions” overdue and in progress separately); without `limit`, the response is
  whole. New steering blocks, with the features enabled: `probableOutages` (“Urgent”,
  one row per open probable outage, which leads to the proposed parent) and `assistedCmdb`
  (“Decisions”, open proposals per task). An incident of “my incidents” is no longer
  counted again among those of the managed perimeters.
- **Why**: findings 1 (high), 2 (high) and 4 of
  the [audit of the pages' content](../audit-contenus-2026-11-30.md): the assisted
  features were missing from the console, lists without a cap drowned it, and the Urgent tile
  counted the same incident twice. The cap is optional because the MCP server (tool
  `my_work`) and the mobile app read the whole console.
- **Proof**: `ConsoleF15Tests` (list capped at 5 with its total of 7, whole response without
  `limit`; incident counted only once; probable outages and proposals absent then
  present according to the features); API test suite.
- **Files**: `backend/Core/Pilotage/ConsoleController.cs`,
  `tests/SAloha.Api.Tests/ConsoleF15Tests.cs`
- **Documentation**: `docs/reference/business-rules.md` (§ 2), `docs/reference/architecture.md`
  (route), action plan (step 1 done, 2a)
- **Commit**: F15 step 2a
