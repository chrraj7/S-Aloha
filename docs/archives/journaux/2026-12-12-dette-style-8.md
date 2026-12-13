# 2026-12-12 — Style debt, eighth pass: staging asset, change record

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. `StagingAsset.jsx` (15 inline styles) and `ChangeDetail.jsx` (12, one remains: the computed
     indent of the impact view) move to classes with the same values: `.text-xs` and
     `.form-heading.flush-top` utilities; component classes for the reconciliation, forms and
     software of an asset, and the conflicts and board of a change;
  2. `core/coherence.f15.test.js`: ceilings lowered to 145 inline styles in total (142 measured) and
     5 per file.
- **Verification**: the two records had no data in the demonstration; on the maintainer's
  decision, test data was loaded on the test stack (database backed up first): five fictitious
  assets in the staging area, CIs linked to two overlapping changes, a high-risk change.
  Full-page screenshots in both themes before and after — five assets (one in conflict and one
  reconciled), the "Create the CI" and "Reconcile with another CI" forms, four changes (record,
  conflicts, impact, board); the 28 comparisons are identical to the pixel, after one fix: the
  list of conflicts, which had become a list with a class, lost the indent that the stylesheet
  gives to lists without a class (`:where(ul, ol):where(:not([class]), .small)`); its class
  restores it; attributes other than `style` compared, none lost. Not visible: installed software
  of an asset and assisted CMDB proposals on an asset (none in the test data).
- **Why**: design audit of 2026-12-11, batch 8 (A27), continuation of #644.
