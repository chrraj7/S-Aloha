# 2026-12-08 — Weekly documentation maintenance

<sub>[← Archives](../readme.md)</sub>

Single pass, outside the Monday slot, requested by the maintainer on 2026-12-08.

## Featuring assisted drafting: decision postponed

- **What**: the row “5. Featuring” of the table of steps of assisted drafting (F17) carries the maintainer's decision of 2026-12-08: no featuring. Assisted drafting does not join assisted triage, the Assisted CMDB and the MCP server at the top of the presentations.
- **Why**: the row said “to decide at delivery”; the decision is taken.
- **Files**: `docs/action-plan.md`.
- **Documentation**: no entry page changes: `README.md`, `docs/reference/product.md` and `docs/sponsoring.md` keep the three features at the top; assisted drafting appears there only in the README's roadmap, as a workstream in progress.
- **Commit**: the maintainer's decision of 2026-12-08, step 5 of F17.

## Changes of 2026-12-08 read again against the code

- **What**: the four steps of assisted drafting merged on 2026-12-08 (#534, #535, #537, #538) already carried their documentation and their journal. Found: the routes of `docs/reference/assisted-drafting.md` § API exist (`backend/Core/Features/AssistedDrafting.cs`, `AssistedDraftingMetrics.cs`, `KnowledgeController.cs:142`), the F17 row of the README and of the plan say the same thing (API, container, interface and measurement done, calibration to do). #533 (Assessments) is open, #536 (`main` red on DCO after #534) was closed on 2026-12-08: nothing to carry over.
- **Why**: check of the day, without a fix needed.
- **Files**: none.
- **Documentation**: none.
- **Commit**: #533 to #538.

## Discrepancies found, left to the maintainer

- **What**: two rules of assisted drafting are marked ✅ whereas defects opened on 2026-12-09 contradict them: RED-05, attaching children is never recorded in the audit log ([#539](https://github.com/chrraj7/S-Aloha/issues/539)); RED-07, a wrong date or time written with a single digit passes the facts check ([#540](https://github.com/chrraj7/S-Aloha/issues/540)).
- **Why**: a ✅ rule not found in the code is reported, it is not fixed silently; both issues carry `a-corriger`, the mark is judged at their fix.
- **Files**: none.
- **Documentation**: none.
- **Commit**: #539, #540.

## Action plan realigned

Issues cited by the plan and still open, as the plan presents them: #478, #502, #503, #504, #527 to #531, PR #519. The other issues cited are closed and presented as such.
