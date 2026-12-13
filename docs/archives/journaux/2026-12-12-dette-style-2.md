# 2026-12-12 — Style debt, second pass: problem record, network discovery

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. `ProblemDetail.jsx` (24 inline styles, plus one computed style) and `DiscoverySettings.jsx` (21) move to classes
     with the same values: common utilities at the end of `styles.css` (`.secondary`, `.push-right`,
     `.gap-above`, `.gap-below`, `.card-hint`, `.tab-intro`, `.field-date`, `.text-danger`) and
     component classes (analyses and corrective actions of a problem; tasks, end of support dates,
     agents and manufacturers of discovery); the overdue due date of an action goes through
     `.action-due.is-late`; a `style` that repeated `.setup-form` is removed;
  2. `core/coherence.f15.test.js`: ceilings lowered to 335 inline styles in total (333
     measured) and 21 per file.
- **Verification**: full-page screenshots of both pages, in both themes, on a test stack built
  before then after (8 views each: tabs, open forms, empty states); identical to the pixel, to
  within one pixel on one view whose two "before" series already differ by that pixel.
- **Why**: design audit of 2026-12-11, batch 8 (A27), passes after the first one (#629).
- **Remaining**: CI record (21) and NIS 2 framework (20), questionnaire (17), staging asset
  (15), then the others; pixel sizes in `styles.css`.
