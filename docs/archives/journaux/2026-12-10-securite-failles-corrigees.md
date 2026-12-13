# 2026-12-10 — Security: register of fixed vulnerabilities, CVE-2026-128145 recorded

<sub>[← Archives](../readme.md)</sub>

- **What**: `security.md` gains a “Fixed vulnerabilities” section. Each row gives the advisory, the component, the
  severity, the affected versions, the fixed version and what the operator does. Two entries:
  - **CVE-2026-128145**, .NET denial of service, fixed by #552 the same day.
    - **Affected**: the published images v1.0.0 and v1.1.0. They ship the API's dependency
      `Microsoft.Bcl.Cryptography` 10.0.2 and the .NET runtime 10.0.15.
    - **Fixed in**: `main` and the `edge` images built since. The image `mcr.microsoft.com/dotnet/aspnet:10.0`
      moved to 10.0.16 the same day.
    - **For the operator**: move to the `edge` images, or rebuild from `main`; the next published
      version will carry the fix.
  - **GHSA-56wm-r36c-2wc6**, discovery vault (CFG-46), fixed by v1.1.0. The course of action is
    taken from the published advisory.
- **Why**: the maintainer's request (“don't forget to record this CVE fix in the security page”).
- **Documentation**: `docs/reference/security.md`.
- **Commit**: register of fixed vulnerabilities (CVE-2026-128145, GHSA-56wm-r36c-2wc6)
