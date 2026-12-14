# 2026-12-14 — Weekly documentation maintenance

<sub>[← Archives](../readme.md)</sub>

Monday pass. Area checked: week 2 of the month, architecture, database and API against `backend/`. Last pass of the routine: 2026-12-08, that is 50 commits on `main` since (including the mobile application, the style debt, the site and the lists).

## Action plan realigned with the issues

- **What**: the plan presented as remaining or open some issues closed since. Fixed: [#478](https://github.com/chrraj7/S-Aloha/issues/478) closed on 2026-12-09 by #533 (NIS 2 labels, 6, 62, 77, which move from "remaining" to "handled"); [#527](https://github.com/chrraj7/S-Aloha/issues/527) to [#530](https://github.com/chrraj7/S-Aloha/issues/530) closed on 2026-12-12 by #596, #579 (#528 and #529) and #595; pull request #519 (Q5, `dotnet format`), merged on 2026-12-12, no longer appears among the leftovers (Q5 is settled in the table of questions); [#504](https://github.com/chrraj7/S-Aloha/issues/504) closed on 2026-12-11 by the maintainer, without a linked pull request: the plan says so, and the defect (`Assert.Empty` on a filtered sequence) is still found in `tests/SAloha.Features.Tests/CmdbCalibrationTests.cs:78`, for the maintainer to decide.
- **Why**: decision of 2026-11-04, the plan is realigned with the state of the issues at each pass.
- **Files**: `docs/action-plan.md`.
- **Documentation**: the action plan alone; the "Next session" block is already dated 2026-12-14 (#704).
- **Commit**: #478, #504, #519, #527 to #530.
- **Issues cited by the plan**: 113 numbers reread. Open: #502, #503, #531. Closed, by closing date:
  - 2026-10-06: PR #2, #4, #5, #8, #9, #11, #12, #13, #16, #17, #18, #19, #20, #31, #33, #34; 2026-10-07: #26, PR #42; 2026-10-08: PR #47, #48, #50, #51, #52; 2026-10-10: PR #53, #54; 2026-10-12: #25
  - 2026-10-23: #124, PR #172; 2026-10-26: #120; 2026-11-03: #121, #122, #123, #125; 2026-11-10: PR #289
  - 2026-11-23: #363, #364, PR #377, #391; 2026-11-24: #126, #280, #362, #365 to #368, #426, PR #399, #404, #406, #407, #411, #415, #418, #419, #421, #422, #423, #434
  - 2026-11-30: #449, PR #446, #456, #457, #458; 2026-12-01: #448, #455, PR #469, #471
  - 2026-12-05: #472 to #477, #479 to #482, #485, PR #487 to #497, #499, #507, #509; 2026-12-07: PR #508, #510, #515, #523, #524, #525
  - 2026-12-09: #478, PR #533, #544, #550; 2026-12-10: PR #554; 2026-12-11: #504, PR #569, #570; 2026-12-12: #527, #530, PR #519, #571

## Architecture and database reread against the code

- **What**: `architecture.md` § 3 did not show five folders of the core present in `backend/Core/`: `Administration`, `Attachments`, `Observability`, `Platform`, `Search` (added with their main files). `database.md` did not describe four migrations: `PersonalTokens` (table of the MCP server's access tokens), `NisConfigurableReferential` (columns `Level` and `Retired` of the requirements, table `ReferentialStates`), `InventoryAgents` (`Perimeters.AgentIntervalHours`, tables `AgentEnrollmentTokens` and `DiscoveryAgents`), `AssessmentEvidenceContent` (column `AssessmentEvidences.Content`); the rows are added in the order of the migrations.
- **Why**: rotating check of week 2: each `[Route]` of the controllers (73 templates) and each `DbSet` (57) looked up in the documentation.
- **Files**: `docs/reference/architecture.md`, `docs/reference/database.md`.
- **Documentation**: the two pages; the ten routes of the assisted features missing from the API summary (`/api/assisted-cmdb/*`, `/api/assisted-drafting`, their measurements and their internal routes) are described in `assisted-cmdb.md` and `assisted-drafting.md`, the summary is not changed.
- **Commit**: week 2 check.
