# 2026-12-11 — CI: coverage in a separate job

<sub>[← Archives](../readme.md)</sub>

- **What**: the CI's **API** job runs its tests without instrumentation; a new
  **Couverture (.NET)** job replays the same tests (API, `features` and `mcp` containers, inventory
  agent) instrumented by coverlet, in parallel, and publishes as before the summary of the rates
  and the `couverture-api` report (14 days), migrations excluded, with no threshold (Q5).
- **Why**: review of the workflows the same day; the CI history shows that instrumentation adds
  a fixed time before the first test: 2 to 3 s before it arrived on 2026-11-03 (#235), 20 to 30 s
  just after, about 50 s today, on the critical path of every PR. Maintainer's decision: keep it
  visible on every PR, off the critical path.
- **Verified**: actionlint and zizmor; no test or check removed, the required API job still
  replays all the tests. The durations can be read on the PR's CI.
- **Documentation**: `docs/reference/architecture.md` (§ 9, Tests; Continuous integration)
- **Commit**: CI, coverage in a separate job
