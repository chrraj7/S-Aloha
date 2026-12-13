# 2026-11-02 — CSV exports of the interface: carriage return in quotes (REP-08)

<sub>[← Archives](../readme.md)</sub>

- **What**: a cell of the interface's exports (reporting, inventory, compliance
  summary) that contains a carriage return is put in quotes, like one that
  contains “;”, a quote or a line feed; the export of the audit log already did so.
  An interface test, which fails without the fix; file produced opened in
  LibreOffice: a single cell, read as text.
- **Why**: the spreadsheet reads a lone carriage return as an end of line; the cell
  must stay whole, and the neutralisation of formulas (ADM-31, REP-08) apply to it
  alone.
- **Files**: `frontend/src/core/pages/reporting/exportCsv.js`,
  `frontend/src/core/pages/reporting/exportCsv.test.js`
- **Documentation**: reporting (REP-08), CHANGELOG (§ Security)
- **Commit**: REP-08 (CSV exports)
