# 2026-12-12 — Administration: a single "Save", common file button, perimeters

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. Organisation: a single "Save" button, pinned to the bottom of the page, inactive without
     changes; it only sends the modified card (identity, time) and says which one; an API
     refusal stays displayed in its card; the logos keep their immediate application, written
     in their help text;
  2. `core/components/FileButton.jsx`: the button that opens a hidden file field, reused by the
     NIS 2 framework import, the CI import and the logos, instead of the native field;
  3. NIS 2 framework: help texts brought down to 70 characters per line;
  4. perimeters: the assignment field has a name; the row of a deleted perimeter is greyed out
     by a class, without the opacity that also dimmed "Restore".
- **Why**: design audit of 2026-12-11, batch 11 (A50, A52, A53). Three ways of saving coexisted
  on the Organisation page; three native file fields broke the written principle; a field had no
  accessible name.
- **Not changed**: the organisation API (two partial submissions, as before), the ORG rules.
