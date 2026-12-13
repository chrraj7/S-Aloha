# 🛡️ Security

> The security model as it stands, and what remains to harden before a production deployment. Fixes tracked in [GitHub Issues](https://github.com/chrraj7/S-Aloha/issues) (label `security`).

<sub>[← Documentation](../readme.md) · [Product](product.md) · [Business rules](business-rules.md) · [Architecture](architecture.md) · [Database](database.md) · [Frontend](frontend.md) · [Operations](operations.md) · [Security](security.md) · [Glossary](glossary.md)</sub>

## Identity and authentication

- No local identity: **no password or account is stored** by S-Aloha. Only the
  **date of last sign-in** of each account is kept (ADM-12), erased after 13 months
  without a sign-in: minimal personal data, to be mentioned in the record of processing activities.
  A user who chooses to receive their notifications by email (SOC-22) has their
  address, display name, role and AD groups kept (read at each sign-in);
  going back to “None” erases this data.
- Sign-in (`POST /api/auth/login`): the user is looked up in AD by the service
  account, then an **LDAP bind with the user's DN and password** — it is
  AD that validates the password.
- Role determined by membership (`memberOf`) of the configured groups; no group ⇒
  sign-in refused.
- Directory unreachable (server absent, service account refused): 503 “Directory
  unreachable”, distinct from a credentials refusal (401); the error is logged (R6).
- **JWT HS256** token signed with `Jwt:Key`, checked on the issuer, the **audience**
  (`Jwt:Audience`, S8) and the signature, lifetime `Jwt:ExpiryHours` (8 h by default). No revocation: a token
  stays valid until it expires, even if the user is removed from the AD group.
- **In the browser** (S5, [ADR-0018](../decisions/adr-0018-token-in-httponly-cookie-and-csp.md)): the
  token lives in the `saloha_session` cookie, `HttpOnly` (unreadable by a script of the
  page), `SameSite=Strict`, limited to `/api`, `Secure` as soon as the request arrives over HTTPS;
  sign-out through `POST /api/auth/logout`. **CSRF**: a modification authenticated by the
  cookie without the `X-S-Aloha: 1` header gets 403. API clients (scripts, mobile app) get the
  token on request (`returnToken`) and send it as `Authorization: Bearer`.
- **Mobile app** ([S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile)): the token is kept in the system's secure
  storage (Expo SecureStore: iOS keychain, Android Keystore), never in clear text;
  a 401 erases the local session and goes back to sign-in. Without revocation on the server side, a
  lost phone keeps a valid session until `Jwt:ExpiryHours`. Outside a development
  network, the mobile app targets the interface's HTTPS address, never the API's port 8080.
- **CSP** served by nginx: scripts from the origin only (the inline theme script allowed
  by its hash), styles and fonts from the origin only (ADR-0021), `frame-ancestors 'none'`, `object-src 'none'`;
  with `X-Content-Type-Options: nosniff` and `Referrer-Policy: same-origin`.
- The token carries the user's **direct AD groups** (SOC-10), read at sign-in:
  a change of membership takes effect at the next sign-in. The group names
  are visible to whoever holds the token (its holder).
- **Personal access tokens** of the [MCP server](mcp-server.md) (MCP-03, MCP-04): prefix
  `sat_`, only the SHA-256 hash kept, `GET` routes only, refused (401) when the
  MCP server is turned off; unlike the session JWT, the identity is **reread from the
  directory** at least every 5 minutes (account removed: 401). `GET /api/me/tokens/current`
  is open without authentication so that the `mcp` container, which holds no secret, tells
  the feature turned off (404) apart from a refused token (401); it only returns the token presented.

## Authorisation

Three nested policies in `backend/Program.cs`:

| Policy | Roles admitted |
|---|---|
| `User` | User, Manager, Admin |
| `Manager` | Manager, Admin |
| `Admin` | Admin |

Every route except `/api/auth/login` and the `/health/live` and `/health/ready` probes (state only,
without detail, O1) requires at least `User`. The internal routes of the optional features
(`/internal/…`) only exist on the internal port 8081, and require the `features`
container token (`Features:Token`, 32 characters at least, compared in constant time; policy
`FeatureContainer`): a user token opens nothing there ([OPT-10, OPT-11](optional-features.md#3-contract-between-the-api-and-the-features-container)). The other way round, the `features` container requires the same token at each call from the API, health check included (401 without it); it runs without privileges, is published on no port, and refuses to start with the sample token outside demo mode (S7). Beyond the policies, the
**effective role per perimeter** (`Core/Perimeters/PerimeterAccess`, [perimeters](perimeters.md))
decides visibility (404 outside one's perimeters) and manager decisions (403),
in the practices' core and the Problems module. The frontend hides
actions according to the role, but **the check on the API side is what counts**. The console is built
on the server side: a client never receives a block not authorised for its role. Full
matrix: [`business-rules.md`](business-rules.md#1-roles-and-rights).

**Discovery credentials vault** ([CFG-45](practices/service-configuration-management.md)):
SNMP v2c communities, SNMP v3 user passphrases (MD5 and DES refused, CFG-51), SSH accounts (password or private key, CFG-52), Proxmox VE tokens and vCenter accounts (CFG-54) and domain accounts encrypted with AES-256-GCM (authenticated encryption: a
value altered in the database is refused), key derived from `Discovery:VaultKey`, kept outside the
database; the API never returns the value, and a scan failure does not quote any. Writing
reserved for the Admin, as is the choice of the host that receives a credential: a scan job that
uses one is created by the Admin, the only one able to change its type, target, port or
credential; the perimeter's manager starts and schedules it (CFG-46, since
2026-12-05; before, they could target a host of their own and receive the secret there). The SSH inventory checks the host's key before sending the credential
(trust on first use; changed key refused until accepted by the Admin, CFG-53) and
only runs reads, without sudo: an account without administration rights is enough. The
hypervisor APIs are only called over HTTPS; a self-signed certificate is kept at first
contact in the same way (CFG-54); read-only accounts are enough (PVEAuditor,
vCenter Read-only). The WinRM inventory only uses HTTPS and NTLM (.NET's managed
implementation, `System.Net.Security.UseManagedNtlm`): a server that would ask for Basic
does not get the password (CFG-57).

**Attachments** ([SOC-25](business-rules.md#8-notifications)): a closed list of types
(office documents, text, raster images); the type served comes from the extension, never from the
browser, and the content's signature must match it; HTML, SVG, scripts and
executables are refused. The file name is sanitised (no path or control character),
the object stored under a random key. The download is always an attachment
(`Content-Disposition: attachment`), with `X-Content-Type-Options: nosniff` and a `sandbox`
CSP: the browser does not interpret the file. No built-in antivirus: plug in, if
needed, the organisation's storage scanning.

**Mail and storage** ([ADM-60 to ADM-63](administration.md#7-mail-and-storage)): the SMTP
password and the S3 secret key are encrypted by the same vault, never returned by
the API or written to the audit log; settings reserved for the Admin. The SMTP server's certificate
is always checked; “None” encryption only suits a relay on the internal network.

## Exposed surface

| Port | Service | Content |
|---|---|---|
| 80 | `web` (nginx) | Frontend + `/api/` proxy |
| 8080 | `api` | API **and Swagger** (`/swagger`), exposed directly |
| 8081 | `api` (internal port) | `/internal/…` routes of the optional features container and probes, nothing else; **never published** outside the compose network ([OPT-11](optional-features.md#3-contract-between-the-api-and-the-features-container)) |
| — | `db` | Not published outside the compose network |
| outbound | `api` (discovery) | Ping, probe TCP ports, SNMP (UDP 161) towards the networks of the scan jobs, LDAP towards the directory: to be opened by the firewall towards the networks to inventory only ([CFG-46](practices/service-configuration-management.md)) |
| — | `garage` | S3 storage of the attachments (`pieces-jointes` profile): not published outside the compose network; the API reaches it on `garage:3900` ([SOC-25](business-rules.md#8-notifications)) |
| 80 | `web` → `api`, `/api/agent/…` | Inventory agent routes, **without a session**: enrolment by token (`sae_…`, hashed, 401 without detail, 429 beyond 10 refusals per minute and per address) then reports through the agent's identity (`Authorization: Agent …`, hashed secret, 1 MiB at most); they only open the submission of an inventory to a perimeter's staging area, never the CMDB. **Organisation's network only**: do not publish them on the Internet ([ADR-0026](../decisions/adr-0026-nomadic-inventory-agent.md), [CFG-58 to CFG-62](practices/service-configuration-management.md#5-business-rules)) |
| — | `mcp` | MCP server (`mcp` profile): not published; nginx forwards `/mcp` only. No database, no secret, no internal port: it calls the API's public port with the user's token; origin outside `Cors:AllowedOrigins`: 403, 60 requests per minute and per token ([MCP-01, MCP-02, MCP-08](mcp-server.md#2-rules)) |
| — | `embeddings` | Not published outside the compose network; receives the text of the indexed content, which **does not leave the IT estate** (model run locally, [ADR-0013](../decisions/adr-0013-hybrid-search-separate-embeddings-service.md)) |

**Organisation logos** ([ORG-05](organisation.md)): `GET /api/organisation` and
`GET /api/organisation/logo` can be read without a session (sign-in page, mobile app) and
only return the public identity. A logo is only accepted as PNG or WebP, recognised from the
file's signature (never from its name or the announced type), of 512 KB and 32 to 2,048
pixels per side at most; SVG, which can carry script, is refused. It is served with its
fixed type and `X-Content-Type-Options: nosniff`, from the same origin: the CSP
(`img-src 'self'`) does not change.

**Assisted drafting** ([F17](assisted-drafting.md)): it sends the language
model more text than the other features (descriptions, public comments and
work notes, timeline), always pseudonymised ([OPT-24](optional-features.md#4-language-model-connector)); the sources are read
in the requester's perimeters, and their draft is only visible to them (RED-03, RED-09);
an article draft, which will be read by the whole organisation, restores neither accounts nor
emails and flags the host names and work notes it takes up (RED-08). An
organisation that uses a model hosted outside the IT estate records it in its record of processing activities.

**Inventory agent, workstation side** ([inventory agent § 5](inventory-agent.md#5-security),
CFG-63): it opens no port and only calls the two `/api/agent/…` routes, over **HTTPS
only** (`http://` address refused; certificate validated by the system or by the authority
provided, never for another name). The enrolment token is erased from its configuration as soon as
it enrols; the agent identity is encrypted by the machine's DPAPI (Windows) or kept in
a 0600 file of its account (Linux). It runs under `LocalService` or a dedicated system
account, read-only outside its configuration (hardened systemd unit, `ProtectHome=true`);
it collects no user data and its log contains no secret. Its
archives are attached to each release with their SHA-256 sums and a CI **provenance
attestation** (`gh attestation verify`), without code signing: the organisation
checks, signs if it wishes, and deploys with its own tools (CFG-64).

## Hardening points before production

State on 2026-10-06 — detailed finding:
[`archives/etat-initial-2026-10-06.md`](../archives/etat-initial-2026-10-06.md).

| Point | Current state | Target |
|---|---|---|
| Secrets | ✅ `docker-compose.yml` reads the PostgreSQL password, `Jwt:Key`, `Discovery:VaultKey` and `Ldap:BindPassword` from the environment, empty otherwise (S1, [operations § Secrets](operations.md#secrets)); **sample** values of these settings in `appsettings.json` and `docker-compose.demo.yml` only (that of `BindPassword` in `appsettings.json`, the demo having the service account of its own directory), of the `features` container token (`Features:Token`, `FEATURES_TOKEN`) in `docker-compose.demo.yml` only; outside development, the API **refuses to start** with them (the `features` container too, with its sample token), with a JWT key of fewer than 64 characters or with an empty `BindPassword`, which would make an anonymous bind (S7), except in demo mode (`Security:AllowSampleSecrets`, warning in the log) | Docker secrets or injected environment variables, random JWT key ≥ 64 characters, random vault key ≥ 32 characters set before the first credential |
| LDAP | ✅ LDAPS (636) supported, with the directory's authority (`Ldap:CaCertificatePath`); certificate and name validation never turned off ([operations § LDAPS](operations.md#ldaps)). By default `UseSsl: false`, port 389: users' passwords in clear text on the network | `UseSsl: true`, port 636 |
| Transport | ✅ `docker-compose.https.yml`: TLS reverse proxy (Caddy), only 80 (redirection) and 443 published ([operations § HTTPS](operations.md#https)). By default, HTTP on port 80 | Start with this file |
| CORS | ✅ No external origin by default; `Cors:AllowedOrigins` lists them, without a cookie (S3) | Leave empty if the frontend goes through nginx (same origin) |
| Exposure | API and Swagger published on 8080 | API reachable only through nginx; Swagger turned off in production |
| Token in the browser | ✅ `HttpOnly` cookie, `SameSite=Strict`, anti-CSRF header, CSP served by nginx ([ADR-0018](../decisions/adr-0018-token-in-httponly-cookie-and-csp.md)); not `Secure` over HTTP only | HTTPS ([S2](operations.md#https)) for a `Secure` cookie |
| Revocation | None before expiry | Short lifetime and/or check of AD membership |
| Sign-in attempts | No rate limiting | Limiting per IP and per account |

**Dependencies** — check: `dotnet list package --vulnerable --include-transitive`
(backend) and `npm audit` (frontend). Fixed on 2026-10-06 (`8f918a1`):
`Microsoft.Extensions.Caching.Memory` 8.0.0, pulled in by EF Core 8.0.8
([GHSA-qj66-m88j-hmgj](https://github.com/advisories/GHSA-qj66-m88j-hmgj), high severity);
move to EF Core and JwtBearer 8.0.31, Npgsql EF 8.0.11. No vulnerability
left on the API.

Frontend, fixed on 2026-10-06: 16 alerts, 2 of them critical (tinypool, code execution
through prototype pollution). Move to Vite 6.4, Vitest 4.1 and react-router 7.18; the
transitive dependencies (postcss, esbuild, browserslist, source-map-js) follow.
`npm audit`: 0 vulnerabilities.

Fixed on 2026-12-10: `Microsoft.Bcl.Cryptography` 10.0.2, pulled in by `Microsoft.IdentityModel.Tokens`
(JwtBearer), affected by a .NET denial of service up to 10.0.15
([CVE-2026-128145](https://github.com/advisories/GHSA-jhxf-6qff-p2jg), high severity); pinned to 10.0.16 in
the API project ([#552](https://github.com/chrraj7/S-Aloha/pull/552)). The same advisory targets the .NET runtime up to
10.0.15: the images follow the `10.0` tag of `mcr.microsoft.com/dotnet/aspnet`, moved to 10.0.16 the same day.
Affected versions and what to do: [fixed vulnerabilities](#fixed-vulnerabilities).

Upgrade of 2026-12-11: .NET 11 (11.0.1, supported until November 2028, like .NET 10) — EF Core, JwtBearer and
`Microsoft.Bcl.Cryptography` 11.0.1, Npgsql EF 11.0.0, Swashbuckle 11.0, MailKit 5.1 — and Node.js 26 (LTS) for
building the frontend, jsdom 31. The pinning of `System.Security.Cryptography.Pkcs` is removed: in
.NET 11 the library comes from the runtime, so from the `aspnet:11.0` image, fixed with it. `dotnet list package
--vulnerable --include-transitive` and `npm audit`: 0 vulnerabilities.

Upgrade of 2026-10-16: .NET 10 (LTS) — EF Core and JwtBearer 10.0.13, Npgsql EF 10.0.3,
Swashbuckle 10.3, Novell LDAP 4.0 — and React 19, Vite 8, Vitest 5. `dotnet list package
--vulnerable --include-transitive` and `npm audit`: 0 vulnerabilities.

Since 2026-11-18, the frontend audit goes through
[`scripts/check-audit-npm.py`](../../scripts/check-audit-npm.py): two `npm audit` runs, all
dependencies and the shipped package alone (`--omit=dev`). A high or critical advisory on the shipped package
always blocks; on the build and test tooling, it blocks except for a **dated exception**,
one advisory (GHSA) per exception, written in the script and therefore subject to the
`outillage` label. An exception waits for a fixed version; once expired, it blocks again.

No exception in progress. The last one, GHSA-fc5q-39xc-vjpf (picomatch ≤ 4.0.7, pulled in by vite
and vitest), was removed on 2026-11-24: GitHub withdrew the advisory on 2026-11-18, and the
script flagged it as no longer relevant.

## Fixed vulnerabilities

The vulnerabilities of S-Aloha and those of its dependencies that affect a published version. Only the `main` branch
receives the fixes ([SECURITY.md](../../SECURITY.md)); a published version carries them at its release.

| Date | Advisory | Component | Severity | Affected versions | Fixed in | For the operator |
|---|---|---|---|---|---|---|
| 2026-12-10 | [CVE-2026-128145](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) (.NET denial of service) | API dependency `Microsoft.Bcl.Cryptography` 10.0.2 (token validation) and .NET runtime 10.0.15 of the images | High | v1.0.0, v1.1.0 (published images) | **v1.1.1** (2026-12-10, patch release taken from v1.1.0); `main` of the same day ([#552](https://github.com/chrraj7/S-Aloha/pull/552)) and `edge` images built since | Move to v1.1.1: `docker compose pull` then `up -d`; an installation built from the sources rebuilds its images |
| 2026-12-05 | [GHSA-56wm-r36c-2wc6](https://github.com/chrraj7/S-Aloha/security/advisories/GHSA-56wm-r36c-2wc6) (advisory published on 2026-12-07) | Discovery vault: a perimeter manager could have a vault credential sent to a host they control ([CFG-46](practices/service-configuration-management.md#5-business-rules)) | Medium | v1.0.0 | v1.1.0 | Move to v1.1.0, then review the target of the scan jobs that use a vault credential and replace the secret of any credential used by a doubtful job |

## Repository controls

Settings of the public GitHub repository, in place since 2026-10-06:

| Control | Effect |
|---|---|
| Private vulnerability reporting | Vulnerabilities arrive outside the public issues ([SECURITY.md](../../SECURITY.md)) |
| Secret scanning + push protection | A push containing a recognised secret is refused |
| Dependabot (alerts, fixes, versions) | Alert and fix PR as soon as an advisory affects a dependency; grouped weekly updates (npm, NuGet, Docker, Docker Compose, Actions); a minor or patch update merges by itself, CI green, a major one stays manual: the type is the one Dependabot writes for each dependency in its commits, and a PR touched up by someone else, or a missing or unknown type, also stays manual ([`dependabot.yml`](../../.github/workflows/dependabot.yml), detailed decision in the run summary); “Suivi Dependabot” ([`dependabot-suivi.yml`](../../.github/workflows/dependabot-suivi.yml), every 6 h) then deletes its branch and starts the CI of `main`, which the merge by the workflow's token does not trigger |
| CodeQL ([`codeql.yml`](../../.github/workflows/codeql.yml)) | Static analysis of the workflows, of C# (compiled for the analysis: without a build, fewer than 85% of the types and calls were resolved) and of JavaScript on each pull request to `main` or `pub/en` (forks included), each push to these branches and each week; a PR to `main` without a CodeQL result cannot be merged |
| CI ([architecture § Continuous integration](architecture.md#continuous-integration)) | Tests, build, dependency audit, documentation health |
| Proof and guards | A PR proves its change by a test that fails without it; it can neither remove nor disable a test, nor modify the verification tooling without the maintainer's agreement; its risk class is computed from its paths |
| Review of dependencies and workflows | An added dependency that is vulnerable (high, critical) or under an incompatible licence is refused; workflows analysed by actionlint and zizmor |
| Safety net after merge | Red CI on `main` → a `main-rouge` issue with the revert command |
| Rules of `main` | No deletion or force push; every modification goes through a pull request, green CI (DCO and acceptance included) and linear history. No exemption, administrators included |
| Actions | Only the actions published by GitHub; read-only token; workflows of an external contributor's first contribution subject to approval |

First CodeQL analysis: one alert, `cs/log-forging` (medium severity). The identifier
entered at sign-in was logged as it was when LDAP failed: line feeds
allowed inserting fake lines into the log. They are removed before
logging (`backend/Core/Auth/LdapService.cs`).

Not available without GitHub Advanced Security: detection of secrets beyond known
providers and validity checking of detected secrets.
