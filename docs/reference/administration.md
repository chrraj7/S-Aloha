# 🛠️ Administration and frameworks

<sub>[← Documentation](../readme.md) · [Business rules](business-rules.md) · [Frontend](frontend.md) · [ADR-0019](../decisions/adr-0019-administration-console.md)</sub>

> The **Administration** section (Admin only) covers the platform itself: users and
> roles, health, global audit log, duplicate clean-up ([SOC-26](business-rules.md#9-traçabilité-commentaires-administration)).
> The **Settings** section (Manager, Admin) covers how the practices work, including the
> incident and problem **categories** ([SOC-27](business-rules.md#9-traçabilité-commentaires-administration)).
> Rules prefixed **ADM**. <!-- site:hors -->Resolves work stream A1 of the [action plan](../action-plan.md); choices
> settled in [ADR-0019](../decisions/adr-0019-administration-console.md).<!-- /site:hors -->

## 1. Entries

| Section | Entry | Visible to | Rules | Status |
|---|---|---|---|---|
| Administration | Users and roles | Admin | ADM-10 to ADM-13 | ✅ |
| Administration | Health | Admin | ADM-20, ADM-21 | ✅ |
| Administration | Audit log | Admin | ADM-30, ADM-31 | ✅ |
| Administration | Duplicate clean-up | Admin | ADM-40 to ADM-43 | ✅ |
| Administration | Perimeters | Admin | [PER-01 to PER-12](perimeters.md) | ✅ |
| Administration | Search index | Admin | [RAG-08](search.md) | ✅ |
| Administration | Mail and storage | Admin | ADM-60 to ADM-63 | ✅ |
| Administration | Organisation (identity, time) | Admin | [ORG-01 to ORG-18](organisation.md) | ✅ |
| Administration | Optional features (assisted ticket triage, assisted CMDB, MCP server, language model) | Admin | [OPT-01 to OPT-28](optional-features.md), [TRI-10, TRI-13](assisted-ticket-triage.md), [CMA-10, CMA-12](assisted-cmdb.md), [MCP-03](mcp-server.md) | ✅ activation, containers, dependencies (OPT-01 to OPT-08), language model (OPT-20 to OPT-28), triage settings (TRI-10, TRI-13); 🔜 assisted CMDB settings (CMA-10, CMA-12) and MCP server settings (MCP-03) |
| Settings | Categories (incidents, problems) | Manager, Admin | ADM-50 to ADM-53 | ✅ |

## 2. Users and roles

| ID | Rule | Status |
|---|---|---|
| ADM-10 | **List**: the direct members of the three AD role groups (`Ldap:Groups`), read live from the directory by the service account; for each one, account, display name, AD role (the highest of their role groups), role groups, perimeter assignments (direct, and through their AD groups), date of last sign-in. Search by name or account, filter by role | ✅ |
| ADM-11 | **Mapping** of AD groups → roles shown read-only (set in the API's configuration, not in the interface); a perimeter assignment that designates an account missing from the role groups is flagged “no access” (it cannot sign in) | ✅ |
| ADM-12 | **Last sign-in**: at each successful sign-in, the API keeps the account and the date, nothing else (minimal personal data); a daily job erases the accounts without a sign-in for **13 months** (`Admin:LastLoginRetentionMonths`) | ✅ |
| ADM-13 | Directory unreachable: the page says so (503 “Directory unreachable”), without a partial list; the last sign-in is never shown on its own as a list of users | ✅ |

## 3. Health

| ID | Rule | Status |
|---|---|---|
| ADM-20 | **State of the components**, each “OK”, “Degraded” or “Out of service” with a message and the duration of the check: database (connection, pending migrations), directory (service account bind), embeddings service ([RAG-08](search.md)), discovery vault (key configured), mail and attachment storage (turned on or not, ADM-63), background jobs (last run of the dated notifications, failed discovery jobs) | ✅ |
| ADM-21 | Deployed **version** (number and commit), API start date, environment; no secret or connection string shown. The public probes `/health/live` and `/health/ready` are separate ([#121](https://github.com/chrraj7/S-Aloha/issues/121)) | ✅ |

## 4. Global audit log

| ID | Rule | Status |
|---|---|---|
| ADM-30 | **Global log** ([SOC-20](business-rules.md#9-traçabilité-commentaires-administration)): every practice, from the most recent to the oldest, filterable by author, record type (practice), action, reference and period (last 30 days by default); pages of 100 lines; each line leads to the record | ✅ |
| ADM-31 | **CSV export** of the filtered lines (“;” separator, UTF-8 BOM, like [REP-08](reporting.md)), 10,000 lines at most; a text value that starts with `=`, `+`, `-`, `@`, a tab or a carriage return is preceded by an apostrophe, so that the spreadsheet reads it as text; the date is in the organisation's time, whose time zone the header names (“Date (Europe/Paris)”, [ORG-13](organisation.md)) | ✅ |

## 5. Duplicate clean-up

| ID | Rule | Status |
|---|---|---|
| ADM-40 | **Probable duplicates**: two records of the same practice (incidents, requests, problems, changes, articles, improvements) and of the same perimeter, with an **identical normalised title** (case, accents, punctuation and spaces ignored), created at most **7 days** apart. CIs, services, agreements, assessments and projects are excluded (registers kept by hand, uniqueness already checked) | ✅ |
| ADM-41 | **Merge**: the Admin chooses the record kept; the duplicate's links and comments are carried over to it (without a link to itself or a duplicate link), the duplicate is deleted, and the operation is traced in the audit log of both references. Refused (400) if the duplicate carries items specific to its practice (analyses, corrective actions, CAB decisions…, counted as for [SOC-14](business-rules.md#5-règles-communes-aux-processus)) or if it is not in the same perimeter: to be handled by hand. Its notifications are erased. Distinct from an incident's “Duplicate” resolution (INC-08), which keeps both records linked | ✅ |
| ADM-42 | **“Not a duplicate”**: the pair is no longer offered | ✅ |
| ADM-43 | Confirmation before the merge, which recalls both references and what is carried over ([SOC-14](business-rules.md#5-règles-communes-aux-processus)) | ✅ |

## 6. Categories (Settings)

| ID | Rule | Status |
|---|---|---|
| ADM-50 | **List of categories** per practice (incidents, problems), kept by the managers in Settings (manager of at least one perimeter, [PER-13](perimeters.md)): unique name per practice (case ignored), active or not; a category in use is deactivated instead of being deleted (409) | ✅ |
| ADM-51 | The incident and problem records offer the **active categories** of their practice; as soon as the practice has at least one active category, the API refuses (400) a category outside the list at creation and when the category changes, and brings the entry back to the exact name in the list (case, spaces). Without an active category (new installation), the entry stays free. An inactive category stays readable on the records that carry it | ✅ |
| ADM-52 | **Migration**: at migration, the categories already entered on incidents and problems become active categories of their practice (ignoring case) | ✅ |
| ADM-53 | The affected service is still taken from the catalogue ([SLM-10](practices/service-level-management.md)); SOC-27 is delivered with ADM-50 to ADM-52 | ✅ |

## 7. Mail and storage

Decision: [ADR-0020](../decisions/adr-0020-configurable-s3-attachments-and-smtp.md). Both
are turned off as long as the Admin has not set them.

| ID | Rule | Status |
|---|---|---|
| ADM-60 | Email **SMTP** ([SOC-22](business-rules.md#8-notifications)): sending turned on or not, server, port, encryption (STARTTLS, implicit TLS or none for an internal relay; certificate always checked), optional account, sender address and name, interface address (email links, http(s)). Turning it on requires the server and a valid sender address (400) | ✅ |
| ADM-61 | **S3-compatible object storage** for attachments ([SOC-25](business-rules.md#8-notifications)), Garage as the reference: turned on or not, http(s) address, region (`garage` by default), bucket (3 to 63 characters: lower-case letters, digits, dots, hyphens), access key and secret key, path-style (default) or virtual-hosted addressing, maximum size of a file (1 to 100 MB, 10 by default). Turning it on requires the address, the bucket and both keys (400) | ✅ |
| ADM-62 | **Secrets** (SMTP password, S3 secret key) encrypted by the vault (`Discovery:VaultKey`, [CFG-45](practices/service-configuration-management.md)); refused (400) if the vault has no key; never returned (the API only says whether they are saved); left empty, they are kept, and “Clear” deletes them. Each modified field is traced in the audit log (type `setting`, references “Mail” and “Storage”); a secret only appears there as “modified” or “cleared” | ✅ |
| ADM-63 | **Tests** with the saved settings, even turned off: test email to an address entered; upload, read-back and deletion of a test object in the bucket. The result (success, or the error message without a secret) is shown on the page. The **Health** page says whether each one is turned on, and “Out of service” if a secret is saved while the vault key is missing | ✅ |

## 8. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/admin/users` (`q`, `role`) | Admin | Users and roles (ADM-10, ADM-11) |
| `GET /api/admin/health` | Admin | Health (ADM-20, ADM-21) |
| `GET /api/admin/audit` (`author`, `type`, `action`, `reference`, `origin`, `from`, `to`, `page`), `GET …/audit/export` | Admin | Global log, export (ADM-30, ADM-31; origin: [OPT-08](optional-features.md)) |
| `GET /api/admin/duplicates`, `POST /api/admin/duplicates/merge`, `POST /api/admin/duplicates/dismiss` | Admin | Duplicates, merge, “not a duplicate” (ADM-40 to ADM-42) |
| `GET/PUT /api/admin/settings/mail`, `POST …/mail/test` (`to`) | Admin | SMTP, test email (ADM-60, ADM-62, ADM-63) |
| `GET/PUT /api/admin/settings/storage`, `POST …/storage/test` | Admin | S3 storage, test upload (ADM-61 to ADM-63) |
| `GET/PUT /api/admin/settings/organisation` | Admin | Identity (name, short name, sign-in message, support contact) and time (time zone, default working calendar, daily digest time); an absent field stays unchanged ([ORG-01 to ORG-18](organisation.md)) |
| `PUT/DELETE /api/admin/settings/organisation/logo?theme=light\|dark` | Admin | The organisation's logos, PNG or WebP checked on their signature ([ORG-05](organisation.md)) |
| `GET /api/admin/features`, `PUT /api/admin/features/{key}` | Admin | Optional features: state, activation, turning off ([OPT-01 to OPT-03](optional-features.md)) |
| `GET /api/categories?practice=`, `POST`, `PUT /{id}`, `DELETE /{id}` | User (read), manager of a perimeter ([PER-13](perimeters.md)) (write) | Categories (ADM-50 to ADM-52) |
