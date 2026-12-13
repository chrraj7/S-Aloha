# 2026-11-02 — Closing an incident reserved for the manager (INC-10, manual part)

<sub>[← Archives](../readme.md)</sub>

- **What**: moving an incident from Resolved to Closed requires a manager of the
  incident's perimeter; a User receives 403. Automatic closure, 5 working days after
  resolution, remains 🔜 (batch 3). An API test (the User refused, the manager accepted), which
  fails without the fix. The demo loader has “Mailbox full” closed
  by the manager.
- **Why**: rule INC-10, the rights table and the transitions table reserve
  closure for the manager; the code left it to everyone (#225). The summary of the practices
  did not count INC-10.
- **Files**: `backend/Modules/IncidentManagement/Controllers/IncidentsController.cs`,
  `tests/SAloha.Api.Tests/IncidentProblemLot2Tests.cs`, `demo/donnees/charger.py`
- **Documentation**: incident management (rights, transitions, INC-10), summary of the
  practices, CHANGELOG (§ Security)
- **Commit**: fix for #225
