# 2026-12-07 — CodeQL: the C# compiled for the analysis

<sub>[← Archives](../readme.md)</sub>

- **What**: the CodeQL analysis of C# moves from `build-mode: none` to `build-mode: manual` in
  [`codeql.yml`](../../../.github/workflows/codeql.yml): .NET 10 installed, then build of the
  three test projects, which reference the seven C# projects (API, `features` and `mcp` containers,
  inventory agent), without a shared compilation server. The workflows and JavaScript stay
  without a build. The name of the check (“Analyze (csharp)”) does not change.
- **Why**: “Low C# analysis quality” alert from code scanning: without a build, 78 % of the
  calls and 81 % of the expressions were resolved, below CodeQL's threshold of 85 %; an analysis that
  guesses types misses results or invents some.
- **Checked**: the three builds pass locally (.NET 10.0.115, no error); the
  quality measurement is read in the log of the pull request's analysis.
- **Documentation**: `docs/reference/architecture.md` (§ Continuous integration),
  `docs/reference/security.md` (CodeQL)
- **Commit**: CodeQL, C# compiled for the analysis
