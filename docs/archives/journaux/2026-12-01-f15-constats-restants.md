# 2026-12-01 — F15: remaining findings opened as issues

<sub>[← Archives](../readme.md)</sub>

- **What**: the 30 findings of the audit of 2026-11-30 left outside the steps of F15 are reviewed
  on `main` after step 7. 25 are still true: grouped by page or by theme into eleven
  issues, [#472](https://github.com/chrraj7/S-Aloha/issues/472) to
  [#482](https://github.com/chrraj7/S-Aloha/issues/482), with two defects seen in the screenshots
  (counter of the corrective actions tab written in its label, RTO / RPO column of the
  inventory wrapped). Four are settled by steps 5 and 6 (35, 54, 69, 80). Number 86 (the sign-in
  page presents the three assisted features even when switched off) is decided by the
  maintainer: assumed, it is a presentation page.
- **Why**: the action plan provided for opening them as issues at the end of the workstream; the
  simplest, of low severity, carry `good first issue`.
- **How**: each finding reread in the code (`file:line` up to date with `main`) before
  opening its issue; each issue recalls what a PR must carry (test that fails
  without the fix, documentation in the same PR, finding numbers).
- **Documentation**: `docs/action-plan.md` (§ Content of the pages, remaining findings)
- **Commit**: F15, remaining findings
