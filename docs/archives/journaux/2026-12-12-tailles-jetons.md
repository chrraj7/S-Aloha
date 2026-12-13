# 2026-12-12 — Text sizes: the scale values go through their token

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. in `styles.css`, 27 `font-size` values in px that matched a token (12 px ×9, 11.5 ×7, 13 ×6, 16 ×2, 15 ×2,
     28 ×1) are written through it (`var(--fs-xs)`…), `html` included;
  2. `core/coherence.f15.test.js` refuses a size in px that matches a token, and caps the sizes outside
     the scale at 39.
- **Verification**: the tokens are defined only once, on `:root`, and redefined nowhere: the rendering
  is identical by construction. Full-page screenshots of four pages (console, reporting, project
  record, incident register) in both themes on a test stack, before and after: identical to the
  pixel.
- **Remaining**: 39 sizes outside the scale (14 px ×12, 11 ×7, 12.5 ×5, 10.5 ×3, figures and charts from 9 to
  40 px), whose fate is decided screen by screen.
- **Why**: design audit of 2026-12-11, batch 8 (A27), maintainer's decision of 2026-12-12.
