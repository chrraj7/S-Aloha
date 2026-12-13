# 2026-10-31 — Interface reference: the structure no longer says the token is in sessionStorage

<sub>[← Archives](../readme.md)</sub>

- **What**: the § Structure tree of the interface reference describes `api.js` as it has been
  since ADR-0018: `HttpOnly` session cookie, `X-S-Aloha` header, back to `/login` on
  401. The page no longer contradicts its § Browser-side session.
- **Why**: the line still announced a JWT in `sessionStorage`, which could make people
  look for the token on the script side or wrongly report a vulnerability.
- **Files**: no code file
- **Documentation**: interface reference (§ Structure)
- **Commit**: fix for #221
