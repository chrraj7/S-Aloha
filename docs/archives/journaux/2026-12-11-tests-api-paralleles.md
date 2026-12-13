# 2026-12-11 — API tests in parallel collections

<sub>[← Archives](../readme.md)</sub>

- **What**: the 106 classes of the single "api" collection are split into collections by domain,
  each with its own database and API (its own `ApiFixture`), which xUnit runs at the same time:
  `api` (core, administration, rights; by default, 35 classes), `api-cmdb` (16),
  `api-fonctionnalites` (21), `api-pratiques` (31). `api-seul` (3 classes) runs alone, after the
  others: `AdminUsersTests`, `SearchTests` and `InternalTriageReadsTests` cut off the fake
  directory or the fake embeddings service through a static flag, which every API would read. The
  two classes that reset the static enrolment counter of the agents (`AgentEnrollGuard`) stay
  together in `api-cmdb`. The standard model of `ChangeTestData`, kept as a static "once for the
  database", is now kept per fixture.
- **Why**: review of the workflows the same day; the "Tests" step of the API job is the critical
  path of the CI (196 s median over 20 runs), and the 558 tests ran one after the other in a
  single collection.
- **Verified**: durations per class measured locally (219 s for the "api" collection) to balance
  the domains (75 s at most); a first attempt made two tests of `ImpactAndConflictTests` fail
  (identifier of the standard model of another database), fixed; then three full runs green,
  558 tests, 144 to 147 s against 226 to 228 s serially on the same machine. In CI (4 cores), the
  "Tests" step goes from 196 s (median) to 170 s: the tests themselves take 67 s instead of 79 to
  100 s, but coverage instrumentation (coverlet) adds about 50 s fixed before the first test (2 to
  3 s before it arrived on 2026-11-03, 20 to 30 s just after).
- **Documentation**: `docs/reference/architecture.md` (§ 9, Tests)
- **Commit**: API tests in parallel collections
