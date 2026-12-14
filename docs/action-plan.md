# 🗺️ Action plan

<sub>[← Documentation](readme.md)</sub>

> **What remains to be done.** Fed by the findings ([`archives/`](archives/readme.md)),
> emptied as work progresses: a finished workstream leaves this plan and joins the day's
> journal ([protocol](documentation-protocol.md)).
>
> The status of each bug lives in [GitHub Issues](https://github.com/chrraj7/S-Aloha/issues)
> ([ADR-0001](decisions/adr-0001-github-issues-source-of-truth.md)); this plan carries the
> **workstreams** and the order in which they are handled.
>
> *Updated on 2026-10-06: [initial finding](archives/etat-initial-2026-10-06.md),
> [functional review](archives/revue-fonctionnelle-2026-10-06.md).*

**Who** unblocks: *code* (can be done without arbitration), *decision* (to be decided first),
*action* (an operations step outside the repository).

## Next session

*Updated on 2026-12-14.* State: **507 rules ✅, 1 🔜**: CMDB mapping and resilience, done (21 batch 3 rules specified on 2026-12-09, [§ F19](#cmdb-mapping-and-resilience-f19); the model and the API, CAR-01 to CAR-09, then the map, CAR-10, CAR-11 and CAR-15, then resilience, CAR-12 to CAR-14 and CAR-16 to CAR-18, then the NIS 2 evidence, the indicators and the MCP tool, CAR-19 to CAR-21, done the same day; screenshots the same day, highlighted on 2026-12-10); assisted drafting, 1 (batch 3, specified on 2026-12-07, [§ F17](#assisted-drafting-f17); its code began on 2026-12-08 without waiting for the launch, maintainer's decision of 2026-12-07: the API, the container, the interface and the measurement; calibration measured on 2026-12-11, the maintainer's review score remains, RED-12); the organisation (batch 3, [§ F16](#organisation-f16)) is specified and done the same day: the time on the API side, then on the interface side, then the identity; all the rules specified earlier are done. F13 phase 4 is
closed: the agent's API (CFG-58 to CFG-62) on 2026-12-05 (#509), the NIS 2 evidence of the discovery (NIS-25) on 2026-12-07 (#510),
the agent's executable (CFG-63) and its distribution with each release (CFG-64) the same day ([inventory agent](reference/inventory-agent.md)). The configurable NIS 2 framework (NIS-26 to NIS-28),
decided on 2026-12-05 instead of F12 (whose 15 rules are withdrawn), is done the same
day (#507) ([summary](reference/practices/readme.md), which has counted
since 2026-12-05 the rules of the administration console and of the navigation, ADM and
NAV, all done); the 60 rules of the optional features
(F14) done on 2026-11-24, [RAG-10](reference/search.md) (calibration) on 2026-11-09,
RAG-12 (indexing of attachments) on 2026-11-24; all the practices' indicators are
on the dashboard. Batch 3 of the practices, F7
(emails, attachments) and the indicators were done on 2026-10-23
([journal](archives/journal-2026-10-23.md)).

**Versions**: pre-releases 0.1.0 and 0.2.0 withdrawn on 2026-10-23 (releases and tags). The
first published version is **v1.0.0**, stable (2026-11-24, [changelog](../CHANGELOG.md)),
with a **reduced scope** (decision of 2026-11-09): `main`, the code part of S1 and the ongoing issues and
PRs settled; it also waited for F14, delivered on 2026-11-24. Its release notes state
the **reservations**: RAG-10 to
re-measure on real data, F12, F13 phase 4 (nomadic agent), WinRM to validate on a
real Windows host (CFG-57), `dotnet format` (Q5), C8 and C9. The tag was set by the maintainer.
**v1.1.0** (decision of 2026-12-05) carries the CFG-46 security fix, the navigation in
workspaces, the revised page content (F15) and REP-70, without a migration; prepared by the PR
"Version 1.1.0", it is tagged on 2026-12-05 (`v1.1.0`, tag moved forward the same day by the
maintainer's decision), its images and its release published the same day; the security advisory of v1.0.0
([GHSA-56wm-r36c-2wc6](https://github.com/chrraj7/S-Aloha/security/advisories/GHSA-56wm-r36c-2wc6), CFG-46) is published on
2026-12-07. The launch (C7), planned on it in January, is **postponed without a date** (maintainer's decision of 2026-12-11: publication waits, the product first). **No new version** drawn from `main` (decision of 2026-12-07): the
new features that have arrived since (configurable NIS 2 framework, NIS 2 evidence of the discovery, inventory agent, organisation,
assisted drafting, mapping and resilience) are on `main` and in the `edge` images; their notes wait in
`changelog.d/` for the next version decided. **v1.1.1**, a security fix release (CVE-2026-128145, decision of
2026-12-10), is **drawn from v1.1.0** on the `pub/1.1` branch ([#554](https://github.com/chrraj7/S-Aloha/pull/554)), without
the new features of `main`; tagged and published by the maintainer on 2026-12-10 (images `v1.1.1` and `latest`, .NET runtime
10.0.16). It is the last published version.

**Mobile application**: [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile), an iOS and Android client (Expo, React Native,
TypeScript), lives in its own repository, in English, with its roadmap; first
foundation merged on 2026-11-23 (AD sign-in, session in SecureStore, recent incidents
read-only); since 2026-12-12, it handles incidents (register with search, combinable
views, filters and sorting, record, comments, declaration, change, assignment, status
changes, major incident, links and history) and service requests (submission from the
catalogue, for oneself or for someone else, approval, fulfilment, tasks, requalification, satisfaction), moves
problems and changes through their statuses, reads articles, configuration items and services, and gives the
notifications, the indicators, search and the choice of server. It sticks to the existing API (decision of 2026-12-12). It has been referenced in the README and the reference since 2026-11-27
([product](reference/product.md#access-browser-and-mobile)).

**Interface** (decision of 2026-11-30): the navigation moved to workspaces on 2026-11-30 ([#446](https://github.com/chrraj7/S-Aloha/pull/446), [ADR-0027](decisions/adr-0027-navigation-in-workspaces.md)); workstream **F15** then reviewed the content of the pages, in the order of its steps ([§ F15](#content-of-the-pages-f15)), screenshots included (delivered on 2026-12-01). Its remaining findings, opened as eleven issues ([#472](https://github.com/chrraj7/S-Aloha/issues/472) to [#482](https://github.com/chrraj7/S-Aloha/issues/482)), were handled on 2026-12-05 ([#487](https://github.com/chrraj7/S-Aloha/pull/487) to [#496](https://github.com/chrraj7/S-Aloha/pull/496)), except [#478](https://github.com/chrraj7/S-Aloha/issues/478) (NIS 2 labels), which no longer depends on F12, abandoned on 2026-12-05.

**Rest of the plan**: workstream **F14** (optional features: assisted ticket
triage, assisted CMDB, MCP server) was delivered and highlighted on 2026-11-24
([§ F14](#optional-features-f14)), F15 on 2026-12-01 and its remaining findings on
2026-12-05, the configurable NIS 2 framework on 2026-12-05 (#507), the inventory agent (F13
phase 4) and the organisation (F16) on 2026-12-07; CMDB mapping and resilience (F19) on 2026-12-09, highlighted on 2026-12-10; what remains: assisted drafting (F17, specified on
2026-12-07, code begun on 2026-12-08: the API, the container, the interface and the measurement; calibration measured on 2026-12-11, the maintainer's review score remains), the remaining good first issues
([#502](https://github.com/chrraj7/S-Aloha/issues/502) and [#503](https://github.com/chrraj7/S-Aloha/issues/503), open; [#504](https://github.com/chrraj7/S-Aloha/issues/504), closed on 2026-12-11 by the maintainer without a linked pull request; done: [#478](https://github.com/chrraj7/S-Aloha/issues/478), first contribution from a fork, on 2026-12-09 by [#533](https://github.com/chrraj7/S-Aloha/pull/533), then [#527](https://github.com/chrraj7/S-Aloha/issues/527) to [#530](https://github.com/chrraj7/S-Aloha/issues/530) on 2026-12-12 by [#596](https://github.com/chrraj7/S-Aloha/pull/596), [#579](https://github.com/chrraj7/S-Aloha/pull/579) and [#595](https://github.com/chrraj7/S-Aloha/pull/595)),
the operator's action before going into production (section 5: S1 and S2 done on the code side, S3 and
O1 on 2026-10-29) and the community tasks (section 8); the launch (C7) is postponed without a
date (decision of 2026-12-11).

**Organisation** (decision of 2026-12-07): the identity (name, logo) and the time of the organisation
become Admin settings ([ADR-0029](decisions/adr-0029-organisation-identity-and-time.md),
[ORG-01 to ORG-18](reference/organisation.md), [§ F16](#organisation-f16)). The "Time" step
comes **before the launch**: it corrects the days counted in UTC and the due dates shown the
day before west of Greenwich, without touching the screenshots. It was done on 2026-12-07, on the API side
([#523](https://github.com/chrraj7/S-Aloha/pull/523)) then on the interface side ([#524](https://github.com/chrraj7/S-Aloha/pull/524));
the identity (step 1b, [#525](https://github.com/chrraj7/S-Aloha/pull/525)) the same day, with no effect on the screenshots: the
demo stack sets neither name nor logo.

**Assisted drafting** (decision of 2026-12-07): a fourth assisted feature, on
request, which prepares the draft of a knowledge article drawn from a resolved incident or of
the review of a major incident; its facts are checked by calculation and only its requester sees
and decides on it ([ADR-0030](decisions/adr-0030-assisted-drafting.md), proposed;
[RED-01 to RED-14](reference/assisted-drafting.md), [§ F17](#assisted-drafting-f17)).
Specified on 2026-12-07 after a review by the maintainer; its code was to follow the launch, it
starts **without waiting for it** (maintainer's decision of the evening of 2026-12-07): the API (step 1) on
2026-12-08.

**CMDB mapping and resilience** (decision of 2026-12-09): the CMDB, read today
as an inventory, is drawn in three tiers (business, applications and data, infrastructure and
technical components); the
data become CIs; each component can carry a rebuild sheet, from which
the rebuild order and duration of a service are calculated; a calculated evidence serves NIS 2
(business continuity and recovery) ([ADR-0031](decisions/adr-0031-mapping-and-resilience.md), proposed;
[CAR-01 to CAR-21](reference/mapping-and-resilience.md), [§ F19](#cmdb-mapping-and-resilience-f19)).
Proposed by the maintainer on 2026-12-09, specified the same day; the model and the API (step 1) were done the same
day: Data type, continuity targets of the services, maps, step-by-step degradation, rebuild
sheet and restoration tests on the API side; then the map (step 2): React Flow, table view,
"Map" tab of a service and "Rebuild" tab of a CI; then resilience (step 3):
simulation of an outage, continuity consistency, critical components, rebuild order and duration
of a service, follow-ups of the restoration tests; then the calculated NIS 2 evidence, the
reporting indicators and the MCP tool (step 4): all 21 rules are done. Screenshots the same day; highlighted
on 2026-12-10 (README, product, Sponsor).

**To be decided before starting**:

| Workstream | Decision to make |
|---|---|
| ~~F7~~ | **Decided and done on 2026-10-23**: attachments in **S3-compatible (Garage)** object storage, emails through a **configurable SMTP**; both are set in the **administration console**. [ADR-0020](decisions/adr-0020-configurable-s3-attachments-and-smtp.md); **settings and tests done on 2026-10-23** (ADM-60 to ADM-63). Notification emails and per-user preferences done on 2026-10-23 (SOC-22). Attachments done on 2026-10-23 (SOC-25: office, text and image types; Garage node in `docker-compose.yml`) |
| ~~RAG-12 — indexing of attachments~~ | **Decided on 2026-11-09 (clarified on 2026-11-24) and done on 2026-11-24** (#280): text, PDF with a text layer (PdfPig), Office Open XML and OpenDocument read without a library, 100,000 characters per file, passages attached to the record ([RAG-12](reference/search.md)) |
| ~~F12 — frameworks defined by the Admin~~ | **Abandoned on 2026-12-05** (maintainer's decision): compliance stays centred on NIS 2, made configurable — structure importable as CSV or XLSX, levels per requirement set by the Admin, maturity by levels ([ADR-0028](decisions/adr-0028-configurable-nis2-framework.md), [NIS-26 to NIS-28](reference/practices/nis2-compliance.md#5-business-rules), batch 3); ADR-0025 rejected, REF-01 to REF-15 withdrawn. Before: **specified on 2026-11-24** ([REF](reference/practices/imported-framework-assessments.md), 15 rules in batch 3; [ADR-0025](decisions/adr-0025-imported-compliance-frameworks.md), proposed): its points submitted to the maintainer remained to be confirmed (all-or-nothing import, strict level rule, register shared with NIS 2 and frozen version, CSV only, caps) before implementing it |
| ~~F13 phase 4 — nomadic agent~~ | **Decided on 2026-12-05**: [ADR-0026](decisions/adr-0026-nomadic-inventory-agent.md) accepted, on the organisation's network only (on site or through its VPN): neither exposure outside the network nor code signing; the rest confirmed as proposed. Before: **specified on 2026-11-24** ([CFG-58 to CFG-64](reference/practices/service-configuration-management.md#5-business-rules), [NIS-25](reference/practices/nis2-compliance.md#5-business-rules), 8 rules in batch 3; [ADR-0026](decisions/adr-0026-nomadic-inventory-agent.md), proposed): its points submitted to the maintainer remained to be confirmed (.NET language, no user data, 24 hours by default, exposure of the agent's routes only or VPN, provenance attestation without a paid certificate or automatic update, Windows x64 and Linux x64 first) |

**Pending actions (outside the repository)**:

- **Acceptance**: automated since 2026-10-26 by the CI's **Recette** (acceptance) job, on a fresh
  stack at each PR ([architecture § Continuous integration](reference/architecture.md#continuous-integration)).
  The AMD remains an on-demand test lab (deployed on 2026-10-23 with main up to
  #172; S3 and SMTP tried on 2026-10-24), outside the merge path.
- **WinRM** ([CFG-57](reference/practices/service-configuration-management.md)) to validate on a
  real Windows host: none in the lab. Entrusted to the community on 2026-12-07 through the *help
  wanted* issue [#531](https://github.com/chrraj7/S-Aloha/issues/531), which gives the
  procedure ([operations § Network discovery](reference/operations.md#network-discovery)) to a contributor who has
  a Windows Server (account in "Remote Management Users", WinRM over HTTPS on 5986);
  expected: the scenario of CFG-57 checked, report of the asset in the staging area.
- **Before production**: S1 and S2 are done on the code side (section 5); it remains for the operator
  to supply their secrets and switch on LDAPS and HTTPS on their installation.
- **v1.0.0 published on 2026-11-24**: tag on `dd8db6e` (#434), [release](https://github.com/chrraj7/S-Aloha/releases/tag/v1.0.0)
  with its notes and reservations, public `v1.0.0` and `latest` images (anonymous pull
  checked), the repository's social preview replaced by the sharing image redone the same day. The
  launch (C7) is postponed without a date (section 8).
- **Screenshots**: redone on 2026-12-09 on the **local** demo stack (`docker-compose.demo.yml`, data of the
  demo mode, 30-day history), the AMD being unavailable at the time: console (02), problem register
  (03), corrective actions (07), reporting (08, 30 days), NIS 2 summary (18), records of a CI (20, 21), inventory
  (22), network discovery (25); new: Administration › Organisation (30, without settings, like the demo
  stack), and for mapping (F19) the map of a service with a simulated outage (31), its rebuild
  plan (32) and the critical components (33). Unchanged: the sign-in (01) and the probable outage (27);
  the sharing image does not need to be redone.
- **Tooling**: [#497](https://github.com/chrraj7/S-Aloha/pull/497) (Garde-fous judges a PR with the script of its base) and the
  fix of [#485](https://github.com/chrraj7/S-Aloha/issues/485) ([#499](https://github.com/chrraj7/S-Aloha/pull/499)) were merged on 2026-12-05. On 2026-12-07, the first
  contribution from a fork was merged ([#508](https://github.com/chrraj7/S-Aloha/pull/508)): a repository Actions policy
  allows `pull_request_target` for `contributions.yml`, blocked by default by GitHub since
  2026-12-05, and Hygiène accepts the trailers of a fork's PR ([#515](https://github.com/chrraj7/S-Aloha/pull/515)).
- **End-to-end product review** (2026-12-11, decision "the product first"): each page of the interface
  opened with the three demo roles on a `main` stack (142 pages, no JavaScript error). Fixed the
  same day: the demo, which showed neither filled-in resilience, nor a NIS 2 assessment, nor a regulatory
  notification, nor a project ([#570](https://github.com/chrraj7/S-Aloha/pull/570)); two findings of the console
  ([#569](https://github.com/chrraj7/S-Aloha/pull/569)); the "An error occurred (403/404)" messages of a
  reserved page or of a switched-off feature ([#571](https://github.com/chrraj7/S-Aloha/pull/571), with a double key:
  the wording of OPT-04 changes there). Screenshots 31 to 33 of the README still come from data outside the repository, close to
  those the demo now loads: to be redone on it at the next series of screenshots.
- **Mobile application**: ~~tested against v1.1.1~~ on 2026-12-11: demo stack of v1.1.1
  (published images), the application's client (`src/api.ts`) run by Node.js for the three demo
  accounts, through the interface as well as the API's port; sign-in, session restoration, list of
  incidents and wrong password as expected, screens not launched on a device. v1.1.1 is named
  compatible in its README ([S-Aloha Mobile#11](https://github.com/chrraj7/S-Aloha-mobile/pull/11));
  its two `minimatch` alerts were fixed the same day ([S-Aloha Mobile#12](https://github.com/chrraj7/S-Aloha-mobile/pull/12)).
  It has read the organisation since the same day ([S-Aloha Mobile#13](https://github.com/chrraj7/S-Aloha-mobile/pull/13), issue
  [#8](https://github.com/chrraj7/S-Aloha-mobile/issues/8) closed): co-branded sign-in (logo, name, "with S-Aloha", message,
  support contact), short name in the header, screens unchanged without settings and against v1.1.1.
  It has handled incidents since 2026-12-12 ([S-Aloha Mobile#16](https://github.com/chrraj7/S-Aloha-mobile/pull/16), [#17](https://github.com/chrraj7/S-Aloha-mobile/pull/17)): paginated register with
  search, views (all, mine, major, SLA at risk) and status filter; record and comments; taking ownership, putting
  on hold, resuming, resolution, reopening, closure and adding a comment, the API remaining the only judge; times in the
  organisation's time zone (ORG-11, ORG-13); first unit tests. "Mobile MVP" milestone of its roadmap reached, except tests
  on iOS and Android devices, which remain to be done. The same day, it declares an incident, assigns it to a person or to a group
  of the directory (reason required towards another group, INC-17) and changes the fields of an open incident ([S-Aloha Mobile#18](https://github.com/chrraj7/S-Aloha-mobile/pull/18),
  [#19](https://github.com/chrraj7/S-Aloha-mobile/pull/19)); declaration, assignment and change tested on the lab.
  The rest of the same day ([S-Aloha Mobile#20](https://github.com/chrraj7/S-Aloha-mobile/pull/20) to [#33](https://github.com/chrraj7/S-Aloha-mobile/pull/33)) adds service requests (register, fulfilment,
  tasks, satisfaction, submission from the catalogue, for oneself or for someone else), problems and changes read-only,
  the home counters, the history, the account screen and the role per perimeter, the links (parent and children, link,
  unlink, attach), the major incident (INC-13, INC-15), changing a resolved or closed incident (SOC-15), removing
  one's comment, combinable views, the filter by person or team and the sorting of the registers; the sorting missing from
  v1.1.1 is flagged there rather than simulated. #20 to #25 tested on the lab, #26 to #33 against a simulated API derived from the
  code; none on a device. **Maintainer's decision (2026-12-12): no change to the API for the mobile app**; push
  notifications, which require registering the device with the server, are therefore not planned.
  The rest of the night ([S-Aloha Mobile#34](https://github.com/chrraj7/S-Aloha-mobile/pull/34) to [#47](https://github.com/chrraj7/S-Aloha-mobile/pull/47)) aligns the mobile roadmap with this decision
  ("Out of Scope" section) and adds, on the existing routes: the notifications that S-Aloha keeps for the
  user, the warning before the end of the session, articles, configuration items and services
  read-only, search, requalifying a request (REQ-12) and the assigned task, the statuses of problems
  (manager) and changes (times entered in the time zone, ORG-13), similar cases to link, the indicators
  and the counters of problems and changes, taking ownership from the register, the screen covered in
  the background, the connection test and the choice of server; tested against simulated APIs derived from the code, neither
  on the lab nor on a device. Then ([S-Aloha Mobile#48](https://github.com/chrraj7/S-Aloha-mobile/pull/48) to [#50](https://github.com/chrraj7/S-Aloha-mobile/pull/50)): filters kept from one session
  to the next, tablets and landscape, light and dark themes (WCAG AA contrast checked by the tests). Finally
  ([S-Aloha Mobile#51](https://github.com/chrraj7/S-Aloha-mobile/pull/51) and [#52](https://github.com/chrraj7/S-Aloha-mobile/pull/52)): pinned and recent records, data reread on returning
  to the foreground. And then ([S-Aloha Mobile#53](https://github.com/chrraj7/S-Aloha-mobile/pull/53) and [#54](https://github.com/chrraj7/S-Aloha-mobile/pull/54)): the lists of the web console ("My work"),
  and the incidents of a person or a team found in the directory.

## 1. Functional blockers — the practice is unusable

No open blocker: B1 to B3 fixed and covered by tests on 2026-10-06
([journal](archives/journal-2026-10-06.md)).

## 2. Major defects — local fixes

M1, M2, M4, M5 and M6 fixed and covered by tests on 2026-10-06
([journal](archives/journal-2026-10-06.md)); M7 settled on 2026-10-11 (PRB-24), M3 on
2026-10-12 (AD groups in the token, SOC-10, PRB-26). M8 awaits a decision (section 4).

## 3. Business rules that the API does not keep

[Business rules](reference/business-rules.md) describes the **intended** behaviour: it is the
code that must conform to it.

| # | Gap | Who |
|---|---|---|
| ~~R4~~ | ~~Reopening a problem without a reason~~ — settled on 2026-10-13 ([PRB-10](reference/practices/problem-management.md#4-life-cycle), reason required) | code |
| ~~R6~~ | ~~AD unreachable: 500 on the directory, "invalid credentials" at sign-in~~ — settled on 2026-10-16: 503 "Directory unreachable" at sign-in and on search | code |
| ~~R7~~ | ~~Directory: no explicit connection timeout~~ — settled on 2026-10-16: `Ldap:TimeoutSeconds` (5 s) on the connection and each operation ([audit of 2026-10-16](archives/audit-code-2026-10-16.md) § 3) | code |

## 4. Workstreams to be decided

| # | Workstream | Decision to make |
|---|---|---|
| ~~A1~~ | ~~**Administration console** (Admin = Manager console)~~ | Settled on 2026-10-19 ([ADR-0019](decisions/adr-0019-administration-console.md)): users read from the directory with their last sign-in, health, global audit log, duplicates detected and merged, categories (SOC-27); [ADM](reference/administration.md) rules |

## 5. Before going into production

Detail: [security § Hardening points](reference/security.md#hardening-points-before-production).

| # | Workstream | Who |
|---|---|---|
| S1 | **Secrets outside the repository** (`Jwt:Key`, PostgreSQL and LDAP passwords) — code part done: `POSTGRES_PASSWORD`, `JWT_KEY` and `DISCOVERY_VAULT_KEY` on 2026-11-09 ([#289](https://github.com/chrraj7/S-Aloha/issues/289)), `LDAP_BIND_PASSWORD` on 2026-11-24, no sample secret left in `docker-compose.yml` ([operations § Secrets](reference/operations.md#secrets)); it remains for the operator to supply theirs | action |
| S2 | ~~**LDAPS** and **HTTPS**~~ — done on 2026-11-09: LDAPS with the directory's authority (`Ldap:CaCertificatePath`, [operations § LDAPS](reference/operations.md#ldaps)) and HTTPS acceptance (`docker-compose.https.yml`, Caddy, [operations § HTTPS](reference/operations.md#https)); it remains for the operator to switch on both on their installation | action |
| S3 | ~~**Restricted CORS**~~ — done on 2026-10-29 (`Cors:AllowedOrigins`, empty by default, [#122](https://github.com/chrraj7/S-Aloha/issues/122)); API and Swagger not published outside nginx | code |
| ~~S7~~ | ~~Refusal to start outside development with the sample values~~ — settled on 2026-10-16 (`SampleSecrets`; demo: `Security:AllowSampleSecrets`) ([audit of 2026-10-16](archives/audit-code-2026-10-16.md) § 1) | code |
| ~~S8~~ | ~~Audience of the JWT token~~ — settled on 2026-10-16 (`Jwt:Audience`, issued and checked) ([audit of 2026-10-16](archives/audit-code-2026-10-16.md) § 2) | code |
| ~~O1~~ | ~~Start-up: probes, SLA catch-up in the background, controllable migrations~~ — settled on 2026-10-29: probes `/health/live` and `/health/ready` ([#121](https://github.com/chrraj7/S-Aloha/issues/121)); catch-up of SLA deadlines in the background and controllable migrations (`Database:MigrateOnStartup`, `--migrate` option) done on 2026-10-21 ([audit of 2026-10-16](archives/audit-code-2026-10-16.md) § 4) | code |

## 6. Quality

| # | Workstream | Who |
|---|---|---|
| ~~Q1~~ | ~~**Tests**: foundation in place (API: xUnit + Testcontainers; frontend: Vitest), B1–B3 and M1, M2, M4–M6 covered; extend to scenarios R1–R6~~ — settled on 2026-11-21: scenarios R1 to R6 of the [review of 2026-10-06](archives/revue-fonctionnelle-2026-10-06.md) have their test — R1 `ValidationRulesTests.PRB_02_closed_values_of_the_problems_module`, R2 and R3 `ValidationRulesTests.PRB_17_18_RACI_on_update_and_completion_date`, R4 `ValidationRulesTests.PRB_11_12_13_14_lifecycle_conditions` and `TransitionsTests`, R5 `AuditTests` (RACI reassignment of an action included, [SOC-20](reference/business-rules.md#9-traceability-comments-administration)), R6 `DirectoryUnavailableTests` | code |
| ~~Q2~~ | ~~**CI**: backend and frontend build, `python3 scripts/check-docs.py`~~ — done on 2026-10-06, extended since: tests of the API, of the `features` container and of the interface, documentation, images, acceptance on a fresh stack and DCO at each PR ([architecture § Continuous integration](reference/architecture.md#continuous-integration)) | code |
| Q4 | Create the GitHub issues of sections 1 to 7 and link them here; first **good first issues** opened on 2026-10-19 for the community: [#120](https://github.com/chrraj7/S-Aloha/issues/120) to [#126](https://github.com/chrraj7/S-Aloha/issues/126), all done ([#126](https://github.com/chrraj7/S-Aloha/issues/126) on 2026-11-24) | action |
| ~~Q5~~ | ~~Measurement of test coverage (coverlet) published in CI, without a blocking threshold~~ — done on 2026-11-03 ([#123](https://github.com/chrraj7/S-Aloha/issues/123), [architecture § 9](reference/architecture.md#9-tests)); `dotnet format` done on 2026-12-07 (maintainer's decision: reformat and enforce): `.editorconfig` faithful to the code's compact style, C# code reformatted (whitespace only), check `dotnet format whitespace --folder --verify-no-changes` in the API job ([architecture § 9](reference/architecture.md#9-tests)) — settled | code |
| ~~Q6~~ | ~~`.dockerignore` for `backend` and `frontend`~~ — settled on 2026-10-26 ([audit of 2026-10-16](archives/audit-code-2026-10-16.md) § 9, [#120](https://github.com/chrraj7/S-Aloha/issues/120)): build context limited to the sources ([operations](reference/operations.md)) | code |

## 7. Functional roadmap

The ten practices keep their complete life cycle; all of them left the MVP stage on
2026-10-16 ([§ Leaving the MVP](#leaving-the-mvp), [map](reference/product.md#map-of-the-itil-practices-and-status),
[ADR-0007](decisions/adr-0007-itil-practices-and-common-core.md)). The remaining
changes are specified rule by rule in [`reference/practices/`](reference/practices/readme.md)
(🔜 rules of batch 3; batch 2 has been finished since 2026-10-21).

| # | Practice | Enrichment | Rules |
|---|---|---|---|
| ~~F2~~ | Incidents, Problems | ~~Service and category taken from the catalogue and from reference data~~ — settled on 2026-10-19 | [SOC-27](reference/business-rules.md#9-traceability-comments-administration), [SLM-10](reference/practices/service-level-management.md) |
| ~~F3~~ | Requests | ~~Fulfilment tasks created from the template~~ — settled on 2026-10-23 (REQ-24, REQ-25) | [REQ-24, REQ-25](reference/practices/service-request-management.md) |
| ~~F5~~ | Configuration | ~~Bulk import, attributes per CI type, CMDB accuracy~~ — settled on 2026-11-04: import and attributes done on 2026-10-23, CMDB accuracy on 2026-10-23 ([#124](https://github.com/chrraj7/S-Aloha/issues/124), CFG-32), CIs to verify in the console on 2026-11-03 ([#125](https://github.com/chrraj7/S-Aloha/issues/125)) | [CFG-16, CFG-30](reference/practices/service-configuration-management.md) |
| ~~F7~~ | All | ~~Attachments, email notifications~~ — settled on 2026-10-23 (indexing of attachments to be decided: RAG-12) | [SOC-22, SOC-25](reference/business-rules.md#8-notifications) |
| ~~F8~~ | Knowledge, Incidents | ~~Suggestion of articles and similar cases while typing, link in one click~~ — settled on 2026-10-21 | [INC-19](reference/practices/incident-management.md), [RAG-09, RAG-11](reference/search.md) |
| ~~F11~~ | Incidents, security | **Regulatory notifications** of cyber incidents (NIS 2: early warning 24 h, notification 72 h, final report; GDPR: 72 h): batch 2 done on 2026-10-21 (qualification of the incident, notifications, deadlines, console, notifications, deadline compliance); content model per regime and indicators done on 2026-10-23 — settled | [DRG-08, DRG-21, DRG-22](reference/practices/regulatory-notifications.md) |
| ~~F12~~ | Compliance | **Abandoned on 2026-12-05**, replaced by the ✅ **configurable NIS 2 framework** (done the same day, #507): structure importable as CSV or XLSX that replaces the embedded ReCyF, levels per requirement set by the Admin, maturity by levels ([ADR-0028](decisions/adr-0028-configurable-nis2-framework.md), NIS-26 to NIS-28). Initial project: ~~**Assessments against frameworks defined by the Admin** (e.g. CR-CMM, ISO 27002): the Admin imports a framework as CSV from their console by choosing the columns (domain or practice, level, identifier, question, expected evidence) and sets the scale (e.g. Implemented = 1, Partial = 0.5, No = 0; a level is reached only if all its controls and those of the lower levels are implemented). The content is imported by the organisation and **never versioned** in the repository, same logic as [ADR-0012](decisions/adr-0012-nis2-framework-versioned-structure-imported-text.md): CR-CMM is under the CC BY-NC 4.0 licence, free internal use, derivative work or resale subject to the written agreement of its authors (checked on 2026-10-12). Place: Compliance workspace, shared "Assessments" register ([ADR-0027](decisions/adr-0027-navigation-in-workspaces.md))~~ | [NIS-26 to NIS-28](reference/practices/nis2-compliance.md#5-business-rules); specified on 2026-11-24, withdrawn on 2026-12-05: [REF](reference/practices/imported-framework-assessments.md), REF-01 to REF-15; [ADR-0025](decisions/adr-0025-imported-compliance-frameworks.md) |
| F13 | Configuration, Security | **Automatic discovery of the IT estate and augmented CMDB** (phases 1 and 2, staging console, shadow IT and obsolescence done on 2026-10-19, banners, vendor by MAC prefix, SNMP v3, interfaces, SSH inventory, hypervisors, network flows and WinRM on 2026-10-19; [inventory agent](reference/inventory-agent.md) and NIS 2 evidence on 2026-12-07: workstream settled): hybrid approach (agentless & light agent), IP scan / ICMP sweep, fingerprinting, reading of the directory (AD / LDAP / Entra ID), dependency mapping, standard protocols (ICMP/ARP, SNMP v2c/v3, WMI/WinRM, SSH, REST), credential vault, staging area and reconciliation, shadow IT detection and NIS 2 alignment (ReCyF) | [Workstream F13](#automatic-discovery-and-augmented-cmdb-f13) |
| F14 | Incidents, Configuration, core | ✅ **Optional features**, run outside the API (a shared container, the MCP server separately), switched on by the Admin: assisted ticket triage, assisted CMDB (language model on-premises or hosted), read-only MCP server. **Before the stable version** (decision of 2026-11-23); 60 rules done and highlighted on 2026-11-24 ([#426](https://github.com/chrraj7/S-Aloha/issues/426)) | [Workstream F14](#optional-features-f14) |
| F15 | All practices, core | ✅ **Content of the pages**: navigation in workspaces, then protected entry and accessibility of the record, console, shared register and declaration of an incident, decision queues, access tokens and quick fixes, target record, screenshots. Decided on 2026-11-30 after a page-by-page review of the interface (94 findings); seven steps delivered from 2026-11-30 to 2026-12-01; the remaining findings, opened as issues ([#472](https://github.com/chrraj7/S-Aloha/issues/472) to [#482](https://github.com/chrraj7/S-Aloha/issues/482)), handled on 2026-12-05 except #478 | [Workstream F15](#content-of-the-pages-f15) |
| F16 | Core, all practices | ✅ **Organisation**: name, short name, logo, sign-in message and support contact set by the Admin, co-branded with S-Aloha; one organisation time zone for "today", overdue items, the reporting, the display and entry of times, services without a time zone, the discovery and the daily digest. Decided, specified and done on 2026-12-07 (time, then identity); the regulatory identity will come with a real need | [Workstream F16](#organisation-f16) |
| F17 | Knowledge, Incidents, Problems | 🔜 **Assisted drafting**: optional feature of the `features` container; on request, the draft of a knowledge article drawn from a resolved incident, or of the review of a major incident in the description of the linked problem; returned as a suggestion, visible only to the requester, never recalculated; references, dates, times and numbers checked in the sources; measured and calibrated like the assisted CMDB. Decided and specified on 2026-12-07; code begun on 2026-12-08 (steps 1 to 3: the API, the container, the interface) | [Workstream F17](#assisted-drafting-f17) |
| F19 | Configuration, Service levels, NIS 2 compliance | ✅ **CMDB mapping and resilience**: three-tier map (Tier 2 Business, Tier 1 Applications and data, Tier 0 Infrastructure and technical components) of a service, a CI or the filtered CMDB, drawn with React Flow; CI type "Data" and relationships *Owns*, *Reads*, *Writes*; target RTO and RPO of the services; step-by-step degradation, critical components, simulation of an outage; rebuild sheet per CI, order in waves, duration estimated through the critical path, restoration tests; calculated NIS 2 evidence. Proposed, specified and done on 2026-12-09 (21 rules); highlighted on 2026-12-10, NIS 2 pillar (README, product, Sponsor) | [Workstream F19](#cmdb-mapping-and-resilience-f19) |
| Mobile | Incidents, then requests, problems and changes | 🔜 **Mobile application** [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile), separate repository: incidents (register, views, filters and sorting, record, declaration, change, assignment, statuses, major, links, history), service requests (submission, fulfilment, tasks, requalification, satisfaction), statuses of problems and changes, articles, configuration items and services read-only, notifications, indicators, search, choice of server, filters kept, pinned and recent records, lists of the console, people and teams, tablets, light and dark themes done on 2026-12-12; what remains: tests on a device, what requires a native module (attachments, offline mode, biometrics), proven accessibility, publication in the stores. Client of the API: a business rule stays in the API, never in the mobile app, and the API does not change for it (decision of 2026-12-12: no push notifications) | [Mobile roadmap](https://github.com/chrraj7/S-Aloha-mobile/blob/main/docs/ROADMAP.md) |

These workstreams are decided: their rules are written and arranged in batches (except the mobile
application, whose roadmap lives in its repository)
([implementation plan of batch 1](reference/practices/readme.md#recommended-implementation-plan--batch-1)).

### Automatic discovery and augmented CMDB (F13)

This workstream introduces the hybrid automatic discovery engine to feed the CMDB,
historically out of scope. It relies on restraint (non-intrusiveness, bandwidth
limitation), a staging area (buffer and reconciliation before injection into production),
an encrypted credential vault, dependency mapping
and NIS 2 alignment (detection of shadow IT and obsolescence according to ANSSI's ReCyF).
Three-layer model and discovery architecture: [§ 3.1](reference/practices/service-configuration-management.md#31-three-layer-model) and [§ 4.2](reference/practices/service-configuration-management.md#42-discovery-and-staging-area) of the Configuration practice.

#### Guiding principles

- **Non-intrusiveness and restraint**: light asynchronous scans, bandwidth limitation (`SemaphoreSlim`, configurable throttling) to preserve critical devices and the network.
- **Hybrid approach (agent / agentless)**: agentless first (ICMP, SNMP, WMI/WinRM, SSH, LDAP) for immediate, frictionless deployment; a self-contained light agent for the workstations that agentless discovery does not query, on the organisation's network only (on site or through its VPN; decision of 2026-12-05).
- **"Single Source of Truth" (SSOT) vision**: centralised reconciliation attaching the discovered CIs directly to ITIL incidents, problems, changes and services.
- **Traceability and NIS 2 compliance**: identification of shadow IT, detection of obsolete software/OS, and direct feeding of the evidence of the French Cyber Framework (ANSSI's ReCyF).

**Resumption decided on 2026-10-19**: finish phase 2 first (SSH and HTTP banners,
vendor by MAC prefix, SNMP v3, `ifTable`); SNMP v3 with the
`Lextm.SharpSnmpLib` library (MIT licence, the USM cryptography is not rewritten); OUI database
**imported by the Admin** from the IEEE's public file, nothing third-party versioned (same
logic as [ADR-0012](decisions/adr-0012-nis2-framework-versioned-structure-imported-text.md)). Phase 2 finished on 2026-10-19 (CFG-49 to CFG-51).

**Phase 3, decided on 2026-10-19**: delivered in the order SSH (Linux/Unix inventory),
hypervisors (Proxmox VE and VMware vCenter, "Hosts" relationship), flow mapping, then
WinRM; cloud APIs postponed. SSH host key with trust on first use (changed key
refused until accepted by the Admin); deduced relationships **suggested** to the manager,
never created on their own (same logic as the staging area, CFG-40). SSH inventory done on 2026-10-19
(CFG-52, CFG-53); hypervisors and suggested "Hosts" relationship on 2026-10-19 (CFG-54, CFG-55); network flows on 2026-10-19 (CFG-56); WinRM on 2026-10-19 (CFG-57), **to be validated on a real Windows host** (no Windows in the lab); phase 3 finished, cloud APIs postponed.

#### Implementation plan by phases

| Phase | Title | Technical description and deliverables | Status |
|---|---|---|---|
| **Phase 1** | **Data foundation, credential vault & directory reading** | • Technical identification (IP, MAC, system), application portfolio (CFG-43, CFG-48) and hardware assets (CFG-44) in dedicated columns; CPU, RAM and other attributes with CFG-16.<br/>• Credential vault encrypted with AES-256-GCM, key outside the database (`DiscoveryCredentials`: Windows service accounts, SSH keys, SNMP communities).<br/>• Directory collector, separate from `LdapService`, for the domain's computers (`objectCategory=computer`, paged search).<br/>• Staging area (`DiscoveredAssets`) and initial reconciliation engine (matching rules by serial number, MAC, FQDN). | ✅ (generic attributes CFG-16: batch 3) |
| **Phase 2** | **Network discovery & SNMP (agentless)** | • Discovery scheduler (`DiscoveryJob`: IP / CIDR ranges, frequency and window outside office hours).<br/>• Network scanning engine (ICMP ping sweep, targeted TCP probes) and passive fingerprint (MAC OUI, TTL, HTTP/SSH banners).<br/>• SNMP v2c/v3 collection (MIB-II, `sysDescr`, `ifTable` for switches, routers, firewalls, NAS, printers). | ✅ (banners, MAC OUI, SNMP v3 and `ifTable`: CFG-49 to CFG-51) |
| **Phase 3** | **In-depth inventory & dependency mapping** | • Authenticated administration connectors: SSH (Linux/Unix) and WMI/WinRM (Windows) for a complete inventory (OS, installed software, active services).<br/>• REST connectors for hypervisors and cloud (VMware, Proxmox, AWS/Azure).<br/>• Automatic *dependency mapping*: deduction of the *"Hosts"* (hypervisor $\rightarrow$ VM) and *"Connects to"* / *"Depends on"* relationships (analysis of flows and active listening ports). | ✅ SSH, Proxmox VE, vCenter, suggested "Hosts" and flows, WinRM to validate on real Windows (CFG-52 to CFG-57); 🔜 cloud |
| **Phase 4** | **Nomadic agent, NIS 2 alignment & staging console** | • Self-contained light agent for the workstations of the organisation's network, on site or through its VPN (decision of 2026-12-05: no exposure outside the network; enrolment token per perimeter exchanged for an agent identity, `POST /api/agent/report`).<br/>• Automatic detection of shadow IT (unlisted network assets) and of obsolescence (EOL correlation) feeding the `ComplianceAssessment` module (ReCyF objectives 4, 5, 6).<br/>• React user interface: staging console, reconciliation table (before/after diff) and validation by the configuration manager. | ✅ staging console, shadow IT, obsolescence, dashboard, agent API (CFG-58 to CFG-62, #509), NIS 2 evidence (NIS-25, #510), [agent executable](reference/inventory-agent.md) (CFG-63) and distribution of the binaries with each release ([CFG-64](reference/practices/service-configuration-management.md#5-business-rules)), specified on 2026-11-24 ([ADR-0026](decisions/adr-0026-nomadic-inventory-agent.md)) |

**Batch 1**: finished on 2026-10-13 (steps 1 to 6, perimeters included, NIS-18); RAG-10
(search calibration) on 2026-11-09, floor 0.47. **Batch 2**: finished on 2026-10-21 ([regulatory notifications](reference/practices/regulatory-notifications.md)
F11 included); the 🔜 rules of batch 3 remain.

### Optional features (F14)

**Decided on 2026-11-23** ([ADR-0023](decisions/adr-0023-optional-features-and-language-model.md),
[ADR-0024](decisions/adr-0024-mcp-server-separate-read-only-container.md)): three
optional features, **hosted and run outside the API**: assisted triage, the
assisted CMDB and any future feature in a **shared container** (`features`), the
MCP server in its own (`mcp`); switched on or off by the Admin; to be delivered **before the
stable version**, which waits for F14. **Delivered on 2026-11-24**: the 60 rules, then the highlighting. The embeddings service stays separate: the search,
a core function, depends on it. Specification, 60 rules in batch 3: [optional features](reference/optional-features.md)
(OPT: activation, contract between the API and the features container, language model),
[assisted ticket triage](reference/assisted-ticket-triage.md) (TRI),
[assisted CMDB](reference/assisted-cmdb.md) (CMA), [MCP server](reference/mcp-server.md) (MCP).

#### Organisation of the code

The API keeps the core (activation, suggestions, internal port); the calculation of the
features lives in two separate .NET projects, each built as an image.

```
backend/
├── Core/
│   ├── Features/                       # registry, activation, [RequiresFeature] guard, GET /api/features,
│   │                                   # internal port: container tokens, event feed (OPT-01 to OPT-13)
│   ├── Proposals/                      # suggestions, decision, origin in the audit log (OPT-08, OPT-14, OPT-15, OPT-17)
│   ├── Platform/                       # + language model settings, next to the SMTP (OPT-20, OPT-22, OPT-23)
│   └── Auth/                           # + personal access tokens (MCP-03, MCP-04)
└── Modules/<Practice>/Controllers/     # + internal reads and thin routes of the practice
                                        #   (relay of suggestions, requested analyses, naming convention)
features/                               # outside the API
├── SAloha.Features/                    # features container, shared by present and future features
│   ├── Host/                           #   client of the internal port, event cursor, one queue
│   │                                   #   per feature, activation read from the API
│   ├── LanguageModel/                  #   connector, pseudonymisation, schema validation (OPT-20 to OPT-28)
│   ├── TicketTriage/                   #   assisted ticket triage (TRI)
│   └── AssistedCmdb/                   #   assisted CMDB (CMA)
└── SAloha.Mcp/                         # mcp container (MCP), without its own token or internal port
frontend/src/
├── core/
│   ├── features.js                     # switched-on features, read by the registry (OPT-04)
│   ├── pages/admin/                    # + Optional features, Language model
│   └── components/                     # + shared suggestions box
└── modules/
    ├── incident-management/            # + suggestions, "Probable outage" banner
    └── service-configuration-management/  # + assisted CMDB, help with the staging area
tests/
├── SAloha.Api.Tests/                   # core: switched on and off, internal port, suggestions, tokens
└── SAloha.Features.Tests/              # containers, against a simulated API and a fake model server
```

Compose: profiles `fonctionnalites` (`features` container) and `mcp`, a token for the
`features` container, `/mcp` relayed by nginx; both images are published as `edge`
like the others. A future feature is one more folder in
`SAloha.Features`, without an additional image or profile.

#### Steps

Tracking: [#362](https://github.com/chrraj7/S-Aloha/issues/362) and its sub-issues; each step issue
proposes a split into PRs of 10 files at most. An **assigned** issue is blocked by the
dependency it cites, and unassigned when that is merged. One PR per step or per sub-part, its documentation in the same PR (rules 🔜 → ✅, reference, journal,
changelog note), its tests **switched on and off**. All of them touch
sensitive paths (migrations, `Program.cs`, authentication, compose): merged by the
maintainer. Steps 2 and 6 add a project and an image to the CI: `outillage`
label, set by the maintainer.

| Step | Content | Rules | Status |
|---|---|---|---|
| 1 ([#363](https://github.com/chrraj7/S-Aloha/issues/363)) | Core: registry, Administration › Optional features, `GET /api/features`, guard of the routes, origin in the audit log | OPT-01 to OPT-08 | ✅ 2026-11-23 |
| 2 ([#364](https://github.com/chrraj7/S-Aloha/issues/364)) | Contract: internal port, container token, event feed, reads, suggestions and decision; `features` container (host, without a feature) | OPT-10 to OPT-17 | ✅ 2026-11-23 (2a to 2c; `features` container and `fonctionnalites` profile of the compose file; OPT-13, internal reads, with steps 3 and 5) |
| 3 ([#365](https://github.com/chrraj7/S-Aloha/issues/365)) | Assisted ticket triage in the `features` container: vote, impact, correlation by rules and by meaning, probable outage, interface, test set | TRI-01 to TRI-14 | ✅ 2026-11-23 (3a to 3e, #377 to #391: internal reads, vote, impact, correlation, probable outages, interface, measurement, settings, retention, demo mode, calibration of TRI-12); highlighted on 2026-11-24 ([#426](https://github.com/chrraj7/S-Aloha/issues/426)) |
| 4 ([#366](https://github.com/chrraj7/S-Aloha/issues/366)) | Language model: settings, location, pseudonymisation, validation, test, trace | OPT-20 to OPT-28 | ✅ 2026-11-24 (4a settings on the API side, 4b connector in the container, 4c test, trace and page) |
| 5 ([#367](https://github.com/chrraj7/S-Aloha/issues/367)) | Assisted CMDB in the `features` container: analyses, suggestions, merge, help with the staging area, naming convention, test set | CMA-01 to CMA-12 | ✅ 2026-11-24 (5a ✅ #399 to #404, analyses, Rename, Normalise, Reclassify, naming convention, suggestions queue and page; 5b ✅ #406, #407, merge and duplicates; 5c ✅ #411, #415, relate, criticality, help with the staging area; 5d ✅ #421, #423, measurement, settings, test set measured on qwen2.5:7b); highlighted the same day ([#426](https://github.com/chrraj7/S-Aloha/issues/426)) |
| 6 ([#368](https://github.com/chrraj7/S-Aloha/issues/368)) | `mcp` container: personal tokens, read tools, limits | MCP-01 to MCP-09 | ✅ 2026-11-24 (6a, #418 and #419: personal access tokens, API and pages; 6b-1 and 6b-2, #422: `mcp` container, six read tools, marking, limits, log; 6b-3: image `s-aloha-mcp`, `mcp` profile of the compose file, `/mcp` in nginx, CI, acceptance); highlighted the same day ([#426](https://github.com/chrraj7/S-Aloha/issues/426)) |

**Demo mode** (decided on 2026-11-23, [ADR-0009](decisions/adr-0009-public-demo-mode.md)):
it starts the `features` container with **only assisted triage** switched on, which does not require
a language model; the assisted CMDB and the MCP server stay switched off there. Done on 2026-11-23
(#365, 3e): the loader switches triage on and loads its test set, including a probable outage.

**Highlighting** (decision of 2026-11-23): assisted ticket triage, the assisted CMDB
and the MCP server are the three features that S-Aloha highlights in all its
presentations and pages; the connection to Active Directory is now only a prerequisite
for enterprise integration. README, product and Sponsor page have said so since
2026-11-23, announcing the three features for the first stable version. On the
delivery of each one (steps 3, 5 and 6): remove this announcement, add its block to the sign-in
page (which presents only existing features), its screenshots at the top of
the README's preview, and redo the repository's sharing image. **Done on 2026-11-24**
([#426](https://github.com/chrraj7/S-Aloha/issues/426)) for the README (announcements removed,
roadmap trimmed, English part included), the product, the Sponsor page and the sign-in
page, whose four blocks are now the three assisted features and the
console, then the screenshots at the top of the preview (triage entry and probable outage, assisted
CMDB suggestions, MCP server tokens, taken on the test environment) and the sharing
image, uploaded as the repository's social preview the same day.

### Content of the pages (F15)

**Decided on 2026-11-30.** After the redesign of the navigation in workspaces
([#446](https://github.com/chrraj7/S-Aloha/pull/446), [ADR-0027](decisions/adr-0027-navigation-in-workspaces.md)), a page-by-page review of the interface
found **94 findings**, 15 of high severity, 41 medium and 38 low
([audit of 2026-11-30](archives/audit-contenus-2026-11-30.md); the numbers below refer
to it). The serious findings are concentrated in four areas, which affect almost all
the pages:
- the shared record and its form (38, 39, 40, 44, 46);
- the shared register (11, 12);
- the console (1, 2);
- the decision queues (22, 26).

Five pages were mocked up, two variants at most each. The maintainer adopted the
recommendation: **the most complete variant everywhere**. For the record, the target (action
header, transition buttons, context column) is delivered **after** a first step that
protects entry and makes the record accessible. The **screenshots** in `docs/screenshots` are
redone at the end (step 7), once the pages have been reviewed.

#### Steps

Tracking: [#448](https://github.com/chrraj7/S-Aloha/issues/448) and its sub-issues, one per step
([#449](https://github.com/chrraj7/S-Aloha/issues/449) to [#455](https://github.com/chrraj7/S-Aloha/issues/455)).
In delivery order; a step starts when the previous one is merged, unless
stated otherwise. Overall estimate: three to four weeks.

| Step | Content | Findings | Estimate | Status |
|---|---|---|---|---|
| 0 | **Navigation in workspaces**: rail, contextual panel, "Go to" palette, "+ New", queue counters, pinned and recent items; labels "IT service management", "Continual improvement", "Assessments", "Compliance" | menu; 16 and 74 in part, 85 | — | ✅ 2026-11-30 ([#446](https://github.com/chrraj7/S-Aloha/pull/446), [ADR-0027](decisions/adr-0027-navigation-in-workspaces.md)) |
| 1 | **Protected entry and accessibility** of the shared record. 1a: labels associated with the fields (`htmlFor`, `aria-required`), attachment by keyboard, accessible names of the remove buttons. 1b: entry survives the boxes' actions, guard before leaving a changed record, urgent boxes (probable outage, suggestions, legal deadlines) above the form. 1c: fields filtered by status, folded rules, counted tabs, transition shortcuts that prefill the status and flag the required fields | 39, 40, 42, 43, 44, 45, 46, 47, 49, 55, 57, 64; 38 in part | 2 to 3 days, 3 PRs | ✅ 2026-11-30 (1a [#456](https://github.com/chrraj7/S-Aloha/pull/456), 1b [#457](https://github.com/chrraj7/S-Aloha/pull/457), 1c [#458](https://github.com/chrraj7/S-Aloha/pull/458)) |
| 2 | **Console**. 2a (API): five rows at most per list with their total, assisted triage's probable outages in "Urgent", assisted CMDB suggestions in "Decisions" (switched-on features), an incident counted only once. 2b (interface): follow-ups as a table, one row per reason; empty console that offers to declare, request, search; date calculated at rendering | 1 to 6 | 1 to 2 days, 2 PRs | 2a ✅ 2026-11-30 (capped lists and totals on request, probable outages, assisted CMDB suggestions, incident counted once); 2b ✅ 2026-12-01 (five rows and "See the N", follow-ups as a table, empty console that offers the first steps) |
| 3 | **Shared register and declaration of an incident**. 3a (API): paginated register, total returned. 3b: rows as real links, filters, search and page in the address, loading skeleton, labelled fields, reference on one line; predefined incident views (my incidents, not taken over, SLA at risk, major) in the panel. 3c: two-column declaration page, assisted triage next to the fields, "attach" offered before creating a duplicate | 11 to 17, 51 | 2 to 3 days, 3 PRs | ✅ 2026-12-01 (paginated register with its total, filters and page in the address, rows as links, skeleton; incident views in the panel; two-column declaration, "attach" to the same outage) |
| 4 | **Decision queues**. 4a: assisted CMDB, the queue first (launch in a panel, history folded), select all, filters by task, perimeter and CI, batch decisions locked with progress, measurement on one line. 4b: staging area, batch decisions (new API and rule), view filtered and paginated by the API, assisted CMDB suggestion in the list. 4c: record of an asset, "… and go to the next", evidence next to the decision | 22 to 24, 26 to 29, 67, 68 | 3 to 4 days, 3 PRs | ✅ 2026-12-01 (assisted CMDB: the queue first, filters, locked batch with progress; staging area filtered and paginated by the API with the assisted suggestion, batch decisions; next asset, evidence next to the decision) |
| 5 | **Access tokens and quick fixes**. 5a: getting the MCP server started in three steps (create, configure with a prefilled example, check through the last use), "Copy" that confirms, announced errors. 5b and following: prerequisites of the optional features at the top of the page (78, 79); change of SSH key or certificate in "Urgent" and as a notification (75); return to the requested page after sign-in and announced error (83, 84); request catalogue as "Request" cards (34); navigable change schedule, freezes laid over the weeks (32, 33); "unanswered" questionnaire (61); shared message component and confirmation dialog (88, 92); rule identifiers removed from the displayed texts (25, 94) | 72 to 74; 25, 32 to 34, 61, 75, 78, 79, 83, 84, 88, 92, 94 | 1 day, then about 5 days | ✅ 2026-12-01 (5a to 5c: getting the MCP server started in three steps, shared message and confirmation dialog, states and prerequisites of the optional features at the top; 5d to 5i: changed host key in the console and as a notification, return to the requested page, catalogue as cards, navigable schedule with the freezes, questionnaire that helps to finish, texts without rule identifiers) |
| 6 | **Target record**, practice by practice (incident, then notification, request, change, the others afterwards): action header, transitions as named buttons each of which opens a dialog that asks only for its fields, the Admin's forced transition in "More", information read-only in blocks with "Edit" per block, context column (triage, same outage, underlying cause, similar cases), opening on the useful tab (Reading, Questionnaire, Board); regulatory notification with a countdown, a timeline of the legal steps and "Mark as sent" with the preview of the frozen content. The problem's record first joins the shared record | 38, 41, 48, 50, 52, 53, 58, 60, 63, 65, 66, 70 | 5 to 8 days | ✅ 2026-12-01 (all the practices: steps as named buttons and their dialogs, "⋯ More", read-only blocks, context column, useful tab; notification: time remaining, timeline, sending with the frozen content; problem on the shared record) |
| 7 | **Screenshots and highlighting**: `docs/screenshots` (29 screenshots) and sharing image redone, README preview. The screenshots of assisted triage and of the assisted CMDB require the embeddings and a language model | — | 1 day | ✅ 2026-12-01 (29 screenshots and sharing image taken on the test environment up to date with `main`, the three assisted features switched on; two defects seen along the way and fixed: tabs of a record with a context column, triage suggestions below the similar cases, [#469](https://github.com/chrraj7/S-Aloha/pull/469); layout of the optional features flagged by the maintainer, [#471](https://github.com/chrraj7/S-Aloha/pull/471)) |

**Remaining findings**, outside the steps, reviewed on 2026-12-01 on `main` after step 7 and
opened as issues:
- **handled on 2026-12-05**: problem register and corrective actions, 18 to 21
  ([#473](https://github.com/chrraj7/S-Aloha/issues/473), PR [#487](https://github.com/chrraj7/S-Aloha/pull/487)); standard change models, 36, 37 ([#474](https://github.com/chrraj7/S-Aloha/issues/474), [#488](https://github.com/chrraj7/S-Aloha/pull/488));
  arrangement of the records, 56, 59, 62, 71 ([#475](https://github.com/chrraj7/S-Aloha/issues/475), [#489](https://github.com/chrraj7/S-Aloha/pull/489)); tabs, 90 ([#477](https://github.com/chrraj7/S-Aloha/issues/477), [#490](https://github.com/chrraj7/S-Aloha/pull/490));
  loading, 89 ([#476](https://github.com/chrraj7/S-Aloha/issues/476), [#491](https://github.com/chrraj7/S-Aloha/pull/491)); quality of the assisted features in the reporting, 10
  ([#472](https://github.com/chrraj7/S-Aloha/issues/472), [#492](https://github.com/chrraj7/S-Aloha/pull/492), REP-70, TRI-15, CMA-13, decision of 2026-12-05: restricted to the managed
  perimeters); inventory, 30, 31 ([#480](https://github.com/chrraj7/S-Aloha/issues/480), [#493](https://github.com/chrraj7/S-Aloha/pull/493)); reporting, 7 to 9 ([#479](https://github.com/chrraj7/S-Aloha/issues/479), [#494](https://github.com/chrraj7/S-Aloha/pull/494));
  settings, 76, 81, 82 ([#481](https://github.com/chrraj7/S-Aloha/issues/481), [#495](https://github.com/chrraj7/S-Aloha/pull/495)); consistency of statuses, dates and styles, 87, 91,
  93 ([#482](https://github.com/chrraj7/S-Aloha/issues/482), [#496](https://github.com/chrraj7/S-Aloha/pull/496)). The four `good first issue`s were handled too (decision of
  2026-12-05);
- **handled on 2026-12-09**: NIS 2 labels, 6, 62, 77 ([#478](https://github.com/chrraj7/S-Aloha/issues/478), closed on 2026-12-09 by [#533](https://github.com/chrraj7/S-Aloha/pull/533)); F12 abandoned on 2026-12-05, the page keeps the title "NIS 2 framework";
- **settled by steps 5 and 6**: 35 (catalogue management columns reserved for
  managers), 54 (problem record read-only in blocks), 69 and 80 (shared confirmation
  dialog);
- **decided on 2026-12-01**: 86, the sign-in page presents the three assisted features
  even when switched off: assumed, it is a presentation page (highlighting decided on 2026-11-23).

#### Rules of the workstream

- **One PR per sub-part** (1a, 1b…), its documentation in the same PR: the interface
  reference (`docs/reference/frontend.md`), the rules of the practice touched, the journal,
  a changelog note. A fixed finding is cited by its number in the PR and
  the journal.
- **Tests**: each new behaviour has its interface test; a new or
  changed route has its API test. Accessibility checked by keyboard and screen reader on the page
  touched: labels, focus, roles, contrast of 4.5:1.
- **No empty page**, and an assisted feature appears only when switched on.
- **The API's contracts do not break their clients**: the mobile application and the MCP
  server read the registers. The pagination of step 3a keeps the response body (an
  array) and returns the total separately; to be confirmed in the step's PR.
- **New rules** written before the code, in the same PR: blocks of the console (step 2,
  [business rules § 2](reference/business-rules.md#2-consoles-per-role)), batch decisions of the staging area
  (step 4b), key change alert (step 5).
- For cloud agents, the split rules of F14 apply: 10 files at most per
  PR, documentation included.

### Organisation (F16)

**Decided on 2026-12-07.** S-Aloha had no notion of an organisation: its name hard-coded
(title, panel, sign-in page, email subject), no logo, and time taken from four
sources that do not agree — "today" in UTC on the server side (about twenty calls),
display in the browser's time zone (dates without a time included, hence the day before west of
Greenwich), a service without a time zone in UTC, the discovery through an environment variable. The
daily digest leaves 24 hours after the previous one, at a time that drifts.

Maintainer's decisions ([ADR-0029](decisions/adr-0029-organisation-identity-and-time.md)):
co-branding (the "Source code · AGPLv3" link cannot be set); times in the
organisation's time zone for all users; a service without a time zone follows the organisation's;
without a name or logo set, nothing changes on screen; the regulatory identity (company name,
legal identifier, default NIS 2 category, CISO and DPO contacts) later.

#### Steps

| Step | Content | Rules |
|---|---|---|
| 0 | Specification (this decision) | — |
| **1a-1. Time, API side** (done on 2026-12-07, [#523](https://github.com/chrraj7/S-Aloha/pull/523)) | Time zone setting, initial value taken from `Discovery:TimeZone`; organisation clock instead of the UTC calculations; services without a time zone; discovery; daily digest at a fixed time; Health if the time zone cannot be found | ORG-10, ORG-12, ORG-15, ORG-17, ORG-18 ✅ |
| **1a-2. Time, interface side** (done on 2026-12-07, [#524](https://github.com/chrraj7/S-Aloha/pull/524)) | Display and entry of times in the organisation's time zone, calendar dates never converted; Administration › Organisation page (Time card); default calendar of a new service; CSV exports | ORG-11, ORG-13, ORG-14, ORG-16 ✅ |
| **1b. Identity** (done on 2026-12-07, [#525](https://github.com/chrraj7/S-Aloha/pull/525)) | Name, short name, light and dark logo, sign-in message, support contact; panel, sign-in page, tab title, email subject and footer, error pages; Administration › Organisation page with a preview | ORG-01 to ORG-07 ✅ |
| 2. Regulatory identity | With a real need from the NIS 2 assessments or the notifications | to be written |

#### Rules of the workstream

- One PR per step, its documentation in the same PR, a changelog note: the
  move from UTC to the organisation's time zone for the services without a time zone (ORG-15) is announced there.
- Tests to the west and to the east of Greenwich (Pacific/Tahiti, Pacific/Noumea), on the API side through a
  simulated clock, on the interface side through a workstation time zone different from the organisation's.
- Checked in 1a-1: the API's image (`aspnet:10.0`, Ubuntu 24.04) carries tzdata; the SLA deadlines
  are calculated at creation and kept, so ORG-15 applies only to the incidents created after
  the upgrade (the changelog says so).
- Noted in 1a-2 and fixed in the same PR: four day calculations were still in UTC on the API side
  (dated follow-ups, current week of the dashboard, NIS 2 evidence of the discovery, SLAs to
  review); the due date of a request entered as a day became overdue on its own day west of
  Greenwich.
- Noted in 1b and fixed in the same PR: the notification emails still gave the
  times in UTC; the audit log's "reference" filter did not find a setting
  ("Organisation", "Mail"), as case mattered.
- After the merge of 1b: a screenshot of Administration › Organisation (protocol § 2), at the
  maintainer's request (done on 2026-12-09); the mobile application has read the name, the logo, the message
  and the support contact since 2026-12-11 ([S-Aloha Mobile#13](https://github.com/chrraj7/S-Aloha-mobile/pull/13),
  issue [#8](https://github.com/chrraj7/S-Aloha-mobile/issues/8) opened on 2026-12-07); the time zone waits for its first
  screen that shows a time.

### Assisted drafting (F17)

**Decided and specified on 2026-12-07.** Part of a service desk's work is
text that is not written: the knowledge article after a resolved incident, the review of a
major incident reconstructed by hand. Assisted drafting prepares its draft, on
request; a person rereads it, changes it, accepts or dismisses it, and remains its author.
A chat assistant built into the console was set aside: free discussion goes through the
MCP server ([ADR-0030](decisions/adr-0030-assisted-drafting.md), alternatives).

Maintainer's decisions (2026-12-07): first batch **Article** and **Major incident review**;
on request only, with a prompt calculated without a model; code after the launch, then from
now on (decision of the same evening). Review of
the specification the same evening, seven recommendations adopted: draft visible to and decided by
its requester alone; never recalculated, even when the record changes (automatic closure of an
incident); dates and times in the imposed format `DD/MM/YYYY HH:mm` so that the fact check
is calculable; work notes kept in the sources and flagged at review; limit of
requests per hour as an Admin setting; side-by-side review in a frame the height of the
screen; amendments of OPT-14, OPT-15 and OPT-28. And four answers: a request goes before
a background analysis; the review fills the problem's description if it is empty, otherwise is
added to it under a subheading; the numbers rule is measured at calibration; drafts in English in this edition (in French on `main`).

#### Steps

| Step | Content | Rules |
|---|---|---|
| 0 | Specification (this decision) | — |
| 1. API ✅ (2026-12-08) | Requests (table, routes, event queue), text suggestions with their requester (`Proposals.After` widened, migration), acceptance by creation of the article, internal reads of the sources with the requester's rights (the record and its links, comments, timeline), settings, origin "Assisted drafting" | RED-10 ✅; RED-03, RED-04, RED-09, RED-13, RED-14 on the API side |
| 2. Container ✅ (2026-12-08) | `AssistedDrafting/`: priority queue over background analyses, sources, versioned instructions, schemas, fact check, visibility, submission of suggestions | RED-01, RED-03 to RED-07, RED-14 ✅; RED-08 on the container side |
| 3. Interface ✅ (2026-12-08) | Prompt and "Knowledge" box of the incident record, button of the problem record, state of the request, side-by-side review, administration page | RED-02, RED-08, RED-09, RED-13 ✅ |
| 4. Calibration and measurement | Measurement and reporting (REP-70) ✅, fictitious set `demo/donnees/redaction-assistee.json` and measurement script ✅ (2026-12-08); measurement done on the AMD on 2026-12-11 (qwen2.5:7b: article 96 % conforming and 90 % covering the facts, review 100 % and 100 %), both tasks stay offered by default; the maintainer's review score on 10 drafts remains | RED-11 ✅; RED-12 (the measurement) |
| 5. Highlighting ✅ (decided on 2026-12-08) | Maintainer's decision: **no highlighting** of assisted drafting; it does not join assisted triage, the assisted CMDB and the MCP server at the top of the presentations (README, product, sponsor) | — |

#### Rules of the workstream

- One PR per step, its documentation in the same PR, a changelog note. Planned
  after the launch (after 2027-01-26), the code starts from 2026-12-08 (maintainer's
  decision of the evening of 2026-12-07).
- The model used at calibration (qwen2.5:7b on-premises) must write readable text: the
  measurement will say so; a task below 70 % is switched off by default.
- No text leaves S-Aloha in this batch (no email, no copy to a messaging tool); the
  reminder and the summary of a thread form a second batch, to be decided.
- The demo stack sets no organisation name for the December screenshots;
  a screenshot dedicated to Administration › Organisation follows step 1b.

### CMDB mapping and resilience (F19)

**Proposed by the maintainer and specified on 2026-12-09.** The CMDB already carries the relationships, the transitive impact
view and the supported services, but it reads record by record. F19 draws it
for the organisation's **resilience**: see what a service depends on, what an outage
affects, what is critical, and **prepare the rebuild from now on**, with a calculated
evidence for NIS 2. Nothing in it uses a language model: everything is calculated from the CMDB
([ADR-0031](decisions/adr-0031-mapping-and-resilience.md), [reference](reference/mapping-and-resilience.md)).

Maintainer's decisions (2026-12-09), on the review of the proposal:
- the map keeps the **three tiers** of the proposal (Tier 2 Business, Tier 1 Applications and
  data, Tier 0 Infrastructure and technical components), without changing them; the CMDB's three-layer
  model stays as it is;
- Tier 2 (business) is the **service catalogue**, enriched with a target RTO and RPO, without
  a new "business process" object;
- the **data** become a CI type, with the relationships *Owns*, *Reads* and *Writes*;
- the drawing goes through **React Flow** (`@xyflow/react`), on pages loaded separately, in the
  theme's colours, with a table view; the TypeScript, Tailwind and Shadcn/UI stack of the
  proposal is not adopted (ADR-0004, ADR-0005);
- the three parts (map, impact analysis, rebuild) are specified at once, and the
  rebuild sheet enters from the model;
- business impact analysis and recovery exercises stay outside the workstream: a separate
  practice, service continuity management, may follow;
- specification on 2026-12-09, code straight away; the proposal submitted the same day (#544) is
  removed from the repository by the specification PR, this section and the reference replace it.

#### Steps

| Step | Content | Rules |
|---|---|---|
| 0 | Specification (this decision) | — |
| 1. Model and API ✅ (2026-12-09) | Data type and its relationships, target RTO and RPO of the services, rebuild sheet and restoration tests (migration); maps of a service, a CI and the CMDB, perimeters applied; step-by-step degradation | CAR-01 to CAR-09 ✅; CAR-15, CAR-17 on the API side |
| 2. Map interface ✅ (2026-12-09) | Mapping pages with React Flow, loaded separately; table view; "Map" and "Rebuild" tabs of the records; entry of the continuity data | CAR-10, CAR-11, CAR-15 ✅; CAR-17 on the interface side |
| 3. Resilience ✅ (2026-12-09) | Simulation of an outage, continuity consistency, critical components; rebuild order in waves, estimated duration and critical path, export; follow-ups of the restoration tests | CAR-12 to CAR-14, CAR-16 to CAR-18 ✅ |
| 4. NIS 2 and steering ✅ (2026-12-09) | Calculated evidence of resilience, indicators of the configuration reporting, MCP tool `service_map` | CAR-19 to CAR-21 ✅ |
| 5. Screenshots and highlighting ✅ (2026-12-09, 2026-12-10) | Screenshots of the map, its rebuild plan and the Resilience page (31 to 33, local demo stack, #550). **Highlighting decided on 2026-12-09, done on 2026-12-10**: mapping and resilience, S-Aloha's pillar for NIS 2, join the features at the top of the presentations (README in French and English: tagline, section, preview, roadmap; product; Sponsor). The sign-in page, the sharing image and the repository's description stay those of the assisted features: to be decided | — |

#### Rules of the workstream

- One PR per step, its documentation in the same PR, a changelog note.
- The PR of step 2 adds `@xyflow/react`: the "Added dependencies" check flags it, the
  PR points to ADR-0031; the rest of the interface does not load the library.
- The calculations (layers, paths, waves, durations, inconsistencies) are tested in the
  API's tests, on graphs built for the occasion, cycles and perimeters included.
- Redundancy (*k* members out of *n*) is not modelled: every dependency is necessary; to be
  reopened with a real need.

#### Decided follow-up

Maintainer's decision of 2026-12-09: after F19, two complements, to be specified in due course.
- **Tracking of exercises**: the organisation's recovery and crisis exercises, their
  programme and their results (NIS 2 theme “Exercises, tests and drills”).
- **Steering of the organisation's rebuild capability**: overall view and change
  over time.

### Leaving the MVP

**All the practices left the MVP on 2026-10-16.** A practice lost the mention
**(MVP)** when the shared prerequisites were in place — batch 1, comments (SOC-24) and
notifications (SOC-21), all done on 2026-10-13 — and all its exit rules
(core of batch 2) were ✅:

| Date | Practices | Reservations accepted |
|---|---|---|
| — | Problems (reference practice, never in MVP; last rules PRB-10, PRB-25, PRB-27 on 2026-10-13) | |
| 2026-10-13 | Knowledge, Configuration, NIS 2 compliance | RAG-10 pending; attachments of NIS-08 with SOC-25 |
| 2026-10-14 | Service levels, Continual improvement, Incidents, Requests | SLM-21 and tasks (REQ-24, REQ-25) in batch 3; request template optional; compliance target of an SLA optional |
| 2026-10-16 | Changes, Projects | CIs concerned of a standard model to come |

The detail rule by rule is in the journals of
[2026-10-13](archives/journal-2026-10-13.md), [2026-10-14](archives/journal-2026-10-14.md)
and [2026-10-16](archives/journal-2026-10-16.md).

## 8. Community and funding

Welcoming contributors and funding the project; public channels and benefits:
[Sponsor S-Aloha](sponsoring.md).

| # | Workstream | Who |
|---|---|---|
| ~~C2~~ | ~~Code of conduct, `.github/FUNDING.yml`~~ — done on 2026-10-23 (Contributor Covenant 2.1, private reporting through GitHub's "Report content": switch on **Settings › Moderation options › Reported content** of the repository) | code + action |
| ~~C5~~ | ~~Public GitHub Projects board fed by this plan~~ — done on 2026-10-23: [S-Aloha — roadmap](https://github.com/users/chrraj7/projects/3) (open issues and remaining workstreams) | action |
| ~~C6~~ | ~~Activate GitHub Sponsors~~ (public profile, goal "5 monthly sponsors"); **tiers** decided on 2026-10-23 — Supporter $5, Bronze $25, Silver $100, Gold $500 per month ([Sponsor](sponsoring.md)) — created on the Sponsors page on 2026-10-23 — settled ([ADR-0011](decisions/adr-0011-funding-sponsoring-and-services.md)) | action |
| C7 | Launch **at the stable version** (decision of 2026-10-23), **postponed without a date** (decision of 2026-12-11: "we will wait as long as it takes", the product first; it was planned for January 2027 on v1.1.0, decision of 2026-12-05): LinuxFr, Reddit, AlternativeTo, Framalibre (texts to redo on the version that comes out); the repository's social preview: sharing image redone and uploaded on 2026-11-24 with the three assisted features ([protocol § 2](documentation-protocol.md#2-update-the-reference)); awesome-selfhosted **4 months after the first stable version** (a first version more than 4 months old is required; the withdrawn pre-releases no longer count) | action |
| C8 | Online demo reset every night | decision |
| C9 | `GOVERNANCE.md` from the second regular contributor | decision |
