# 2026-12-12 — Style debt, seventh pass: assisted CMDB, map, language model, search

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. `AssistedCmdb.jsx` (7 inline styles), `CmdbMapPanel.jsx` (6), `LanguageModelSettings.jsx` (6) and
     `KnowledgeSearch.jsx` (6) move to classes with the same values: `.auto-width` utility (checkbox
     of a "Choose" column) and `label.inline-check` reused; component classes for the naming
     convention, the tools and legend of the map, the use of the model and "Search first";
     `Notice` receives its margin through `className`;
  2. `core/coherence.f15.test.js`: ceiling lowered to 170 inline styles in total (168 measured).
- **Verification**: full-page screenshots in both themes on a test stack before and after —
  assisted CMDB (with the launch of an analysis open), naming convention, service mapping (whole
  map, map of a CI, table view, map of a service), optional features and model settings,
  knowledge base before and after a "Search first" search; the 20 comparisons are identical to the
  pixel; attributes other than `style` compared, none lost. Not visible for lack of data: the list
  of continuity gaps of a map, the model usage table when empty.
- **Why**: design audit of 2026-12-11, batch 8 (A27), continuation of #643.
