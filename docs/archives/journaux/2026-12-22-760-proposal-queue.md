# 2026-12-22 — CMA-03: the value of a proposed relation in code in the proposal queue (#760)

- **What**: in `docs/reference/assisted-cmdb.md`, `GET /api/assisted-cmdb/proposals` row of the routes table, the
  value of a proposed relation is written in code, pipe escaped: `<target>\|<type>`, as for OPT-14 (#745).
- **Why**: in plain text, the pipe opened a fourth cell in a three-column table; rendering cut the description at
  “`after`: “”, and dropped `<target>` and `<type>`, read as tags. Same fix on `main`.
- **Checked**: `awk -F'(^|[^\\\\])\\|' 'NR>=118 && NR<=140 && /^\|/ {print NF}' docs/reference/assisted-cmdb.md`
  returns 5 fields for every row of the table, row 131 included (6 before); `python3 scripts/check-docs.py`
  without error. No code touched.
- **Commit**: fix of #760 (English edition).
