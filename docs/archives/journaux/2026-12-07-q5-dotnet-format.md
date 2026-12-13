# 2026-12-07 — `dotnet format` in CI (Q5)

<sub>[← Archives](../readme.md)</sub>

- **What**: `.editorconfig` at the root, for C# files only: 4 spaces, and the settings that
  keep the code's compact style (initialiser and anonymous type members on one line,
  short statements and blocks on one line, content of a `case { … }` at the level of the `case`). C#
  code reformatted by `dotnet format whitespace --folder`: 46 files, whitespace only. The API job
  of the CI starts with `dotnet format whitespace --folder --verify-no-changes`.
- **Why**: remainder of Q5 ([audit of 2026-10-16](../audit-code-2026-10-16.md) § 8). The
  maintainer's decision of 2026-12-07: “reformat and enforce”. The default rules broke up the
  code's style (62 files of the backend alone, more than 1,000 lines); with this `.editorconfig`, 317 differences.
  A variant “braces on the line for initialisers and lambdas” made 1,129:
  set aside.
- **Trials**: for each modified file, the content without any whitespace is identical before and
  after (no token changed), BOM and line endings unchanged; `--verify-no-changes` with 0 differences;
  suites of the API, the containers and the agent green; actionlint and zizmor without findings.
- **Merge**: after the contributors' PRs on #503 and #504, which touch the same files.
- **Files**: `.editorconfig`, `.github/workflows/ci.yml` (`outillage` label), 46 C# files
  (`preuve-non-requise` label: no behaviour changed)
- **Documentation**: `docs/reference/architecture.md` (§ 9, continuous integration),
  `CONTRIBUTING.md`, `docs/action-plan.md` (Q5 settled)
- **Commit**: Q5, dotnet format
