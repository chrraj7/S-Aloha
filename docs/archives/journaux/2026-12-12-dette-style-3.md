# 2026-12-12 — Style debt, third pass: CI record, NIS 2 framework

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. `ConfigurationItemDetail.jsx` (21 inline styles, one remains: the computed indent of a CI
     according to its distance in the impact view) and `ReferentialSettings.jsx` (20) move to classes
     with the same values: the `.para-gap` utility is added to those of the second pass; component
     classes for the relationships, impact and attributes of a CI (`.inline-pairs` for label: value
     pairs on one line) and for the version, import and objectives of the framework; the import's
     wait cursor goes through `.file-pick.is-busy`;
  2. `core/coherence.f15.test.js`: ceilings lowered to 295 inline styles in total (293 measured)
     and 17 per file.
- **Verification**: full-page screenshots in both themes on a test stack before and after
  (10 views: records of five CIs, Information and Relationships and impact tabs, attributes form;
  framework, objective closed and open); the 20 comparisons are identical to the pixel.
- **Why**: design audit of 2026-12-11, batch 8 (A27), continuation of #636.
- **Remaining**: questionnaire (17), staging asset (15), article (13), then the others; pixel sizes
  in `styles.css`.
