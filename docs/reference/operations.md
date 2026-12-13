# ⚙️ Operations

> Install, configure, upgrade.

<sub>[← Documentation](../readme.md) · [Product](product.md) · [Business rules](business-rules.md) · [Architecture](architecture.md) · [Database](database.md) · [Frontend](frontend.md) · [Operations](operations.md) · [Security](security.md) · [Glossary](glossary.md)</sub>

## Quick start

```bash
# 1. Adapt the AD configuration in docker-compose.yml (api service, environment section)
# 2. Provide the secrets, outside the repository (§ Secrets below)
# 3. Start
docker compose --env-file /etc/s-aloha/secrets.env up -d --build
# 4. Open http://localhost  (API + Swagger: http://localhost:8080/swagger)
```

### Secrets

`docker-compose.yml` contains **no secret** (S1): the PostgreSQL password, the JWT
key, the vault key and the password of the directory's service account are read from the
environment there, and are an empty string otherwise.

| Variable | Used for | Without it |
|---|---|---|
| `POSTGRES_PASSWORD` | password of the database (`db` service) and of the API's connection string | PostgreSQL refuses to start |
| `JWT_KEY` | `Jwt__Key`, 64 characters at least | the API refuses to start (S7) |
| `LDAP_BIND_PASSWORD` | `Ldap__BindPassword`, password of the directory's service account (`Ldap__BindUser`) | the API refuses to start (S7): a bind without a password would be anonymous |
| `DISCOVERY_VAULT_KEY` | `Discovery__VaultKey`, 32 characters at least, to set before the first credential and then never change | the API starts, but the vault refuses to save a credential, an SMTP password or an S3 key (“Credentials vault not configured”) |
| `FEATURES_TOKEN` | `Features__Token` of the API and of the `features` container, the same on both sides, 32 characters at least; only with the `fonctionnalites` profile ([§ Optional features](#optional-features)) | the container refuses every call: assisted triage and assisted CMDB unavailable |

Provide them through an environment file **outside the repository**, readable by the operator only
(`--env-file`), or through the variables of the shell that runs `docker compose`:

```bash
install -d -m 700 /etc/s-aloha
install -m 600 /dev/null /etc/s-aloha/secrets.env
{
  echo "POSTGRES_PASSWORD=$(openssl rand -hex 24)"
  echo "JWT_KEY=$(openssl rand -hex 48)"
  echo "DISCOVERY_VAULT_KEY=$(openssl rand -hex 32)"
} >> /etc/s-aloha/secrets.env
```

Add `LDAP_BIND_PASSWORD=…` to it, the password of the service account created in the directory:
that one is not generated here.

The password goes into a connection string: no `;` and no quotation mark (the hexadecimal output
of `openssl rand -hex` is fine). An existing installation keeps its database
password: PostgreSQL only reads it when the `pgdata` volume is created.

Compose project `s-aloha`, four services, plus three optional ones (`garage`, `features`, `mcp`):

| Service | Image / build | Exposed port | Role |
|---|---|---|---|
| `db` | `pgvector/pgvector:0.8.7-pg16` | — | `saloha` database (PostgreSQL 16 and the `vector` extension, [ADR-0022](../decisions/adr-0022-pgvector-similarity-in-postgresql.md)), persistent `pgdata` volume, `pg_isready` healthcheck |
| `api` | `backend/Dockerfile` (.NET 11 SDK → ASP.NET 11 runtime, `SAloha.Api.dll`) | 8080 | REST API + Swagger; starts when `db` is healthy; healthcheck on `/health/ready` ([§ Health](#health-and-version)) |
| `web` | `frontend/Dockerfile` (node → nginx) | 80 | React build; proxies `/api/` to `api:8080` (`frontend/nginx.conf`); answers 404 on `/internal/…` (OPT-11) |
| `embeddings` | `ollama/ollama:0.40.20` | — (internal network) | `bge-m3` model for hybrid search; `ollama` volume; 3 GB memory cap; optional ([§ Search](#search)) |
| `garage` | `dxflrs/garage:v2.6.0` | — (internal network) | S3 object storage for the attachments; started only with the `pieces-jointes` profile; configuration `garage/garage.toml`, `garage-meta` and `garage-data` volumes ([§ Attachments and emails](#attachments-and-emails)) |
| `mcp` | `features/SAloha.Mcp/Dockerfile` (.NET 11 SDK → ASP.NET 11 runtime, `SAloha.Mcp.dll`) | — (internal network) | Read-only MCP server; started only with the `mcp` profile; nginx forwards `/mcp` to it, it calls the API's public port `api:8080`; no database, no secret; healthcheck on `/health`, without a token ([§ Optional features](#optional-features)) |
| `features` | `features/SAloha.Features/Dockerfile` (.NET 11 SDK → ASP.NET 11 runtime, `SAloha.Features.dll`) | — (internal network) | Optional features outside the API (assisted ticket triage, assisted CMDB); started only with the `fonctionnalites` profile; reaches the API on its internal port `api:8081`, never published; healthcheck on `/health`, with the token ([§ Optional features](#optional-features)) |

The `.dockerignore` files of `backend/`, `frontend/` and `features/SAloha.Features/` limit the build context to the
sources: neither the workstation's `bin/`, `obj/` nor `node_modules/`, `dist/` enter the images,
which restore and build everything themselves.

## Demo mode

To try S-Aloha **without Active Directory** ([ADR-0009](../decisions/adr-0009-public-demo-mode.md)):

```bash
docker compose -f docker-compose.yml -f docker-compose.demo.yml up -d           # published images
docker compose -f docker-compose.yml -f docker-compose.demo.yml up -d --build   # from the sources
```

Demo mode is public: `docker-compose.demo.yml` carries the sample JWT key, vault
key and database password (absent from `docker-compose.yml`, S1), and declares it (`Security__AllowSampleSecrets: "true"`, warning in the API's log). Outside
demo mode, the API refuses to start with these values (S7).

`docker-compose.demo.yml` adds the `annuaire` service, a Samba AD domain controller
built from `demo/annuaire/` (domain `SALOHA.LAN`, base `DC=saloha,DC=lan`), and connects the API
to it. At first start, the directory creates the three S-Aloha groups, the service account
`svc-saloha` and one account per role:

| Account | Password | Group | Role |
|---|---|---|---|
| `demo.admin` | `Demo-Admin-2026` | `GRP-SALOHA-ADMINS` | Admin |
| `demo.manager` | `Demo-Manager-2026` | `GRP-SALOHA-MANAGERS` | Manager |
| `demo.user` | `Demo-User-2026` | `GRP-SALOHA-USERS` | User |

- First start: about one minute, the time to provision the domain; the API
  waits until the directory is ready.
- **Sample data**: the one-off `donnees` service loads, through the API, a fictitious and
  linked data set (`demo/donnees/charger.py`): five services and four SLAs (one of them in
  draft), nine CIs and their relations, seven incidents in every status including a
  major one, four problems (known error with a 5 Whys analysis and RACI actions, one of them
  overdue, Ishikawa analysis in progress, closed problem), four changes (successful,
  scheduled, assessed, standard taken from a catalogue template), three requests, four published articles, three
  improvements. Since 2026-12-11, it also loads what the presentation highlights:
  **resilience** (target RTO and RPO of three services, two CIs of type Data and their
  relations, nine rebuild sheets, four restore tests, one failed and one
  more than 12 months old), a **NIS 2 self-assessment** three-fifths filled in, a
  **security incident** and its **regulatory notification** to ANSSI, to be submitted, and two
  **projects** (Scrum with a sprint, Kanban). It does nothing if problems already exist. All the creation
  dates are those of the load: reporting's MTTRs are therefore 0 on a new
  stack. The data is in English (English edition).
- **Assisted ticket triage**: in demo mode, the `features` container starts automatically
  (Docker Compose 2.24 or later, to lift its profile) and the loader turns triage on as soon as the
  container answers. It also loads the triage test set (`demo/donnees/tri-assiste.json`):
  32 resolved incidents, with category, service and group, which serve as neighbours, then a
  probable outage of four open incidents on remote access. The “Probable outage”
  banner and the managers' notification can therefore be seen from the first start, as can
  the “Suggestions” box when an incident is entered. Without the container, triage stays turned off.
  The assisted CMDB and the MCP server stay turned off.
- The directory is kept in the `annuaire` volume; `docker compose … down -v` starts again
  from a new domain.
- The directory container is **privileged**, the passwords are **public** and the
  LDAP is not encrypted: **never in production**.

## Versions and images

Versions follow [semantic versioning](https://semver.org/) (`vMAJOR.MINOR.PATCH`).
The first published version is **v1.0.0**, stable (2026-11-24), the next one **v1.1.0**
(CFG-46 security fix, page contents reviewed), then **v1.1.1**, a patch release (2026-12-10,
CVE-2026-128145: an API dependency and the .NET runtime), taken from v1.1.0 on the `pub/1.1` branch; the pre-releases 0.1.0 and
0.2.0 were withdrawn on 2026-10-23, their images on 2026-10-24. The images are published on
the GitHub registry by `scripts/publier-images.sh`:

- **`edge`** — the state of `main`, at each merge, once the CI is green (*Images edge* job
  of `.github/workflows/ci.yml`): version shown `0.0.0-edge`, commit in Administration ›
  Health and in the `org.opencontainers.image.revision` label; to try what is
  coming (`S_ALOHA_VERSION=edge`);
- **`edge-en`** — the state of `pub/en`, the English edition, at each merge into that branch, once
  its CI is green (same job): version shown `0.0.0-edge-en` (`S_ALOHA_VERSION=edge-en`);
- **`vX.Y.Z` and `latest`** — at each `vX.Y.Z` tag pushed by the maintainer
  (`.github/workflows/publication.yml`; three numbers, without a suffix; creating `v*`
  tags is reserved for the repository's administrators); `latest`, the highest published version,
  is the **default of the compose files** since v1.0.0: a patch release of an older series
  publishes its tag without moving `latest` back.

The English edition has its development images, `edge-en`; `latest` and the versions are those of
the French edition. To build the English edition from the sources of `pub/en` instead, add `--build`
(for instance with `S_ALOHA_VERSION=en`).

The **inventory agent**, installed on the workstations and not in the compose file, is published differently:
when each release is published, `.github/workflows/agent.yml` attaches its
Windows x64 and Linux x64 archives, `SHA256SUMS` and a provenance attestation (CFG-64;
download, verification and installation: [inventory agent](inventory-agent.md#6-installation-and-commands)).

| Image | Content |
|---|---|
| `ghcr.io/chrraj7/s-aloha-api` | ASP.NET Core API |
| `ghcr.io/chrraj7/s-aloha-web` | Interface served by nginx |
| `ghcr.io/chrraj7/s-aloha-annuaire-demo` | Samba AD directory of the demo mode |
| `ghcr.io/chrraj7/s-aloha-mcp` | Read-only MCP server, outside the API; port 8080 on the compose network only, forwarded by nginx on `/mcp`, unprivileged user ([MCP server](mcp-server.md)) |
| `ghcr.io/chrraj7/s-aloha-features` | Container of the optional features (assisted ticket triage, assisted CMDB), outside the API; port 8080 on the compose network only, unprivileged user ([optional features](optional-features.md#7-operations)) |

The compose files reference these images: `docker compose up -d` downloads them (`latest`),
`docker compose pull` updates them, `--build` builds them from the sources. To pin
a version: `S_ALOHA_VERSION=v1.1.1 docker compose up -d`. Release notes:
[releases](https://github.com/chrraj7/S-Aloha/releases).

## Configuration

The default configuration is in `backend/appsettings.json`. The compose file's **environment
variables** take precedence (separator `__`): `Ldap__Host`, `Jwt__Key`,
`ConnectionStrings__Default`…

| Key | Default | Role |
|---|---|---|
| `ConnectionStrings:Default` | `Host=db;Database=saloha;Username=saloha;…` | PostgreSQL connection; the compose file puts `POSTGRES_PASSWORD` in it ([§ Secrets](#secrets)) |
| `Database:MigrateOnStartup` | `true` | Migrations applied when the API starts; `false`: left to a deployment step (`--migrate`), and the API refuses to start if any remain ([§ Schema changes](#schema-changes)) |
| `Ldap:Host`, `Ldap:Port`, `Ldap:UseSsl` | `dc01.mydomain.local`, `389`, `false` | Domain controller |
| `Ldap:BaseDn` | `DC=mydomain,DC=local` | Search root |
| `Ldap:BindUser`, `Ldap:BindPassword` | `CN=svc-saloha,OU=Services,…` (empty password in the compose file: `LDAP_BIND_PASSWORD`, [§ Secrets](#secrets)) | Service account (read-only is enough); outside development, an empty or sample password prevents startup (S7) |
| `Ldap:UserFilter` | `(&(objectClass=user)(sAMAccountName={0}))` | Looking up the user at sign-in |
| `Ldap:TimeoutSeconds` | `5` | Maximum time to connect to the directory and for each operation; beyond, “Directory unreachable” (503) |
| `Ldap:CaCertificatePath` | empty | PEM file of the authority that issued the domain controller's certificate (LDAPS); empty: the system's certificate store. See [LDAPS](#ldaps) |
| `Ldap:Groups:Admin` / `Manager` / `User` | `GRP-SALOHA-ADMINS` / `-MANAGERS` / `-USERS` | Mapping AD group → role |
| `Jwt:Key` | sample value (empty in the compose file: `JWT_KEY`, [§ Secrets](#secrets)) | HS256 signing key — **to change**: outside development, the sample value or a key of fewer than 64 characters prevents startup (S7) |
| `Jwt:Issuer` | `S-Aloha` | Token issuer |
| `Jwt:Audience` | `S-Aloha` (the issuer if empty) | Token audience, issued and checked (S8) |
| `Cors:AllowedOrigins` | empty | External origins admitted by the API's CORS, without a cookie (S3), e.g. `Cors__AllowedOrigins__0=https://portal.mydomain.local` (a trailing slash is removed, #239); empty: no request from another origin — the provided frontend goes through nginx, same origin |
| `Security:AllowSampleSecrets` | `false` | Outside development, the API refuses to start with the sample values (`Jwt:Key`, `Discovery:VaultKey`, `BindPassword`, database password), a JWT key of fewer than 64 characters or an empty `BindPassword` (S7); `true` only in demo mode |
| `Jwt:ExpiryHours` | `8` | Token validity |
| `Embeddings:Url` | empty (`http://embeddings:11434` in the compose file) | Embeddings service; empty: lexical search only |
| `Embeddings:Model` | `bge-m3` | Embeddings model |
| `Features:Url` | empty | Address of the `features` container of the optional features (empty in the compose file: `FEATURES_URL`, `http://features:8080` with the `fonctionnalites` profile); empty: assisted triage and assisted CMDB unavailable, and the Health page does not look for the container ([optional features](optional-features.md), OPT-01) |
| `Features:Token` | empty | Token of the `features` container, the same on both sides, 32 characters at least (OPT-10); provided outside the repository, like the other secrets (`FEATURES_TOKEN`, [§ Secrets](#secrets)); outside development, the demo's sample token prevents the API and the container from starting (S7) |
| `Features:InternalPort` | `8081` | Internal port of the `/internal/…` routes (OPT-11); the image opens it through `ASPNETCORE_HTTP_PORTS=8080;8081`; never to be published; `0`: internal routes turned off |
| `Features:EventRetentionDays` | `7` | Retention of the optional features' event feed; daily purge (OPT-12) |
| `Features:LanguageModelCallRetentionDays` | `90` | Retention of the traces of the calls to the language model; daily purge (OPT-27) |
| `AssistedCmdb:MaxItems` | `500` | Assisted CMDB: operations cap, CIs at most per analysis, selection or whole perimeter (CMA-01); the Admin sets the limit below it (CMA-12) |
| `AssistedCmdb:StaleMinutes` | `30` | Assisted CMDB: without a report from the container for this delay, an active analysis is interrupted (CMA-01) |
| `Mcp:Url` | empty | Address of the `mcp` container (MCP server); empty: MCP server unavailable (step 6 of work stream F14) |
| `Audit:RetentionYears` | `3` | Retention of the audit log; daily purge of the older lines (SOC-20) |
| `Notifications:IntervalMinutes` | `15` | Interval of the dated notifications run ([SOC-21](business-rules.md#8-notifications)); `0`: never. An Admin can trigger it: `POST /api/notifications/run` |
| `Search:MinSimilarity` | `0.47` | Cosine similarity floor, calibrated ([RAG-07](search.md), RAG-10) |
| `Logging:Format` | empty | Log format: `json` (one JSON line per event) or `text`; empty: JSON outside development ([ADR-0017](../decisions/adr-0017-observability-json-log-and-opentelemetry.md)) |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | empty | OpenTelemetry collector (OTLP); empty: no trace or metric exported |
| `Admin:LastLoginRetentionMonths` | `13` | Retention of an inactive account's last sign-in date (ADM-12); daily purge |
| `Discovery:VaultKey` | sample value (empty in the compose file: `DISCOVERY_VAULT_KEY`, [§ Secrets](#secrets)) | Key of the discovery credentials vault (32 characters at least) — **to change before the first credential, then never again** ([CFG-45](practices/service-configuration-management.md)); outside development, the sample value prevents startup (S7) |
| `Discovery:IntervalMinutes` | `5` | Run of the due scan jobs; `0`: manual starts only |
| `Discovery:MaxConcurrency` | `10` | Hosts probed at once by a job ([CFG-46](practices/service-configuration-management.md)) |
| `Discovery:JobTimeoutMinutes` | `30` | Maximum duration of a scan |
| `Discovery:TimeZone` | `Europe/Paris` | Initial value of the organisation's time zone, taken once, at the first start that creates its settings ([ORG-10](organisation.md)). Afterwards, the scan windows follow the time zone set in Administration › Organisation ([ORG-17](organisation.md)); changing the variable no longer changes anything |
| `Discovery:AutoReconcile` | `true` | Automatic matching of the safe assets (score ≥ 80, [CFG-41](practices/service-configuration-management.md)) |

## Active Directory

```json
"Ldap": {
  "Host": "dc01.mydomain.local",
  "Port": 389,
  "UseSsl": false,
  "BaseDn": "DC=mydomain,DC=local",
  "BindUser": "CN=svc-saloha,OU=Services,DC=mydomain,DC=local",
  "BindPassword": "***",
  "Groups": {
    "Admin":   "GRP-SALOHA-ADMINS",
    "Manager": "GRP-SALOHA-MANAGERS",
    "User":    "GRP-SALOHA-USERS"
  }
}
```

- Create the three groups in AD (or map existing groups) and put the
  users in them. **A user outside these groups cannot sign in.**
- Roles and rights: [`business-rules.md`](business-rules.md#1-roles-and-rights).
- In production: `UseSsl: true` and port **636** (LDAPS), see below. With plain LDAP (389),
  each user's password travels **in clear text** between the API and the directory.

### LDAPS

A domain controller answers in LDAPS as soon as it carries a valid server certificate, for
example issued by Active Directory Certificate Services (auto-enrolment).
S-Aloha checks this certificate: chain, validity and **server name**. Validation is
never turned off.

1. **The name**: `Ldap:Host` must be a name present in the certificate (usually the
   controller's full name, `dc01.mydomain.local`), not its IP address.
2. **The authority**: that of an enterprise AD is unknown to the container. Export its
   root certificate (on a domain workstation: `certutil -ca.cert authority.cer`, or the
   certificate services console), convert it to PEM, and give it to the API:

   ```bash
   openssl x509 -inform der -in authority.cer -out directory-authority.pem   # binary .cer (DER)
   # A PEM file can gather several authorities (root and intermediate).
   chmod 644 directory-authority.pem
   ```

   ```yaml
   # docker-compose.ldaps.yml, to add to the others: docker compose -f docker-compose.yml -f docker-compose.ldaps.yml up -d
   services:
     api:
       environment:
         Ldap__Port: "636"
         Ldap__UseSsl: "true"
         Ldap__CaCertificatePath: "/etc/saloha/directory-authority.pem"
       volumes:
         - ./directory-authority.pem:/etc/saloha/directory-authority.pem:ro
   ```

   The server's chain must lead to an authority of this file, and its certificate carry
   the “server authentication” usage (“Domain Controller” or “Kerberos
   Authentication” template of the certificate services), as the system's validation requires. Its
   revocation is not checked (an internal directory often has neither a revocation list nor a
   reachable OCSP).
   The same setting serves for sign-in and for Active Directory discovery.
3. **Check** from the S-Aloha machine, before restarting:

   ```bash
   openssl s_client -connect dc01.mydomain.local:636 -CAfile directory-authority.pem </dev/null | grep "Verify return code"
   # expected: Verify return code: 0 (ok)
   ```

File not found or without a certificate: the error says so in the API's log (“Ldap:CaCertificatePath …”) and
sign-in answers “Directory unreachable”. Certificate refused: same answer, with the TLS
cause in the log; check the name, the authority and the dates.


## Upgrading an installation older than S-Aloha

The renaming of 2026-10-06 ([ADR-0003](../decisions/adr-0003-modular-platform-by-itil-practice.md))
changes the **default** values. An existing installation that takes the new
configuration as it is **will find neither its database nor its users**:

| Item | Before | After | What to do |
|---|---|---|---|
| PostgreSQL database / user | `problemdb` / `problem` | `saloha` / `saloha` | Keep the old string through `ConnectionStrings__Default` and `POSTGRES_*`, **or** export then reimport (`pg_dump` / `psql`) |
| Compose project | folder name | `s-aloha` | The `pgdata` volume takes the project's prefix: the old volume is not mounted. Copy it or declare it `external` |
| AD groups | `GRP-PROBLEM-*` | `GRP-SALOHA-*` | Rename the groups or override `Ldap__Groups__*` |
| Service account | `svc-problemapp` | `svc-saloha` | Override `Ldap__BindUser` or create the account |
| JWT issuer | `ProblemMgmt` | `S-Aloha` | Nothing: the current sessions expire, sign in again |

Before any upgrade: back up the database (`docker compose exec db pg_dump -U <user> <database>`).

## NIS 2 framework

The [NIS 2 compliance](practices/nis2-compliance.md) practice ships the **structure** of the
French Cyber Framework (objectives, requirement codes, themes, targets), aligned in the
database at each start. The **text** of the requirements is not provided
([ADR-0012](../decisions/adr-0012-nis2-framework-versioned-structure-imported-text.md)):
the administrator imports it, once, from the document published by ANSSI, under their
responsibility with regard to ANSSI's terms of use.

1. Extract from the document a two-column table: requirement identifier (header
   “Référence” or “Code”, e.g. `5.B.4-EI/EE`) and text (“Contenu” or “Texte”); the
   other columns are ignored.
2. Save as CSV, `;` or `,` separator, UTF-8 (BOM accepted); a text over several
   lines must be between quotation marks.
3. **Settings › NIS 2 framework** (Admin): import the file, then read the
   report (requirements updated, unchanged, unknown codes, requirements still without text).

**At installation, the database does not contain the text**: as long as it is not imported, the
questionnaire shows the identifier and the ISO measures of each requirement, with a message
that points to this import page.

A new import updates the texts present in the file and leaves the others
untouched; an S-Aloha upgrade never touches the imported text.

## Search

Hybrid search ([search](search.md), [ADR-0013](../decisions/adr-0013-hybrid-search-separate-embeddings-service.md))
relies on the compose file's **`embeddings`** service: Ollama and the `bge-m3` model,
reachable by the API on the internal network (`http://embeddings:11434`), **no port
published**.

- **First start**: `docker compose up` downloads the `ollama/ollama:0.40.20` image then
  the `bge-m3` model (**about 1.2 GB**) into the `ollama` volume; the next starts
  reuse it. Plan for the disk space and 3 GB of memory (`mem_limit`).
- **The API does not wait for the service**: as long as the model is not ready, search is
  lexical; the missing vectors are computed as soon as the service answers.
- **Without semantic search**: empty `Embeddings__Url` in the `api` service's environment
  and do not start the service: `docker compose up -d db api web`. Search
  stays lexical (PostgreSQL full text), without an error.
- **pgvector** ([ADR-0022](../decisions/adr-0022-pgvector-similarity-in-postgresql.md)): the
  vectors' similarity is computed by PostgreSQL (`vector` extension, HNSW index),
  no longer in the API's memory. An external or managed PostgreSQL must offer the `vector`
  extension in version **0.8.0 or later**: without it, the `Pgvector` migration fails at
  startup; with an older version, search stays lexical (the vector query
  is logged as a warning).
- **Moving from a database created with `postgres:16-alpine`** to the pgvector image (Debian): text
  sorting differs between the two C libraries, the text indexes are no longer reliable.
  The safest: `docker compose exec db pg_dump -U saloha -Fc saloha > saloha.dump`, stop,
  delete the `pgdata` volume, start `db` with the new image, then
  `docker compose exec -T db pg_restore -U saloha -d saloha --clean --if-exists < saloha.dump`.
  Otherwise, in place: change the image, start `db` alone, then
  `docker compose exec db psql -U saloha -d saloha -c 'REINDEX DATABASE saloha'` before the API.
- **Rebuild the index** (Administration › Search index, or
  `POST /api/search/reindex`) after a **database restore** or a **change of
  model**: the index is derived, it is rebuilt entirely from the records.

## Health and version

**Probes** (O1), without a token, for Docker and Kubernetes:

| Route | Answers 200 when | Otherwise |
|---|---|---|
| `GET /health/live` | the process serves requests (liveness: `livenessProbe`) | no answer |
| `GET /health/ready` | the database answers too (readiness: `readinessProbe`) | 503 |

The body is limited to the state (`Healthy`, `Unhealthy`): no host, no version, no error
message. The directory and the embeddings service do not count for readiness: the API
serves without them (sign-in refused with 503, search by words). In `docker-compose.yml`, the
`api` service's healthcheck calls `/health/ready` through `bash` (the ASP.NET image has neither `curl`
nor `wget`).

**Administration › Health** (Admin) checks on request the database (and the pending
migrations), the directory (service account bind), the embeddings service, the discovery
vault, the background jobs' runs and the SLA deadline catch-up at startup,
and shows the deployed version. The version and the
commit are given when the API image is built by the publication workflow (`--build-arg
VERSION`, `COMMIT`); an image built by hand shows `0.0.0-dev`.

## Log and traces

- **Log** on standard output, as **JSON** outside development (`Logging:Format`):
  UTC timestamp, level, category, message, exception, and the request's `TraceId` and `SpanId`
  scopes. It can be read as it is with `docker compose logs api`, `kubectl logs` or a
  collector (Loki, ELK). No password, token or vault secret appears in it.
- **Correlation**: each API response carries the `traceparent` header (W3C); its
  second segment is the `TraceId` of the log lines of the same request. An incident
  reported by a user (browser developer tools, Network tab) can thus be found
  in the log.
- **OpenTelemetry** (optional): set `OTEL_EXPORTER_OTLP_ENDPOINT` (e.g.
  `http://otel-collector:4317`) and, if needed, `OTEL_SERVICE_NAME` (default `s-aloha-api`) and
  the other standard `OTEL_*` variables. The API then exports its **traces** (HTTP requests,
  outbound HTTP calls including embeddings, PostgreSQL, directory connections, discovery
  jobs) and its **metrics** (HTTP, `saloha.directory.login.duration`,
  `saloha.discovery.runs`, `saloha.discovery.assets`, `saloha.notifications`). The values
  of the query string are masked in the HTTP traces.

## HTTPS

Without HTTPS, the AD password and the session cookie travel in clear text: to set up
before any real use. `docker-compose.https.yml` puts a
[Caddy](https://caddyserver.com/) reverse proxy in front of S-Aloha; it only publishes ports 80
(redirection to HTTPS) and 443, and removes the publication of ports 80 of the `web` service and 8080
of the API:

```bash
S_ALOHA_HOST=saloha.mydomain.local \
  docker compose -f docker-compose.yml -f docker-compose.https.yml up -d
```

`S_ALOHA_HOST` is the name under which S-Aloha is opened (default: `localhost`); it must
resolve to this server. `S_ALOHA_TLS` chooses where the certificate comes from (environment
variable or `.env` file):

| `S_ALOHA_TLS` | Certificate | To do |
|---|---|---|
| `internal` (default) | Caddy's internal authority | Have its root certificate trusted by the workstations: `docker compose exec caddy cat /data/caddy/pki/authorities/local/root.crt` |
| `address@example.org` | Let's Encrypt, automatic | Public name, ports 80 and 443 reachable from the Internet |
| `/certs/server.pem /certs/key.pem` | Your own (company authority) | Put both files in `https/certs/` (never committed) |

The session cookie becomes `Secure` (see below). Another reverse proxy (Traefik,
nginx, Kubernetes ingress) also works, if it passes on `X-Forwarded-Proto: https`. After a
change of certificate, `docker compose restart caddy`. Caddy's files
(issued certificates, internal authority) live in the `caddy-data` volume: back it up with the
other volumes.

**Inventory agents**: the `/api/agent/…` routes (enrolment and reports, without a session) only
serve the organisation's network, on site or through its VPN
([ADR-0026](../decisions/adr-0026-nomadic-inventory-agent.md)). An installation whose
reverse proxy is reachable from the Internet (Let's Encrypt above) keeps them away from it, for
example by refusing `/api/agent/` to outside addresses. The agent only accepts HTTPS: a
certificate from an internal authority is provided at its installation (`--ca`, `-CaFile`).
Installation on the workstations, configuration, log and troubleshooting:
[Inventory agent](inventory-agent.md).

## Session and HTTPS

The session token lives in an `HttpOnly` cookie set by the API ([ADR-0018](../decisions/adr-0018-token-in-httponly-cookie-and-csp.md)).
It is only `Secure` if the request arrives over HTTPS: behind a TLS reverse proxy, the proxy
passes on `X-Forwarded-Proto: https`; the `web` service's nginx forwards the header received from the upstream
proxy (Traefik, ingress), or its own scheme otherwise. Over plain HTTP
(evaluation), the session works, but the cookie travels in clear text: HTTPS remains required in
production ([HTTPS](#https)). A script that calls the API signs in with `"returnToken": true` and sends
the token received as `Authorization: Bearer` (example: `demo/donnees/charger.py`).

The mobile app [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile) does the same. It targets the address given by
`EXPO_PUBLIC_API_URL`, to which it adds `/api`: in production, the interface's HTTPS
address (nginx forwards `/api/`), for example `https://saloha.example.org`; the default
value, `http://localhost:8080`, only serves development, against the compose file's API
port. A phone must reach this address from its network (VPN or controlled
exposure); the installation is described in the mobile repository.

## Network discovery

Automatic discovery ([service configuration management § 4.2](practices/service-configuration-management.md#42-discovery-and-staging-area))
runs **in the API**, in the background: nothing else to deploy.

- **Network access**: the API must reach the swept networks (ICMP, probe TCP ports, UDP 161
  for SNMP v2c and v3, TCP 22 for SSH, TCP 5986 for WinRM over HTTPS), the hypervisor APIs
  (Proxmox VE 8006, vCenter 443, over HTTPS) and the directory (LDAP 389 or LDAPS 636). A container without ICMP rights only sees
  the hosts that open a port; the MAC address is only known for the hosts on the same segment
  as the API (ARP table).
- **Restraint**: one job at a time, `Discovery:MaxConcurrency` hosts in parallel, networks
  of /24 at most; schedule the jobs in a window outside working hours.
- **Vault**: the `Discovery__VaultKey` key is provided like `Jwt__Key`, through the environment
  or an orchestrator secret, never in the repository. Losing or changing it makes the
  secrets unreadable: they must then be entered again (Settings › Network discovery ›
  Credentials; Administration › Mail and storage for the SMTP password and the S3 secret
  key).
- **Startup**: a scan interrupted by an API stop is marked as failed; a queued scan
  starts again.
- **Discovery accounts**: read-only and without elevation — SSH account without sudo,
  Proxmox token with the PVEAuditor role, vCenter Read-only role, Windows account member of
  “Remote Management Users” (WinRM over HTTPS, port 5986, to turn on on the hosts).
  WinRM authentication is NTLM, provided by .NET itself
  (`System.Net.Security.UseManagedNtlm`, set in the API's `runtimeconfig.json`): no
  GSSAPI library is required in the image. WinRM remains **to be validated on a real Windows**
  ([CFG-57](practices/service-configuration-management.md)).
- **Keys and certificates**: the SSH host key and the self-signed certificate of a hypervisor or
  of a WinRM host are kept at first contact; after a reinstallation, the Admin accepts
  the new key (Settings › Network discovery › Keys and certificates).
- **Vendors (OUI)**: the database is empty at installation; the Admin imports `oui.csv`
  from the IEEE website (Vendors tab) and imports it again to keep it up to date.

## Size of imports

The `web` service's nginx admits request bodies of **16 MB** on `/api/`, and of **101 MB**
on `/api/attachments` (attachments, maximum size settable up to 100 MB)
(`client_max_body_size`), for file imports: OUI registry (≈ 4 MB once
sent, 12 MB admitted by the API) and text of the NIS 2 framework (5 MB). A proxy placed in front
keeps its own limit: ingress-nginx refuses beyond 1 MB by default
(`nginx.ingress.kubernetes.io/proxy-body-size: 16m`, to raise to the size of the attachments);
Traefik imposes none. A size refusal
is shown as “File too large for the server (413)”.

## Optional features

Assisted ticket triage and the assisted CMDB run in the `features` container, outside
the API ([optional features](optional-features.md), ADR-0023). The
container is started with the `fonctionnalites` profile; the API looks for it at `FEATURES_URL`, and
both share `FEATURES_TOKEN`:

```sh
{
  echo "FEATURES_TOKEN=$(openssl rand -hex 32)"
  echo "FEATURES_URL=http://features:8080"
} >> /etc/s-aloha/secrets.env
docker compose --env-file /etc/s-aloha/secrets.env --profile fonctionnalites up -d
```

Then, in **Administration › Optional features**: the container appears
reachable, with the list of what it offers, and the Admin turns on each feature. A
stopped container leaves its features unavailable (Health page: “Degraded”), nothing
else. Without `FEATURES_URL`, the API does not look for it. The container keeps nothing: there is
nothing to back up.

The **MCP server** has its own container, `mcp` ([MCP server](mcp-server.md), ADR-0024), started
with the `mcp` profile; the API looks for it at `MCP_URL`. It has neither a token nor a secret: each
request carries a user's personal token, which it forwards to the API's public port.

```sh
echo "MCP_URL=http://mcp:8080" >> /etc/s-aloha/secrets.env
docker compose --env-file /etc/s-aloha/secrets.env --profile mcp up -d
```

The Admin then turns on the MCP server in **Settings › Administration › Optional features**;
each user creates their token in **Settings › My account › Access tokens**, which shows
the address to give their assistant (`https://<S-Aloha address>/mcp`). nginx forwards `/mcp`
to the container, resolving its name at each request through Docker's DNS (`127.0.0.11`): without
the container, `/mcp` answers 404. Outside Docker Compose (Kubernetes…), adapt the `resolver`
of `frontend/nginx.conf` to the cluster's DNS. A web page from an origin other than
`Cors__AllowedOrigins` (none by default) is refused, clients outside a browser
sending no origin. Limits: `Mcp__CallsPerMinute`, `Mcp__MaxResults`,
`Mcp__MaxTextLength` (60, 20, 2,000).

**Language model of the assisted CMDB**: measured on `qwen2.5:7b` through Ollama, on 16 cores
without a graphics card ([CMA-11](assisted-cmdb.md#3-rules)): 5.1 GB of memory, 6 to 9 minutes
to analyse 55 CIs. A request reaches 3,400 tokens: set the server to a context of
8,192 tokens at least (Ollama: `OLLAMA_CONTEXT_LENGTH=8192`). The model takes the whole
processor during an analysis: do not host it in the embeddings' Ollama, whose search
expects an answer within a few seconds.

## Attachments and emails

Both are set in **Administration › Mail and storage**
([ADR-0020](../decisions/adr-0020-configurable-s3-attachments-and-smtp.md), ADM-60 to
ADM-63), and are tested from the same page. The secrets are encrypted there by the vault key
(`Discovery:VaultKey`), which must therefore be set.

**Attachment storage** — any S3-compatible service works; `docker-compose.yml`
provides a **Garage** node (`pieces-jointes` profile, configuration `garage/garage.toml`):

```sh
export GARAGE_RPC_SECRET=$(openssl rand -hex 32)      # to keep: the same at each start
docker compose --profile pieces-jointes up -d garage
G="docker compose exec garage /garage"
$G layout assign -z dc1 -c 10G $($G status | awk '/HEALTHY NODES/{getline;getline;print $1}')
$G layout apply --version 1
$G bucket create s-aloha
$G key create s-aloha-app                              # shows Key ID and Secret key
$G bucket allow --read --write --owner s-aloha --key s-aloha-app
```

Then, in the console: address `http://garage:3900`, region `garage`, bucket `s-aloha`, the access key
and secret key shown, path-style addressing, “Test the upload”. The bucket is part
of the **backup**, with the database: an attachment whose object is missing can no longer be
downloaded.

**Emails** — the organisation's SMTP (or a relay), its account if needed, the sender
address and the **interface address**, which gives the links to the records. Each user
then chooses, in “My preferences”, to receive their notifications as they come or
as a daily digest (SOC-22); sending follows the periodic run (`Notifications:IntervalMinutes`).

## Startup log

Npgsql 10 tries GSS encryption by default, and therefore the `libgssapi_krb5` library,
absent from the image: the API turns it off (`GSS Encryption Mode=Disable`) unless the connection
string sets it, so that the log stays entirely JSON.

## Licence and source code

S-Aloha is under the **AGPLv3** ([ADR-0006](../decisions/adr-0006-agplv3-licence.md)).
The interface shows a “Source code · AGPLv3” link (sign-in page, foot of the side
bar) to the original repository.

**If you modify S-Aloha** and make it available to your users, section 13
of the licence requires you to offer them the source code of *your* version. Publish it
(public repository or internal one accessible to the users) and point the link to it at build time:

```yaml
# docker-compose.yml, web service
web:
  build:
    context: ./frontend
    args:
      VITE_SOURCE_URL: "https://git.my-organisation.org/it/s-aloha"
```

Without modifying the code, no action is needed.

## Changing the DBMS (SQL Server)

Replace the `Npgsql.EntityFrameworkCore.PostgreSQL` package with
`Microsoft.EntityFrameworkCore.SqlServer`, `UseNpgsql` with `UseSqlServer` in
`backend/Program.cs`, and the compose file's `db` service with an
`mcr.microsoft.com/mssql/server` image. The migrations are specific to PostgreSQL: regenerate them
for SQL Server, and adapt the table detection of `DatabaseSchema` (`to_regclass`).

## Schema changes

The schema follows the EF migrations, applied **automatically when the API starts**
([database § Schema management](database.md#schema-management)).

**Migrations as a deployment step** (O1) — on a large database, or so that an
orchestrator only starts the API on an up-to-date schema: `Database__MigrateOnStartup=false`
for the API, and a step that runs the same image with the `--migrate` option (Kubernetes Job or
init container, `docker compose run --rm api --migrate`): it
applies the migrations, aligns the shipped NIS 2 framework, then stops (code 0). The API
started without migrating refuses a database that is behind, with a message that says which step to run.

**Upgrading an installation**: back up the database (`pg_dump`), then redeploy
(`docker compose up -d --build`). A database created by a version older than the migrations
(`EnsureCreated`) is taken up as it is: only the missing tables are created, the
data is kept. The API's log says so (“Database created without migrations”).

After startup, in the background, the API also computes the **SLA deadline** of the incidents
that do not have one yet and whose service has an Active SLA
([INC-21](practices/incident-management.md)): incidents older than the computation, or whose
SLA has appeared since. This catch-up no longer delays the API's listening, and a failure no longer
prevents it from starting: it is reported in Administration › Health.

**Adding a migration** (development) — after modifying the model:

```bash
cd backend
dotnet ef migrations add <MigrationName> -o Core/Data/Migrations
```

The `dotnet-ef` tool (version 11: `dotnet tool update -g dotnet-ef --version 11.*`) runs
the API, which targets .NET 11. Review the generated migration (no unwanted column or table
deletion) and commit it with the model's code.
