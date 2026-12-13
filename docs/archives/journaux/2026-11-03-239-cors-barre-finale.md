# 2026-11-03 — #239: CORS, an origin configured with a trailing slash is accepted

<sub>[← Archives](../readme.md)</sub>

- **What**: the values of `Cors:AllowedOrigins` lose their spaces and their trailing slash
  when read; `https://frontend.example/` now allows the origin
  `https://frontend.example`.
- **Why**: the `Origin` header never has a trailing slash and `WithOrigins` compares the
  value as it is: the origin was refused without a message while the operator believed it
  open.
- **Files**: `backend/Program.cs`, `tests/SAloha.Api.Tests/CorsTests.cs`
- **Documentation**: operations § configuration (`Cors:AllowedOrigins`)
- **Commit**: fix for #239
