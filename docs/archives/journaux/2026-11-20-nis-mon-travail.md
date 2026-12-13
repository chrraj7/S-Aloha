# 2026-11-20 — Open NIS 2 assessments in My work

<sub>[← Archives](../readme.md)</sub>

- **What**: “My open files” (My work) of the console also lists the NIS 2
  assessments of which the user is the owner, directly or through a group, as long as they are
  not validated. API test: the lead sees their assessment in Draft, not the one they
  validated, and another account sees neither.
- **Why**: the console of NIS 2 compliance announced this block as “to come” (batch 2), whereas
  all the other practices already appear there. Along the way, the “to come” mention in the text
  about the incomplete framework (NIS-23) is fixed: the console has flagged it to the Admin since
  NIS-23 (`ConsoleController.cs`, `ReferentialWithoutText`).
- **Files**: `backend/Core/Pilotage/ConsoleController.cs`,
  `tests/SAloha.Api.Tests/ComplianceExitMvpTests.cs`
- **Documentation**: NIS 2 compliance (§ 8, console)
- **Commit**: NIS 2 console, My work
