# Code audit of 2026-10-16

<sub>[← Archives](readme.md)</sub>

Audit report received on 2026-10-16, analysed point by point against the code of `main`
(cbdde89, after the move to .NET 10). For each theme: what the audit says, what the code
shows, the verdict and the follow-up given. Verdicts: **confirmed** (the finding holds),
**partial** (the finding holds in part or is already partly handled), **already handled**,
**inaccurate**. The open follow-ups are carried over to the [action plan](../action-plan.md).

## Summary

| # | Theme | Severity (audit) | Verdict | Follow-up |
|---|---|---|---|---|
| 1 | Secrets and configuration | Critical | Partial | S1 (existing) made more precise; S7: refuse to start with the sample values outside development |
| 2 | Authentication and JWT | High | Confirmed | S8: token audience; key rotation with S1 |
| 3 | LDAP directory | Medium | Partial | R7: explicit connection timeout; no pool (low load) |
| 4 | Migrations and startup | High | Confirmed | O1: liveness and readiness probes, catch-ups outside startup, controllable migrations |
| 5 | API surface (exposed entities) | Medium | Confirmed | A2: workstream to decide (response DTOs); OpenAPI contract test done |
| 6 | Hybrid search | Robust | Partial | Call timeout and fallback already in place; metrics with O2 |
| 7 | Concurrency of background services | Medium | Inaccurate | Structures already concurrent; no follow-up |
| 8 | Tests and quality | Positive | Partial | The CI already runs the tests; Q5: coverage measurement |
| 9 | Docker and deployment | Medium | Partial | Q6: `.dockerignore`; the rest holds |
| 10 | Observability | Recommended | Partial | O2: workstream to decide; dependency and secret scanning already active |

## 1. Secrets and configuration — partial

- **Audit**: PostgreSQL and LDAP passwords, `Jwt:Key` key in clear in
  `appsettings.json`, `docker-compose.yml`, `docker-compose.demo.yml`; secret scanning in CI.
