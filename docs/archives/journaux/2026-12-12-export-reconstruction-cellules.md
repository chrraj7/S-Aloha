# 2026-12-12 — Rebuild plan: the export puts each header value in its own cell

<sub>[← Archives](../readme.md)</sub>

- **What**: in the CSV export of a service's rebuild plan (CAR-16, CAR-18), the reference and title of the
  service, then the list of CIs in a cycle, are each a whole field, like the rows of the table. The first two
  lines become "Rebuild plan;reference;title" and "Dependency cycle, no
  order;list". Before, these values were inserted in the middle of a text: a title containing ";" was split into
  several cells by the spreadsheet.
- **Why**: a value protected by `Cell()` only stays a text cell if it occupies a whole field
  (same rule as the audit log export, ADM-31).
- **Test**: `ResilienceTests.CAR_16_l_export_met_chaque_valeur_de_l_en_tete_dans_sa_cellule` — a CI whose title
  contains semicolons, caught in a cycle; the export reread as a spreadsheet has three cells on the first line,
  two on the cycle line, and no cell starts with `=`, `+` or `@`.
- **Documentation**: changelog note.
- **Commit**: rebuild plan export, header cells
