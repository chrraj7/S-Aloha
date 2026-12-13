# 2026-11-30 — F15 step 1b: protected input, what is pressing above the form

<sub>[← Archives](../readme.md)</sub>

- **What**: step 1b of workstream F15 (#449). A record's form (`RecordDetail`) is
  no longer recreated at each reload but only when changing record; the
  modified fields keep the value entered, the others follow the reloaded record; it stays
  mounted on the other tabs. A guard (`core/unsavedGuard.js`) asks for confirmation before
  leaving a modified record: link of the application, “Go to” palette, sign-out,
  closing or reloading the tab. New `urgent` render above the form: probable
  outage, triage suggestions and regulatory notifications (incident), Assisted CMDB
  proposals (CI), legal deadlines and sections (notification).
- **Why**: findings 39, 40, 49 (high), 55, 57 (medium) and 64 (high) of
  the [audit of the pages' content](../audit-contenus-2026-11-30.md): applying a suggestion
  or saving a CI's attributes erased the input without warning, and what was urgent came below
  the form.
- **Proof**: `RecordDetail.saisie.test.jsx` (input kept on a reload by a panel and
  when changing tab, urgent panel before the form, confirmation before leaving then
  no longer after saving); complete Vitest suite green.
- **Files**: `frontend/src/core/components/RecordDetail.jsx`,
  `frontend/src/core/unsavedGuard.js`, `CommandPalette.jsx`, `Layout.jsx`, incident, CI
  and notification records
- **Documentation**: `docs/reference/frontend.md` (§ Common tabs of records), action
  plan (step 1b)
- **Commit**: F15 step 1b
