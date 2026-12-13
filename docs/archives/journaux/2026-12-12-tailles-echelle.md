# 2026-12-12 — Font sizes: all on the scale

<sub>[← Archives](../readme.md)</sub>

- **What**: the 39 `font-size` values in px left in `styles.css`, and the one in `map.css`, go to the nearest
  token: 14 px → 15 (`--fs-base`: cells, fields, buttons, tabs, menu links, ×12); 9 to 11 px → 11.5
  (badges, overlines, chart graduations, ×15); 12.5 px → 12 (×5); 18 px → 20 (brand in the menu); 24 px → 28
  (brand on the sign-in page, kept above the one in the menu); 26 and 30 px → 28 (page title and tile figures
  on a phone, figure of the score ring; the phone block declared the title twice, at 26 then 30 px, and only the
  second applied; the first is removed); 34 and 40 px → 32 (figures of indicators and tiles). `core/coherence.f15.test.js`
  now refuses any `font-size` in px in the stylesheets.
- **Verification**: full-page screenshots before and after on a test stack, both themes: sign-in, console,
  register and record of an incident, reporting (summary, incidents, changes), burndown and board of projects,
  summary of an assessment, configuration, service mapping, root cause analyses, portfolio, and three screens at
  390 px. Review of the sensitive areas: menu badges, tiles, score ring, graduations, Gantt scale.
- **Why**: design audit of 2026-12-11, batch 8 (A27). The maintainer saw the boards of both variants
  (14 px → 13 or → 15) then chose the recommendation, variant B (#591, 2026-12-12).
