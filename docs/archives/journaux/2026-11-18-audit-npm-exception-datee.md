# 2026-11-18 — npm audit: dated exception for picomatch, build tooling only

<sub>[← Archives](../readme.md)</sub>

- **What**: the “Vulnerable dependencies” step of the Interface job goes through
  `scripts/check-audit-npm.py`, which runs `npm audit` twice (all dependencies, then
  `--omit=dev`). A high or critical advisory on the shipped package always blocks; on
  build and test tooling, it blocks unless there is a dated exception, written in the script.
  First exception: GHSA-fc5q-39xc-vjpf, until 2026-12-18.
- **Why**: advisory GHSA-fc5q-39xc-vjpf (picomatch, ReDoS, high), updated on
  2026-11-17, covers `<= 4.0.7`, the latest published version: no update
  fixes it.
  `npm audit --audit-level=high` turned the CI of `main` red on five merges in a row
  (#326 to #330) without their code being at fault, and the required “Interface (React)” check
  blocked every PR (#331, #332). picomatch comes only through vite and vitest:
  `npm audit --omit=dev` finds nothing. An `overrides` had no sound version to
  target, and the only fix npm proposes is a major downgrade (vite 6.2,
  vitest 3.1). Analysis and evidence in #326.
- **Files**: `scripts/check-audit-npm.py`, `.github/workflows/ci.yml`
- **Documentation**: `docs/reference/security.md` (rule and table of exceptions),
  `docs/reference/architecture.md` (§ Continuous integration)
- **Commit**: #326 to #330
