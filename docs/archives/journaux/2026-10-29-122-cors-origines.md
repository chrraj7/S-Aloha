# 2026-10-29 — CORS limited to the configured origins (S3)

<sub>[← Archives](../readme.md)</sub>

- **What**: the API's CORS policy moves from `AllowAnyOrigin` to the list
  `Cors:AllowedOrigins`, empty by default: an origin not listed does not receive
  `Access-Control-Allow-Origin`, a listed origin receives it (without a cookie: the call carries
  the token). API tests: preflight request and simple request, listed origin and two
  origins not listed (one of which extends the allowed origin), and the default without an origin. The
  test has its own instance of the API on the collection's database: the common tooling
  (`ApiFixture`) is not modified.
- **Why**: hardening before production (security § Hardening points); the
  provided frontend goes through nginx, at the same origin, and needs no external origin.
- **Files**: `backend/Program.cs`, `tests/SAloha.Api.Tests/CorsTests.cs`
- **Documentation**: operations (§ Configuration), security (hardening points), action
  plan (S3), CHANGELOG (§ Security)
- **Commit**: #122 (S3)
