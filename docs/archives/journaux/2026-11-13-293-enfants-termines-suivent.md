# 2026-11-13 — INC-16: resolved or closed children follow the moved parent (#293)

<sub>[← Archives](../readme.md)</sub>

- **What**: a parent no longer changes perimeter as long as it has **open** children in
  a perimeter other than the target (400, message fixed); its resolved or closed children
  follow it in the same save, still attached, with their regulatory notifications
  and their alerts. The audit log records the change of perimeter
  of each child.
- **Why**: a resolved child can no longer be detached (INC-16) and does not move on its own
  (PER-07): an open parent in the wrong perimeter could no longer be moved, not even
  by an administrator. The maintainer's decision of 2026-11-10 (option A).
- **Checked**: `PerimeterRightsTests.PER_07_INC_16_un_enfant_termine_suit_le_parent_deplace_un_enfant_ouvert_le_retient`
  (resolved child that follows with its notification, its alerts and its history row;
  open child that holds it back, then stays in its perimeter once detached) and
  `PER_07_INC_16_un_enfant_termine_d_un_troisieme_perimetre_retient_le_parent`, red without the
  fix for the first; `PER_07_INC_16_un_parent_ne_change_pas_de_perimetre_tant_qu_il_a_des_enfants_rattaches`
  remains the control case of the open child.
- **Third perimeter**: a finished child of a third perimeter (link inherited from before
  PER-07) holds the parent back (400), as before. The maintainer's decision of 2026-11-18 on the PR
  (option 2: keep the block); the test expects this refusal, and the parent moves to the
  perimeter of that child.
- **Files**: `backend/Modules/IncidentManagement/Controllers/IncidentsController.cs`,
  `tests/SAloha.Api.Tests/PerimeterRightsTests.cs`
- **Documentation**: incident management specification (INC-16, scenario), perimeters
  (PER-07)
- **Commit**: fix for #293
