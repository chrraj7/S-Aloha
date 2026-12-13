# ADR-0018 — Session token in an HttpOnly cookie, CSP policy

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-19
- **Status**: accepted on 2026-10-19
- **Decision-maker**: Leipa

## Context

The JWT token (8 h) is stored in the browser's `sessionStorage`: any script run
in the page can read it and send it elsewhere (XSS). nginx serves no content security
policy (CSP). Workstream S5 of the [action plan](../action-plan.md); initial
finding: [state of 2026-10-06](../archives/etat-initial-2026-10-06.md).

## Decision

1. At sign-in, the API sets the token in a **cookie** `HttpOnly`, `SameSite=Strict`,
   limited to `/api`, with a lifetime equal to the token's; `Secure` as soon as the request arrives
   over HTTPS (directly or behind the proxy, `X-Forwarded-Proto`). The token is no longer
   returned in the response body nor stored by the frontend.
2. **CSRF protection**: in addition to `SameSite=Strict`, a modifying request (POST, PUT,
   PATCH, DELETE) authenticated by the cookie must carry the header `X-S-Aloha: 1`, which a
   third-party site cannot add without CORS authorisation; otherwise 403.
3. **API clients** (scripts, tests, integrations): the `Authorization: Bearer` header
   remains accepted, without the CSRF requirement (a browser never sends it of its own accord). A
   script obtains the token by asking for it at sign-in (`returnToken: true`): it knows
   the password, which a script injected into the page does not (clarified on
   2026-10-19, at implementation).
4. **Sign-out**: `POST /api/auth/logout` clears the cookie; `GET /api/auth/me` returns
   the session's user, so that the interface reloads without storing a secret.
5. **CSP** served by nginx: scripts from the same origin only (the inline theme script
   allowed by its hash), Google Fonts — served by the application since
   [ADR-0021](adr-0021-visual-language-v2-dark-and-new-emblem.md) —, no frame (`frame-ancestors 'none'`),
   no `object`, connections to the same origin only.

## Consequences

- Everyone signs in again once at the update (the `sessionStorage` token is forgotten).
- Over plain HTTP (default compose, evaluation), the cookie is not `Secure`: HTTPS (S2)
  remains required in production.
- The demo mode and the API tests do not change accounts.

## Alternatives considered

- **`sessionStorage` and CSP** — set aside: an XSS flaw would still read the token.
- **Server-side session** (opaque cookie, state in the database) — set aside for now: the JWT remains
  the only source of the roles and AD groups, without a session table to maintain.
