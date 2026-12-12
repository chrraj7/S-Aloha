# 2026-12-12 — English edition: interface in English

- **What**: batch 3 of the English edition. The interface moves to English (British spelling): about 3,500
  strings of `frontend/src` (core and modules), found with the oxc parser (strings, template pieces and JSX text,
  comments excluded) and replaced in place. `index.html` declares `lang="en"`; dates and numbers use `en-GB`
  (date and time without a comma, as the API writes them); months and weekdays are in English. French
  typography is removed (no space before a colon, curly quotes). The creation URL parameter becomes `?new=1`.
  The knowledge search button is named “Find”, so that it no longer shares its name with the register filter
  (design audit A33). The CSV export recognises English-formatted numbers before neutralising formulas.
  Interface tests are aligned (574/574).
- **Why**: maintainer's decision of 2026-12-12 (a separate English edition, 100% in English), after the values
  (batch 1) and the API messages (batch 2).
- **Files**: `frontend/src/` (core, modules, `App.jsx`, `api.js`), `frontend/index.html`, the interface tests.
- **Documentation**: a note in `changelog.d/`. Left on purpose: internal identifiers (CSS classes, element ids,
  the workspace id `pilotage`, the schedule's `du` parameter), the column names of the NIS 2 framework import
  (the API still expects them in French until batch 5), the space before “%”, code comments (batch 7).
- **Commit**: English edition, batch 3.
