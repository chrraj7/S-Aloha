# 2026-10-30 — Incident specification brought back to the state of the code (INC-09, INC-19, INC-23)

<sub>[← Archives](../readme.md)</sub>

- **What**: four outdated statuses of the incident specification fixed, without a change
  of code: § 4, transitions are constrained (INC-09 ✅, `Incident.Transitions`), no longer
  “free today”; § 4, New → Resolved: first contact resolution ✅ (INC-23); § 6,
  lead times are measured (deadlines and SLA state, INC-21, INC-22, INC-24), no longer “recorded,
  not measured”; INC-19: one-click linking is ✅ (RAG-09 ✅ in search, as in § 7).
- **Why**: #200, points 3 to 6; the maintainer's decision of 2026-10-29: split into
  three PRs, this one is part (a), documentation only. Parts (b) (INC-15/INC-16,
  cascade) and (c) (INC-13, owner to appoint) follow separately.
- **Files**: no code file
- **Documentation**: incident management (§ 4, § 5 INC-19, § 6)
- **Commit**: fix for #200, part (a)
