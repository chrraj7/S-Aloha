# 2026-11-24 — Dependency audit: expired exception removed (GHSA-fc5q-39xc-vjpf)

<sub>[← Archives](../readme.md)</sub>

- **What**: `scripts/check-audit-npm.py` no longer has any exception; the table of exceptions
  in `docs/reference/security.md` is replaced by the mention that none is in progress.
- **Why**: advisory GHSA-fc5q-39xc-vjpf (picomatch ≤ 4.0.7) was withdrawn by GitHub on
  2026-11-18; `npm audit` no longer reports it, and the script flagged the exception “no longer
  relevant (advisory no longer reported): remove it”. Found by the audit of 2026-11-21 (#345, neighbouring
  point).
- **Proof**: `gh api /advisories/GHSA-fc5q-39xc-vjpf` gives `withdrawn_at`
  2026-11-18T15:38:56Z; `python3 scripts/check-audit-npm.py`: 0 high or critical advisories,
  0 problems, without a warning.
- **Files**: `scripts/check-audit-npm.py`, `docs/reference/security.md`,
  `changelog.d/audit-npm-exception-datee.md` (the pending note no longer cites the exception)
- **Documentation**: the mechanism of dated exceptions stays described as it is.
- **Commit**: neighbouring point of #345
