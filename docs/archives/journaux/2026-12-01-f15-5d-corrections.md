# 2026-12-01 — F15 steps 5d to 5i: quick fixes

<sub>[← Archives](../readme.md)</sub>

- **What**: steps 5d to 5i of workstream F15 (#453), which close it. 5d: SSH host key or
  certificate changed (CFG-53) in the console's “Urgent” (`management.hostKeyChanges`) and as a
  notification to the perimeter's managers, once per fingerprint (`DatedEvents`), email
  included (`MailDispatch.LinkOf`, link to the keys tab). 5e: `?next=` to the requested page,
  internal path only (`safeNext`), from `Private` and a 401 response; sign-in failure
  announced. 5f: catalogue as “Request” cards (`?nouveau=1&catalogItemId=`, a
  field of the record in the address prefills the register's form without filtering it),
  management behind “Manage the catalogue”. 5g: `from` and `to` on the schedule and the freezes;
  five navigable weeks, freezes on the weeks, non-emergency change in a freeze flagged.
  5h: questionnaire, several objectives open, “Unanswered only”, “Next unanswered
  requirement”, progress. 5i: rule identifiers removed from the displayed texts.
- **Why**: findings 25, 32 to 35, 61, 75, 83, 84 and 94 of the [audit of the pages' content](../audit-contenus-2026-11-30.md).
- **Proof**: `HostKeyChangeF15Tests` (console of the perimeter's managers only, one
  notification per fingerprint, link of the email); `CalendrierF15Tests` (window of the schedule and
  of the freezes); `Console.f15.test.jsx` (+1), `Connexion.f15.test.jsx`, `RequestCatalog.f15.test.jsx`,
  `RecordList.f15.test.jsx` (+1, prefill), `ChangeSchedule.f15.test.jsx`,
  `Questionnaire.f15.test.jsx`, `textes-sans-regles.f15.test.jsx`; tests adapted
  (`RequestCatalog.test.jsx`, `useManagesPerimeter.test.jsx`), same assertions or more. The
  tests found a defect: an emergency change made the schedule crash; fixed.
- **Files**: `backend/Core/Pilotage/ConsoleController.cs`, `backend/Core/Notifications/`
  (`Notifier.cs`, `DatedEvents.cs`, `MailDispatch.cs`),
  `backend/Modules/ServiceConfigurationManagement/Models/DiscoveryEntities.cs`,
  `backend/Modules/ChangeEnablement/Controllers/`; `frontend/src/` (`api.js`, `App.jsx`,
  `core/itemTypes.js`, `core/pages/Console.jsx`, `core/pages/Login.jsx`,
  `core/components/RecordList.jsx`, catalogue, schedule, questionnaire, configurations)
- **Documentation**: `docs/reference/frontend.md` (sign-in, catalogue, schedule),
  `docs/reference/business-rules.md` (console), `docs/reference/architecture.md` (schedule,
  freezes), `practices/service-configuration-management.md` (CFG-53), `practices/nis2-compliance.md`
  (questionnaire), action plan (step 5)
- **Commit**: F15 steps 5d to 5i
