# 2026-12-21 — OPT-14: the format of a proposed relation in code (#745)

- **What**: the value of a proposed relation is written in code, `<target identifier>|<type>`, in the OPT-14 row
  of `optional-features.md` (pipe escaped, inside a table cell) and in `assisted-cmdb.md`.
- **Why**: in plain text, the pipe opened an extra cell (the status showed in the Batch column, and counting by the
  Status column found 24 OPT ✅ instead of 25), and rendering dropped `<target identifier>` and `<type>`, read as
  tags. Same fix on `main`.
- **Checked**: `awk -F'(^|[^\\\\])\\|' '/^\| OPT-/{print $4}' docs/reference/optional-features.md | grep -c "✅"`
  returns 25; the OPT-14 row has 4 cells, like its neighbours; `python3 scripts/check-docs.py` without error.
  No code touched.
- **Commit**: fix of #745 (English edition).
