# 2026-12-12 — Style debt, fifth pass: agreement, perimeter, summary, incident

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. `AgreementDetail.jsx` (11 inline styles), `PerimeterDetail.jsx` (11), `Synthesis.jsx` (8, one
     remains: the computed length of a bar) and `IncidentDetail.jsx` (8) move to classes with the
     same values: `.gap-below-sm` and `.page-back` utilities; component classes for the reviews and
     measured compliance of an agreement (`.sla-measure.is-below`), the actions and assignments of a
     perimeter, the gaps of a summary and the notifications table of an incident;
  2. `core/coherence.f15.test.js`: ceiling lowered to 230 inline styles in total (226 measured);
     the per-file ceiling stays at 15 (the staging asset).
- **Verification**: full-page screenshots in both themes on a test stack before and after —
  three agreements, the default perimeter, the summaries of two assessments, five incidents (two
  of them major); the 22 comparisons are identical to the pixel. The attributes other than
  `style` (roles, labels, identifiers, handlers) are compared before and after, here and on the
  three passes already merged: none is lost (a `role="alert"` removed by mistake during the pass
  was restored before the commit).
- **Set aside**: the change record (12), of which the demonstration displays almost none of the
  elements concerned (no conflict, no linked CI, no board), and the staging asset (15).
- **Why**: design audit of 2026-12-11, batch 8 (A27), continuation of #641.
