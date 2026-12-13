# 2026-11-19 — Change created from a problem's record (CHG-23)

<sub>[← Archives](../readme.md)</sub>

- **What**: the Information tab of a problem offers “Create a change”: the
  change (Normal, Medium risk) takes the title and the description of the problem, cites its
  reference, is born in the problem's perimeter and is linked to it; the change's record
  opens next. Two interface tests: the change created and linked, and a refusal from the API
  shown without a link created. The path was replayed against the API (a User creates the change
  in the problem's perimeter, the link reads from both sides) by a disposable test, outside the
  repository.
- **Why**: CHG-23 provides for creation from a problem or a corrective action; only
  the action (PRB-27) offered it, the problem had only the manual link.
- **Files**: `frontend/src/modules/problem-management/pages/ProblemDetail.jsx`,
  `frontend/src/modules/problem-management/pages/ProblemChange.test.jsx`
- **Documentation**: change enablement (CHG-23, links), problem management
  (rights, links), README (Problems)
- **Commit**: CHG-23
