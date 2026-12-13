# 2026-12-13 — English edition: days written "d" in durations

<sub>[← Archives](../readme.md)</sub>

- **What**: `ConsoleController.Elapsed` (console rows: time since a cyber incident was reported, legal deadlines,
  refused host keys) and `remaining` of the regulatory notifications page wrote days with the French "j"
  ("2 j 3 h"); they write "2 d 3 h", like the other units ("h", "min").
- **Why**: found while translating the comments of the API (batch 7a): a French letter left in an API response and
  on a page.
- **Verified**: a new API test of the three forms ("2 d 3 h", "5 h 20", "35 min"); the interface test of the
  notification page expects "remaining 2 d 2 h" and fails with the previous code.
