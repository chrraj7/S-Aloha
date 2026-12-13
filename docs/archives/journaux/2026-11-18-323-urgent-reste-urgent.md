# 2026-11-18 — CHG-15, CHG-25: leaving the Emergency type no longer bypasses the review or the freeze (#323)

<sub>[← Archives](../readme.md)</sub>

- **What**: `ChangesController.CheckStatusAsync` reads the type **from before the submission**. An
  Implemented or Closed change of type Emergency no longer changes type (400), in one submission
  as in two, and an Emergency change does not leave it in the submission that implements or
  closes it (case found by JERY's counter-check: from Scheduled, it also left the freeze). A scheduled change that leaves Emergency goes through the freeze check again, like
  a move (CHG-25).
- **Why**: both rules read the type sent. The owner closed without a review an
  Emergency change by calling it Normal. A manager left a Normal change authorised
  in their name in a freeze period.
- **Checked**: `ChangeLifecycleTests.CHG_15_un_changement_urgent_mis_en_oeuvre_ne_quitte_pas_Urgent_pour_eviter_la_revue`
  (one submission, two submissions, a manager; control case: Emergency, the review is required then the
  closure passes) and `ChangeGovernanceTests.CHG_25_un_changement_urgent_planifie_dans_le_gel_n_y_reste_pas_en_devenant_Normal`
  (control case: still Emergency, the same submission passes). Both are red without the fix.
- **Files**: `backend/Modules/ChangeEnablement/Controllers/ChangesController.cs`,
  `tests/SAloha.Api.Tests/ChangeLifecycleTests.cs`, `tests/SAloha.Api.Tests/ChangeGovernanceTests.cs`
- **Documentation**: change enablement (CHG-15, CHG-25 and their scenarios)
- **Commit**: fix for #323
