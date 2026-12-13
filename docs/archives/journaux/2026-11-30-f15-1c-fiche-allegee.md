# 2026-11-30 — F15 step 1c: lighter record, next steps as buttons

<sub>[← Archives](../readme.md)</sub>

- **What**: step 1c of workstream F15 (#449), which closes step 1. `RecordForm` passes
  the record to the display conditions (`when(form, record)`) and accepts `requiredIn`
  (statuses that make a field mandatory). On an incident, resolution and code appear
  only in the Resolved or Closed status, the reason for waiting only in On hold, the reopening reason only when
  reopening, the escalation reason only when changing owner. `RecordDetail` offers the next
  steps as buttons, according to the transition graph, and announces the fields to fill in;
  collapses the rules of the practice; counts the links, comments and attachments in the
  tabs. Along the way, the update of the record (step 1b) reads the fields entered through a
  reference and no longer runs at mount: a keystroke right after display was overwritten
  (seen once on the CI of #457).
- **Why**: findings 38 (in part), 42, 43 and 47 of
  the [audit of the pages' content](../audit-contenus-2026-11-30.md): the main action
  hid in a list, and a New incident showed the fields of every step.
- **Proof**: `RecordDetail.allegee.test.jsx` (real configuration of incidents: step
  fields absent, “Resolved” button that brings up and requires resolution and code, reopening
  reason when reopening, rules collapsed, tabs counted); complete Vitest suite, five
  stable runs; build of the interface.
- **Files**: `frontend/src/core/components/RecordDetail.jsx`, `RecordForm.jsx`,
  `frontend/src/modules/incident-management/config.jsx`, `frontend/src/styles.css`
- **Documentation**: `docs/reference/frontend.md` (§ Modules described by configuration,
  § Common tabs of records), action plan (step 1 done)
- **Commit**: F15 step 1c
