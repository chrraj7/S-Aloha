# 2026-12-12 — Records: the main button is the first step that moves forward

<sub>[← Archives](../readme.md)</sub>

- **What**: each practice declares the intent of its steps that do not move forward
  (`stepIntent`: `stop` or `back`). On a record, the filled button is the first step that moves
  forward, placed first; the others are outlined; with no step that moves forward, no filled
  button.
- **Why**: design audit of 2026-12-11 (A12). The filled button was the first step in the order
  of the life cycle: "Remove" on an in-service service, "Suspend" on a project in progress,
  "Archive" on a published article, "Put on hold" before "Resolve" on an incident in progress,
  "Back to draft" before "Validate" on an assessment.
- **Maintainer's decision** (issue 591, classification approved on 2026-12-12): stop — reject,
  cancel, abandon, remove, put out of service, put on hold, suspend, mark expired, archive,
  declare not required, close a new problem, close a project in progress; go back — reopen,
  dispute, back to draft, to proposal, to design or to scheduled, return to scoping. Options set
  aside: no filled button anywhere; the life cycle order kept with the stops in red.
- **What changes on screen**: incident in progress "Resolve", resolved incident "Close",
  fulfilled request "Confirm the closure", assessment in progress "Validate"; no more filled
  button on an in-service CI or service, an agreement in force, a published article, a project
  in progress, a validated assessment, an abandoned improvement, a closed problem.
- **Verified**: one test per practice (25 statuses) on the graph served by the API.