- **Code**: the values of `appsettings.json` and `docker-compose.yml` are **samples to
  replace** (`ChangeMe_Str0ng!`, `MotDePasseServiceAccount`, `CHANGEZ-CETTE-CLE…`), not real
  secrets; the point is already in the plan (S1) and in [security](../reference/security.md#hardening-points-before-production).
  The passwords of `docker-compose.demo.yml` are **public by design** (demo Samba
  directory), and the file says so at the top. GitHub already scans the repository's secrets,
  with **blocking at push** (*secret scanning* and *push protection* active): an
  additional tool in CI (gitleaks, trufflehog) would be redundant.
- **Real gap**: nothing prevents starting in production with the sample values (JWT
  key known to everyone: forgeable tokens).
- **Follow-up**: S7 in the plan — outside the development environment, the API refuses to start if
  `Jwt:Key`, `BindPassword` or the database password equal their sample or if the key is
  shorter than 64 characters. S1 remains the target (secrets injected by the orchestrator; on the AMD,
  Kubernetes secrets, already the case). No rotation to do: no real secret was ever committed.

## 2. Authentication and JWT — confirmed

- **Code**: `ValidateAudience = false` (`Program.cs`); symmetric HS256 key read from
  configuration; 8 h token without revocation (already noted in security).
- **Analysis**: the API is the only issuer and the only consumer of its tokens; without an audience,
  a token issued with the same key for another service would be accepted. The risk is low as long
  as the key is specific to S-Aloha (S1, S7), but checking the audience costs nothing. An
  asymmetric signature or JWKS is only of interest with an external identity provider: outside the
  current scope (authentication by AD).
- **Follow-up**: S8 in the plan — `Jwt:Audience`, issued and checked. Short lifetime and revocation
  remain in the hardening table of [security](../reference/security.md).

## 3. LDAP directory — partial

- **Code**: stateless singleton `LdapService`; one connection per call (connection, bind,
  search), released afterwards. Password of the service account never logged; entered
  identifier cleaned before logging. Since R6 (#116), an unreachable directory gives 503 and an
  error in the log; AD referrals are ignored (INC-13).
- **Real gap**: no explicit connection timeout (`ConnectionTimeout` is 0: the system's TCP
  timeout, up to several tens of seconds if the controller does not respond).
- **Analysis**: LDAP calls are rare (sign-in, people picker, appointing the
  owner of a major incident); a pool or a circuit breaker (Polly) would be premature.
- **Follow-up**: R7 in the plan — `Ldap:TimeoutSeconds` (5 s by default) on the connection and the
  operations. LDAP failure metrics with O2.

## 4. Migrations and startup — confirmed

- **Code**: `Program.cs` applies the migrations, freezes validated assessments, aligns the
  NIS 2 framework and catches up SLA deadlines **before** listening, synchronously
  (`BackfillAsync(...).GetAwaiter().GetResult()`). No HTTP health endpoint.
- **Analysis**: deliberate choice for a simple installation ([ADR-0008](../decisions/adr-0008-ef-migrations.md));
  on a large database, startup gets longer without the orchestrator knowing why, and a
  catch-up that fails prevents the API from starting.
- **Follow-up**: O1 in the plan — `/health/live` and `/health/ready` endpoints (database reachable,
  migrations applied), catching up deadlines in a background service, option
  `Database:MigrateOnStartup` (true by default) to hand the migrations over to a deployment
  step.

## 5. API surface — confirmed

- **Code**: `RecordController` returns the EF entities; `ReferenceHandler.IgnoreCycles`
  avoids navigation cycles. Sensitive internal fields are already hidden
  (`[JsonIgnore]`, e.g. `FrozenRequirementsJson`, the `Agreement` navigation of reviews), and some
  lists already project (problem and change registers).
- **Analysis**: exposing the entities couples the API's contract to the schema; the main risk
  is to expose a field added later without thinking about it. Moving to response DTOs everywhere is
  a cross-cutting workstream (ten practices).
- **Follow-up**: A2 in the plan, to decide (response DTOs per practice, as the
  practices change). An OpenAPI contract test exists since #115 (`OpenApiTests`); to be extended to the
  response schemas if A2 is retained.

## 6. Hybrid search — partial

- **Code**: call to the embeddings service bounded by a timeout (`CancelAfter`), fallback on
  full-text search if the service is missing, slow or failing
  ([ADR-0013](../decisions/adr-0013-hybrid-search-separate-embeddings-service.md)); texts
  split into passages of bounded size (`Chunker`); state of the service visible in
  Administration (RAG-08). The Ollama service is published only on the compose file's internal network.
- **Follow-up**: metrics (latency, errors) with O2; nothing else.

## 7. Concurrency of background services — inaccurate

- **Code**: `IndexQueue` relies on a `Channel` (concurrency-safe), `VectorStore` on a
  `ConcurrentDictionary`, the interceptor on a `ConditionalWeakTable` per context. No
  unprotected shared state found.
- **Follow-up**: none.

## 8. Tests and quality — partial

- **Code**: the CI (`ci.yml`) already runs the API tests (Testcontainers, on a runner with
  Docker) and the interface tests on each PR, with CodeQL, `npm audit`, the check of vulnerable
  NuGet dependencies, the documentation's links, the image build and the DCO.
- **Follow-up**: Q5 in the plan — coverage measurement (coverlet) published in CI, without a blocking
  threshold at first. `dotnet format` in CI: to be added to Q5.

## 9. Docker and deployment — partial

- **Code**: multi-stage Dockerfiles; `COPY *.csproj` works (context `backend`, image
  built on each PR in CI); images published by `publication.yml`; the demo
  file is explicitly marked “never in production”.
- **Real gap**: no `.dockerignore` (the context sends `bin/`, `obj/`, `node_modules/`).
- **Follow-up**: Q6 in the plan — `.dockerignore` for `backend` and `frontend`.

## 10. Observability — partial

- **Code**: standard ASP.NET Core log; Dependabot (updates and security alerts),
  CodeQL and secret scanning already active. No structured log, traces or metrics.
- **Follow-up**: O2 in the plan, to decide — structured log (JSON console output) and
  OpenTelemetry (traces, LDAP, embeddings and notification metrics), according to the
  operations platform chosen.
