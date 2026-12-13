# 2026-11-09 — S1: no sample secret in docker-compose.yml

<sub>[← Archives](../readme.md)</sub>

- **What**: `docker-compose.yml` reads the PostgreSQL password (`POSTGRES_PASSWORD`, also
  in the API's connection string), the JWT key (`JWT_KEY`) and the vault key
  (`DISCOVERY_VAULT_KEY`) from the environment, empty by default; `docker-compose.demo.yml`
  carries the sample values, which replace the empty values when the two files are merged.
- **Why**: first step of the *code* part of S1 (action plan § 5), decided on
  2026-11-09: `${VAR:?}` would have made the merge with the demo file fail
  (Compose interpolates each file before merging them), and so the “Recette” job and the
  one-command demo.
- **Checked**: `docker compose config` on the file alone (empty values), with
  `docker-compose.demo.yml` (sample values), with the variables provided (their values);
  the API, started outside development with these empty values, refuses to start for lack of a JWT key
  (S7); with a real JWT key and an empty vault, it starts and the vault declares itself not
  configured (it refuses to save). The empty value prevails over `appsettings.json`.
- **Files**: `docker-compose.yml`, `docker-compose.demo.yml`,
  `backend/Core/Auth/SampleSecrets.cs` (comment), `tests/SAloha.Api.Tests/ComposeSecretsTests.cs`
- **Documentation**: operations (§ Secrets, quick start, configuration), security
  (hardening points), action plan (S1), README
- **Commit**: S1, secrets outside docker-compose.yml
