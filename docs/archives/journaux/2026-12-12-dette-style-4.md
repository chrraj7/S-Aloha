# 2026-12-12 — Style debt, fourth pass: questionnaire, article record

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. `Questionnaire.jsx` (17 inline styles) and `ArticleDetail.jsx` (13) move to classes with the
     same values: `.flush` and `.field-grow` utilities; component classes for the requirements,
     answers and evidence of the questionnaire and for the reading, versions and life cycle of an
     article;
  2. `Notice` accepts `className`, added to its class (the margin of a requirement error);
  3. `core/coherence.f15.test.js`: ceilings lowered to 265 inline styles in total (263 measured)
     and 15 per file.
- **Verification**: full-page screenshots in both themes on a test stack before and after —
  questionnaires of three assessments fully expanded (up to 36,520 px high: the window takes the
  height of the scrolling area), records and reading of four articles; the 16 comparisons are
  identical to the pixel. Not visible for lack of data in the demonstration: evidence for a
  requirement, imported text of a requirement, published versions of an article, submitted
  article, error messages; their classes take the values over identically.
- **Not done**: the staging asset record (15), for lack of an asset in the demonstration to
  compare it; the AMD database is not modified to create one.
- **Why**: design audit of 2026-12-11, batch 8 (A27), continuation of #638.
