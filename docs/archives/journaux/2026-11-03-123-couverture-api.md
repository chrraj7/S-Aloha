# 2026-11-03 — API test coverage published in CI, without a threshold (Q5)

<sub>[← Archives](../readme.md)</sub>

- **What**: the CI's **API** job measures coverage (coverlet, `coverlet.collector`
  10.1.0), adds its summary (line and branch rates) to the job summary and publishes the
  HTML report as the `couverture-api` artifact (ReportGenerator 5.5.12, pinned version;
  `actions/upload-artifact` pinned by SHA). No threshold: the rate is read, it does not block
  a PR. The migrations, which are produced by the tool, are excluded from the report. Measured outside CI on 2026-11-03, without
  the SSH and SNMP tests (test containers unavailable):
  90.2 % of lines and 73.7 % of branches (99 % of lines with the migrations).
- **Why**: workstream Q5 of the action plan ([audit of 2026-10-16](../audit-code-2026-10-16.md)
  § 8): know which parts of the API lack tests.
- **Files**: `.github/workflows/ci.yml`, `tests/SAloha.Api.Tests/SAloha.Api.Tests.csproj`
- **Documentation**: architecture (§ 9 Tests, continuous integration), action plan (Q5)
- **Commit**: #123 (Q5, coverage)
