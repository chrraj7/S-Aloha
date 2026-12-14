# Changelog

The notable changes of each version, for those who install and upgrade S-Aloha.
Format inspired by [Keep a Changelog](https://keepachangelog.com/en/1.1.0/); versions follow
[semantic versioning](https://semver.org/).

The first published version is **1.0.0**, stable. The pre-releases 0.1.0 and 0.2.0 were
withdrawn on 2026-10-23; their sections, kept below, have become dated stages of the
development. Read the **Upgrading** section of each version before upgrading an
installation.

The day-to-day detail (subjects handled, reasons, commits) is in the
[journals](docs/archives/readme.md); the full notes of each version in the
[releases](https://github.com/chrraj7/S-Aloha/releases). The notes of the
latest merges wait in [`changelog.d/`](changelog.d/readme.md) to be poured
below, every Monday.

## Unreleased

### Added

- **CMDB mapping** (F19, step 2; [ADR-0031](docs/decisions/adr-0031-mapping-and-resilience.md)): Configuration › Service mapping draws the CMDB in three tiers (Tier 2 Business, Tier 1 Applications and data, Tier 0 Infrastructure and technical components), with filters (perimeter, environment, tier, type, criticality, service), searching for an element, zoom, an overview and arrows that follow the spread of a failure (CAR-07, CAR-10). Each map has its table view, exportable as CSV (CAR-11). A service's record gains a “Service mapping” tab (CAR-05); a CI's record, “See on the map” (CAR-06). The drawing library (React Flow) is loaded only when a map is shown.
- **Rebuild**: a CI's record gains a “Rebuild” tab: duration, recovery site, procedure designated by the reference of a knowledge article, automation, confidence level. The record says what is missing for it to be complete. The owner or a manager records the restoration tests there (CAR-15, CAR-17).

- **CMDB mapping, API side** (F19, step 1; [ADR-0031](docs/decisions/adr-0031-mapping-and-resilience.md)): maps of a service (`GET /api/services/{id}/map`), of a CI (`GET /api/configuration-items/{id}/map?depth=`) and of the filtered CMDB (`GET /api/configuration-items/map`), in three tiers: Tier 2 Business (the services), Tier 1 Applications and data, Tier 0 Infrastructure and technical components (CAR-01, CAR-05 to CAR-07). A CI of another perimeter appears there without being described, and the map continues beyond it (CAR-08). The drawing follows with step 2.
- **Data**: a “Data” CI type (data set: RTO, RPO, GDPR) and the relations *Owns*, *Reads* and *Writes*, from an application to data; the loss of the data affects the applications that use it, and data have at most one owning application (CAR-02, CAR-03).
- **Continuity of a service**: target RTO and RPO, entered on the service's record (CAR-04).
- **Rebuild, API side**: rebuild sheet of a CI (duration, recovery site, procedure drawn from a knowledge article, automation, confidence) and restoration tests, recorded by the CI's owner or a manager (CAR-15, CAR-17); the tab follows with step 2.

- **NIS 2 evidence of resilience** (F19, step 4; [ADR-0031](docs/decisions/adr-0031-mapping-and-resilience.md)): on a requirement about mapping, business continuity and recovery, or exercises and tests, “Attach the state of resilience” adds a piece of evidence frozen at its date, computed in the assessment's perimeter. It counts:
  - the mapped services, those that have a target RTO and RPO, those whose rebuild meets the RTO;
  - the critical components with a complete sheet;
  - the restoration tests up to date, failed or never done;
  - the continuity gaps.

  It is attached next to the discovery one, and the export carries it (CAR-19).
- **Resilience indicators** in the configuration reporting, for managers, with their export (CAR-20).
- **MCP server**: a read-only `service_map` tool. For a service, it gives its map, its continuity gaps and its rebuild order; for a CI, its map. “My work” also carries the restoration tests to redo (CAR-21).

- **Resilience** (F19, step 3; [ADR-0031](docs/decisions/adr-0031-mapping-and-resilience.md)):
  - **Simulating a failure** on the map: a chosen element, what it affects step by step up to the services, without changing or notifying anything (CAR-12).
  - **Continuity gaps** of a service, flagged on its map and in Configuration › Resilience, without blocking (CAR-13):
    - an application or data slower to restore than its target RTO, or without an RTO;
    - data with an RPO longer than its target RPO;
    - an estimated rebuild duration beyond the target RTO.
  - **Critical components**: the CIs whose loss affects a service of High criticality or a Vital application, ranked by services affected, with the state of their rebuild sheet (CAR-14).
  - **A service's “Rebuild” tab**: the rebuild order in waves and the duration estimated by the critical path, compared with the target RTO (CAR-16, CAR-18).
    - A CI without a duration makes the estimate incomplete and is named.
    - A dependency cycle is flagged, without an order.
    - CSV export and printing, to attach to the recovery plan.
  - **Restoration tests to redo**: CIs a service depends on, without a successful test for 12 months. They appear in the console (My work for the owner, Follow-ups for the managers) and in Configuration › Resilience (CAR-17).

- **Inventory agent, S-Aloha side**: in Network discovery, an “Inventory
  agents” tab creates the enrolment tokens of a perimeter (shown only once), tracks and
  revokes the agents, and sets how often they send (every 24 hours by default). An enrolled agent
  drops the inventory of its workstation into the staging area, source “Agent”, reconciled like the
  other assets; an agent silent for 30 days or behind in version is flagged in
  the console's follow-ups (CFG-58 to CFG-62). The agent's executable follows.

- **Inventory agent**: a light service for Windows x64 and Linux x64 workstations that
  agentless discovery does not query. Enrolled with a perimeter token (erased afterwards), it
  sends the workstation's inventory (system, vendor, model, serial number, interfaces,
  software, services) to the staging area, at startup then at the perimeter's interval, over
  HTTPS only, on the organisation's network; no user data.
  `saloha-agent inventory` shows what would be sent. Installation scripts provided
  (Windows service under `LocalService`, hardened systemd unit); full documentation in
  the reference, “Inventory agent” page (CFG-63).

- **Inventory agent published with each version**: the release carries its Windows x64
  (`saloha-agent.exe`, `install.ps1`) and Linux x64 (binary, `install.sh`, systemd unit) archives,
  `SHA256SUMS` and a provenance attestation from the CI, verifiable with
  `gh attestation verify`; neither code signing nor automatic updates (CFG-64).

- **English edition, publication**: development images `edge-en`, published at each merge into `pub/en` (`S_ALOHA_VERSION=edge-en`); the documentation site carries the English edition under `/en/`, the French one at the root, each with a link to the other; CodeQL analyses the pull requests to `pub/en` and its pushes.

- **Projects**: three predefined register views in the menu of the Projects space, as for incidents: “My projects” (those I lead), “Scoping” and “In progress”.

- **NIS 2 evidence of discovery**: on a requirement about inventory, mapping or
  maintenance in operational condition, “Attach the state of discovery” adds to the answer the state of the
  assessment's perimeter, frozen at its date: CIs by type, staging area, unknown assets,
  end-of-support dates passed or near, last successful scan, active and
  silent inventory agents. Only one per answer: attaching it again replaces it; the export cites it by
  its dated title (NIS-25).

- **Configurable NIS 2 framework**: the Admin imports a complete structure as CSV or XLSX
  (Configuration › NIS 2 framework: check, then save; a faulty row refuses the
  file), which replaces the embedded ReCyF as the current version; they export it to
  modify it and can go back to the embedded structure (NIS-26). Validated assessments keep
  the requirements they assessed.
- **Levels and maturity by levels**: each requirement can carry a level from 2 to 5, set
  by the Admin; when all the assessed requirements have one, maturity is the highest
  level fully scored 3, otherwise the score thresholds remain the rule (NIS-27, NIS-28). The
  summary, the export and reporting state the rule applied.

- **Organisation identity**: in Administration › Organisation, the Admin sets the name and the short name of the organisation, a message for the sign-in page, the support contact (email, phone, link) and a logo for a light background and for a dark background, with a preview of the panel and the sign-in page in both themes; each change is recorded in the audit log (ORG-01, ORG-03, ORG-05, ORG-06).
- **Co-branding**: the organisation's logo and name move to the top of the navigation panel, the sign-in page and the tab title; S-Aloha stays named, and the “Source code · AGPLv3” link stays on the sign-in page and in the navigation. Without a setting, nothing changes on screen (ORG-02, ORG-04).
- **Support**: the support contact appears on the sign-in page, on the error pages and at the foot of emails (ORG-06).
- **Public reading**: `GET /api/organisation` returns, without signing in, the name, the short name, the message, the support contact, the presence and version of the logos, and the time zone; `GET /api/organisation/logo` serves the logos (ORG-05, ORG-07).

- **Organisation**: the Admin sets the organisation's time zone, the working calendar offered to new services and the time of the daily digest (`GET/PUT /api/admin/settings/organisation`, ORG-10, ORG-16, ORG-18); the Health page says whether the time zone is found. On upgrade, the time zone takes the value of `Discovery:TimeZone`, otherwise `Europe/Paris`.

- **Administration › Organisation**: a page for the Admin, “Time” card — organisation's time zone chosen from a list with search, organisation time, working calendar offered to new services, time of the daily digest (ORG-10, ORG-16, ORG-18).
- **New service**: its form is prefilled with the organisation's working calendar (days, time range, public holidays), with no effect on existing services (ORG-16).

- **Projects**: “Portfolio” page in the Projects space — projects in progress or suspended, average progress, projects out of tolerance, open and critical risks, progress table (out of tolerance first), projects by method and risk matrix (PRJ-35). The Projects space has two sub-entries: “Register” and “Portfolio”.

- **Assisted drafting, API side** (F17, step 1; [ADR-0030](docs/decisions/adr-0030-assisted-drafting.md)): a draft request is made on demand, for an article drawn from a resolved or closed incident, or for the review of a major incident on the linked problem (`POST /api/assisted-drafting/requests`). Only one open request per task and per record, 20 per user per hour, failed without news from the container within 10 minutes (RED-04). The request keeps its requester's rights: the sources are read with them, work notes included if they are entitled to them (RED-03). The draft is visible and decided only by its requester, and is never recomputed: a record that changed is only flagged (RED-09). An accepted article draft becomes an article with the Draft status, linked to the incident, whose author is the one who accepts (four eyes of KB-16 unchanged); a review fills in the problem's description, or is added to it under the subheading “Major incident review”. The audit log carries the origin “Assisted drafting” (RED-10). Admin settings: tasks offered, bounds of the sources, requests per hour, timeout (RED-13). The container and the interface follow: until then, the feature stays unavailable.

- **Assisted drafting, container side** (F17, step 2): the `features` container declares assisted drafting and handles the draft requests. It reads the sources with the requester's rights (for a review, only the major incidents and the children they can see), pseudonymises them — people named by the record and comment authors included —, calls the language model with priority over background analyses, then drops the whole draft (RED-01, RED-03 to RED-05). The output is validated by its schema, and the review must have its four parts in order. Every reference, date, time and number of the draft must appear in the sources, otherwise the draft is discarded and counted separately (RED-06, RED-07). An article draft restores neither account nor email, and flags the host names, addresses and work notes it relies on (RED-08). A failed model or two discarded drafts make the request fail, with its reason. The interface follows (step 3): until then, nothing appears on screen.

- **Assisted drafting, interface side** (F17, step 3). On a resolved or closed incident whose resolution is filled in, a “Knowledge” panel lists the linked articles, or invites to prepare an article draft (RED-02); on a problem linked to a major incident, its manager can prepare the major incident review. The request follows its course (“Being prepared…”); one can leave the page, the draft waits on the record; on failure, the reason and “Try again”. Only the requester reviews the draft, side by side with its sources, edits it (Markdown preview), then creates the article draft, fills in the problem's description, redoes it or discards it, with the RED-08 warnings and the changed record shown above (RED-09). Administration › Optional features › Assisted drafting: the settings (RED-13). Measurement and calibration remain (step 4) before enabling it.

- **Assisted drafting, measurement** (F17, step 4; RED-11). In Administration › Optional features › Assisted drafting, the measurement per task over 30 and 90 days:
  - drafts accepted as they are, corrected (with the average share of the text reworked), rejected, expired;
  - drafts discarded by validation (form, facts absent from the sources);
  - requests finished and failed, and their duration;
  - for articles, the share published within 30 days.

  A task mostly rejected is flagged. Managers read the decisions in reporting, Assisted features tab, for their perimeters (REP-70). During preparation, the screen gives the usual duration of a request.
- **Assisted drafting test set** (RED-12): `demo/donnees/redaction-assistee.json`, 30 resolved incidents and 6 fictitious major incidents, with the facts each draft must take up. The measurement on a real model is launched with `RED_CALIBRATION_URL` (`tests/SAloha.Features.Tests/DraftingCalibrationTests.cs`).

- **Registers**: each register states its order (“Most recent first”) and is sorted by its headers — Reference and Status everywhere, Priority for incidents and problems, Deadline for requests and improvements; the sort is read in the address. The API accepts the `sort` parameter on a practice's list (`sort=priority`, `sort=-dueDate`).

### Changed

- **Configuration › Resilience**: the list of services reads the CMDB only once for all services, instead of once per service; its response time no longer grows with their number (CAR-13, CAR-18, #565).

- **Administration and settings**: the Organisation page now has a single “Save” for identity and time (logos are still applied as soon as they are uploaded, and the page says so); a file is chosen everywhere with a button (NIS 2 framework, CI import, logos); the assignment field of a perimeter has a name; a deleted perimeter reads in grey without fading its “Restore” button.

- **Records**: the filled button is the first step that moves forward (“Resolve” on an incident in progress, “Close” on a resolved incident, “Confirm the closure” on a fulfilled request, “Validate” on an assessment in progress), placed first; the steps that stop or go back (“Retire”, “Suspend”, “Archive”, “Mark expired”, “Reopen”, “Back to draft”…) stay outlined, and a record without a step that moves forward no longer has a filled button.

- **Service mapping**: a relation that skips a row of the map turns at a right angle to the right of the column, instead of crossing the elements placed between its two ends; all labels stay readable (CAR-10).

- **Degraded service**: a service is flagged degraded as soon as a CI it depends on, even indirectly, is out of service, and no longer only a CI linked to it; the service's record gives the path (CFG-18, CAR-09).

- **On a phone**: the eleven registers, the corrective actions and the Assisted CMDB proposals show one card per row instead of a table to swipe sideways; each value carries the name of its column, and “Apply” and “Reject” stay in the card.

- **Service mapping**: on a phone, the filters fold under a “Filters” button, which says how many are set (“Filters (2)”); the map or the table is shown without having to scroll through six lists. On a large screen, nothing changes.

- **Service mapping**: the map opens at a readable scale, even if it shows only part of a large CMDB (“Show all” gives the overview, “Readable view” goes back to it); on a phone, the table view opens first; each element of the map carries the icon of its type (server, network, storage, database…).

- **Configuration**: inventory without a pressed tile on opening, “Not specified” in grey text rather than as a badge; rebuild sheet read like the other records, restoration test entered under visible labels; naming convention with areas that grow with the text and the “Save” button stuck to the bottom of the screen; network discovery: a single create button when no task exists.

- **Registers**: while a record is being created, the form takes the place of the list and its filters instead of opening above them; “← Back to the register” brings back the list.

- **Demo mode**: the sample data include resilience (continuity targets, rebuild sheets, restoration tests), a filled-in NIS 2 self-assessment, a security incident and its notification to the ANSSI, and two projects.

- **Interface (internal)**: the historical colour aliases are removed in favour of the tokens, inline text sizes go through the type scale, the identifiers of six forms and dialogs are unique (`useId`); the help text of the email preferences goes back up to the size of help texts (it went down to 10.8 px). No other visible change.

- **Interface (internal)**: the administration pages (users, organisation, duplicates, search index, perimeters, optional features and their settings, health, audit log) and an account's preferences (emails, access tokens) no longer have inline styles (27 replaced by classes, with identical rendering, checked by screenshots); the cap on inline styles moves to 85 in total.

- **Interface (internal)**: a service's detail, the staging area, the CI import, resilience, the inventory, rebuild, root cause analyses, corrective actions, the problem and change registers, the change schedule, the follow-up of an improvement and the sent versions of a notification no longer have inline styles (35 replaced by classes, with identical rendering, checked by screenshots); the cap on inline styles moves to 50 in total.

- **Interface (internal)**: the last inline styles with a fixed value disappear (35, in the common components of records and registers, the emblem, reporting, the board and the burndown of an agile project), replaced by classes with identical rendering, checked by screenshots; only 15 remain, all computed (width of a bar, indent by depth…), and the consistency test now refuses an inline style made only of literals.

- **Interface (internal)**: a problem's record and network discovery no longer have inline styles (45 replaced by classes, with identical rendering, checked by screenshots); the cap on the interface's inline styles moves from 400 to 335, and from 25 to 21 per file.

- **Interface (internal)**: a CI's record and the NIS 2 framework no longer have inline styles, apart from the computed indent of the impact view (40 replaced by classes, with identical rendering, checked by screenshots); the cap on inline styles moves to 295 in total and 17 per file.

- **Interface (internal)**: an assessment's questionnaire and an article's record no longer have inline styles (30 replaced by classes, with identical rendering, checked by screenshots); the common message (`Notice`) accepts a class; the cap on inline styles moves to 265 in total and 15 per file.

- **Interface (internal)**: the records of an agreement, a perimeter and an incident, and an assessment's summary, no longer have inline styles, apart from the computed length of a bar (37 replaced by classes, with identical rendering, checked by screenshots); the cap on inline styles moves to 230 in total.

- **Interface (internal)**: a request's record, the request catalogue, a project's overview and the platform settings no longer have inline styles (33 replaced by classes, with identical rendering, checked by screenshots); the cap on inline styles moves to 195 in total.

- **Interface (internal)**: the Assisted CMDB, the map panel, the language model settings and “Search first” no longer have inline styles (25 replaced by classes, with identical rendering, checked by screenshots); the cap on inline styles moves to 170 in total.

- **Interface (internal)**: the record of a staging area asset and that of a change no longer have inline styles, apart from the computed indent of the impact view (26 replaced by classes, with identical rendering, checked by screenshots on test data); the cap on inline styles moves to 145 in total and 5 per file.

- **Interface (internal)**: a project's boards, the assisted triage suggestions, the comparison of assessments, the standard change models, and a record's links and comments no longer have inline styles (30 replaced by classes, with identical rendering, checked by screenshots); the cap on inline styles moves to 115 in total and 4 per file.

- **Move to .NET 11**: API, `features` and `mcp` containers, inventory agent and tests on
  `net11.0`; EF Core, JwtBearer and the Microsoft libraries at 11.0.1, Npgsql EF 11.0.0,
  Swashbuckle 11.0, MailKit 5.1; images `sdk:11.0` and `aspnet:11.0`. .NET 11 is supported
  until November 2028, like .NET 10.
- **Frontend**: build on Node.js 26 (LTS); React Flow 13.1, Vite 8.4.2, jsdom 31.

- **English edition**: the action plan and the documentation update protocol are in English; with them, every page of the documentation outside the archives is in English (the dated archives and the changelog keep their original language).

- **English edition**: the installation and administration pages of the documentation are in English: operations, security, optional features, inventory agent, administration, organisation, perimeters.

- **English edition**: every message of the API and of the MCP server is in English (errors and validations, notifications and email digests, audit labels, exports and their headers, platform health, frozen discovery and resilience evidence, the MCP server's instructions and tool descriptions). Numbers and dates in these texts follow the British format. The CMDB CSV export of a rebuild plan and the audit export have English headers; the incident filter "SLA at risk" reads `sla=at-risk`.

- **English edition, tests**: the .NET tests read in English — about 600 test method names (API, `features`, `mcp` and agent), rule identifier first, and their comments and project files; the four test names quoted by the action plan and the business rules follow. Test data and assertions are unchanged; `ApiFixture.cs` and the API test project file wait for the verification batch (`outillage`).

- **English edition**: the archives at the root of `docs/archives/` are translated: their index, the findings (initial state, functional review, code audit, audit of the pages' content) and the daily journals up to 2026-10-29. They stay frozen records: quotes of the French interface of the time, such as the old tagline, are kept as they were.

- **English edition**: the assisted features work in English: instructions to the language model, response schemas, assisted triage and assisted CMDB reasons, drafts (knowledge articles and major incident reviews, whose four headings are “Symptoms and impact”, “Timeline”, “Recovery” and “Leads for the analysis”) and the messages of the `features` container. The pseudonymisation tokens become `HOST_n`, `SERIAL_n`, `ACCOUNT_n` and `EMAIL_n`; the drafting and CMDB prompt versions move to 2. The language model test is traced under the task name `test` (`EnglishEssayTask` migration).

- **English edition, code**: the comments of the API (`backend/`, migrations included) are in English, rule identifiers kept; two comments that still named the "french" search configuration now say "english".

- **English edition**: the changelog is translated, every released version and the dated stages before 1.0.0 included, with the interface labels as they read in English, and so are the pending notes of `changelog.d/`. `scripts/changelog.py` now reads English headings: “Unreleased”, and the sections Added, Changed, Fixed, Security, Removed and Upgrading.

- **English edition**: the architecture decision records (ADR-0001 to ADR-0031) and their index are in English. Their content is translated as it stands, history included (statuses, addenda, the maintainer's decisions); ADR-0030 states that the drafts are written in English, like the interface of this edition.

- **English edition**: the demo data are in English: services (“Email”, “Remote access (VPN)”, “Finance ERP”, “Printing”), records, knowledge articles, projects and the demo directory's user “Ursula User”. The calibration sets of the assisted features (`demo/donnees/tri-assiste.json`, `cmdb-assistee.json`, `redaction-assistee.json`) are translated with English keys and English CI naming conventions, and the triage calibration script writes its report in English.

- **English edition**: the documentation files have English names (`docs/reference/practices/incident-management.md`, `docs/reference/operations.md`, `docs/action-plan.md`, `docs/sponsoring.md`, the ADRs…), and every link of the repository follows. The site is configured in English (navigation, search, theme labels). The pages themselves are translated in the next batches.

- **English edition**: the documentation pages of the assisted features and of the cross-cutting capabilities are in English: assisted ticket triage, assisted CMDB, assisted drafting, MCP server, mapping and resilience, search, reporting.

- **English edition**: the frontend page of the documentation (structure, routes, module registry, target navigation, shared record tabs, design, session) is in English.

- **English edition, code**: the comments of the interface (`frontend/src`, styles and `index.html` included, tests excepted) and of `frontend/nginx.conf` are in English, rule identifiers kept. The inline theme script of `index.html` changed with its comment: its hash in the nginx content security policy follows (S5).

- **English edition, tests**: the interface tests read in English — their titles (`describe`, `it`), about 580, and their comments; rule identifiers kept, quoted labels as the screens write them. Test data and assertions are unchanged.

- **English edition**: the whole interface is in English (navigation, consoles, registers, records, forms, administration, reporting, help texts, messages), with British spelling. Dates and numbers follow the British format (`15/01/2026 09:12`, `250,000`, `99.8`), months and weekdays are in English. The URL parameter that opens a creation form is `?new=1`. The knowledge search button is named “Find”, apart from the register's “Search” filter.

- **English edition**: the inventory agent writes its log, its errors and its command-line messages in English; its installation scripts, its service name and the README of its archives are in English.

- **English edition**: the journals of October and November in `docs/archives/journaux/` (147 entries) are translated. They stay frozen records: names of CI jobs, French framework themes and verbatim quotes of the time are kept as they were.

- **English edition**: the journals of December in `docs/archives/journaux/` (137 entries) are translated, which completes the archives. They stay frozen records: names of CI jobs, French framework themes and verbatim quotes of the time are kept as they were.

- **English edition, NIS 2 framework**: the built-in ReCyF structure is in English (objective titles, pillars and themes; requirement codes unchanged), labelled “ReCyF v2.5 of 17/03/2026 (working version)”; assessments recorded under the French label take the English one. The structure import reads English headers, and still the French headers and pillar names of the ANSSI structure; the text import reads “Content” besides “Text”.

- **English edition, code**: the comments of the `features` and `mcp` containers, of the inventory agent and its installers, of the demonstration (directory, data loader, calibration), of the compose files, the Caddyfile, the Garage configuration, the Dockerfiles, `.dockerignore` and project files, and of the site and publication scripts are in English, together with `https/certs/readme.md`. Compose profile names (`fonctionnalites`, `pieces-jointes`) are unchanged.

- **English edition**: the thirteen practice pages of the functional reference (problems, incidents, service requests, change enablement, service configuration, service levels, knowledge, continual improvement, NIS 2 compliance, assessments against imported frameworks, regulatory notifications, project management, and their index) are in English, with the values, messages and labels of the English interface. A few labels of the earlier pages are aligned with the interface (“Active” SLAs, “Follow-ups”, “Decisions”).

- **English edition**: the documentation home page, the product page, the sponsoring page and the glossary are in English. The site's build hook also recognises the contributors' tracking notes written in English (steps, maintainer's decisions, work streams, the “Batch” column), so that they stay off the site as their French forms do.

- **English edition, search** (RAG-05): the lexical part of the hybrid search reads the passages with the PostgreSQL configuration “english” (English stems and stop words) instead of “french”. The `EnglishSearchConfig` migration rebuilds the column and its index; PostgreSQL computes the vectors of the passages already indexed, and the embeddings do not change.

- **English edition**: the business rules, the architecture and the database pages of the documentation are in English.

- **English edition, tooling**: the comments of the workflows (except `ci.yml`, `codeql.yml` and `pages.yml`, translated with the publication of the English edition), of `dependabot.yml`, of the verification scripts (`check-*.py`, `garde-fous.py`, `preuve.py`, `recette.py`, `changelog.py`) with their docstrings, of `ApiFixture.cs` and of the API test project are in English. Job and check names, labels and command-line options are unchanged; the scripts' messages stay as they are.

- **English edition**: the values the application stores and exchanges (statuses, types, closure codes, levels, audit actions, CMDB import columns, logo themes) are in English, with British spelling; the `EnglishValues` migration converts an existing database, one way only. The organisation's logos are read as `logos.light` and `logos.dark`, and the change type "Urgent" becomes "Emergency".

- **Empty states**: an empty list says what is missing and leads somewhere — an empty register offers to create the first record (if the role allows it), a filter without results offers to clear it, the empty request catalogue leads the manager to managing it, the standard change models and a problem's corrective actions offer the first item; a single create button on screen.

- **Assessments**: the comparison of two assessments first shows only the scores that changed (“Gaps only”, with “Show all”), and an objective expands its themes; in the summary, “By pillar” moves above “By security objective”, across the full width.

- **Records**: the header takes the full width (it wrapped at mid-screen and left a lone “·”); a passed deadline — taking on or resolving an incident, an overdue request — leaves the grey as a red badge; the open tab is written into the address (`?tab=history`), so that a link leads to it and returning from a linked record finds it again.

- **Filters**: the filter bars of users, the audit log, the inventory, service mapping and a record's history show the label of each field (“Practice”, “Environment”, “Criticality”…), which disappeared as soon as a filter was set.

- **Lists**: a single pager (“1–25 of 122”, Previous, Next) for the registers, the staging area and the audit log; in Knowledge, the search by meaning (“Describe the symptom”, “Search” button) no longer bears the same name as the list's filter (“Filter the articles”); on a phone, a register's filter bar lines up (search and button on one line, one filter per line).

- **Emails**: their subject starts with the organisation's short name (“Papeete: 3 new notification(s)”), “S-Aloha” without a setting; their times are given in the organisation's time zone, and no longer in UTC (ORG-03, ORG-13).
- **`PUT /api/admin/settings/organisation`**: an absent field stays unchanged, an empty value clears an optional field; the “Identity” card and the “Time” card are each saved separately.

- **Organisation's time**: “today”, delays, the periods of reporting and of the audit log, the year of references and the default review date are computed in the organisation's time zone, and no longer in UTC (ORG-12).
- **SLA**: a service without a time zone counts its hours in the organisation's, and no longer in UTC; the deadlines already computed for existing incidents do not change (ORG-15).
- **Discovery**: scan windows follow the organisation's time zone; `Discovery:TimeZone` is now only its initial value (ORG-17).
- **Emails**: the daily digest leaves every day at the set time (07:30 by default), organisation time, instead of 24 hours after the previous one (ORG-18).

- **Displayed times**: all times are shown in the organisation's time zone, for all users; when the workstation is in another time zone, the offset follows the time (“09:12 UTC+1”) (ORG-13).
- **“Date and time” fields**: forms, freeze periods, awareness of an incident and submission of a notification are entered in the organisation's time, whatever the workstation, and say so below the field (ORG-14).
- **CSV exports**: the times of reporting and of the audit log are given in the organisation's time zone, named in their column header (“Date (Europe/Paris)”); the header of the log export changes accordingly (ORG-13).
- **Organisation's days**: the follow-ups by notification (delays, reviews, deadlines), the current week of the dashboard, the SLAs to review and the NIS 2 evidence of discovery count days in the organisation's time zone, and no longer in UTC; on the interface side, “today”, the periods of reporting, the audit log and the change schedule too (ORG-12).

- **Registers on a 1,024 px screen**: the secondary columns (service, assignee, category, owner, method…) are read below the row's title, in grey, instead of pushing the status off the screen; they come back as columns as soon as there is room.

- **On a phone**: the card per row extends to the change schedule, an assessment's gaps, a project's components (phases, milestones, deliverables, risks), an agreement's monthly compliance, a service's rebuild plan, an incident's notifications and the measurements of the assisted features. In a card, the title always comes below the reference and the status.

- **On a phone**: the card per row extends to the CMDB map as a table, the request catalogue, a request's tasks, a service's agreements, a CI's restoration tests and a perimeter's assignments.

- **Console**: in the follow-ups table, the reason reads as a cell and no longer as a grey header in capitals; on a phone, each follow-up is a card, with the oldest references whole.
- **Registers**: the common register goes through the common table, with no visible change.

- **On a phone**: the card per row extends to the staging area, the Assisted CMDB analyses, network discovery (tasks, credentials, end-of-support dates, keys and certificates, tokens and agents), the NIS 2 settings and the language model calls. The remove buttons of a CI relation receive a name read by screen readers.

- **On a phone**: the card per row extends to reporting, the Links and History tabs of records, the inventory, resilience, the standard change models, the audit log, perimeters, users, the platform's health and access tokens. These tables go through a common component: column headers read by screen readers, an empty value written “—” everywhere.

- **Interface**: every font size goes through the typographic scale. Cells, fields, buttons, tabs and menu links go from 14 to 15 px, the size the scale reserves for body text and fields: more readable, at the cost of a few headings on two lines in tables. Small texts (badges, overlines, graduations) go to 11.5 px, large figures to 32 px; the page title on a phone goes to 28 px.

- **Interface (internal)**: in the style sheet, the 27 text sizes written in pixels that already equalled a token of the type scale go through that token (identical rendering); the consistency test now requires it and prevents sizes outside the scale from multiplying.

- **Interface**: the subtitle of registers says what is done there (“Report an outage, follow its resolution and its SLA.”); the “CI register” and “Agreements (SLA)” pages bear the name of their menu entry; an optional feature is “Switched off” (and no longer “Off”), its operations details folded under “Technical details”; the console leads to the “To follow up” group with a link below the tiles; the emojis (person, group, hourglass, snowflake) are replaced by line icons.

- **Published images**: `latest` follows the highest published version; a fix release of an older series publishes its tag without moving `latest` back. Only a `vX.Y.Z` tag (three numbers, no suffix) pushed by the maintainer publishes images.

### Fixed

- The title of the register page and the back link of the assessment record now say
  “Assessments”, like the menu, instead of “NIS 2 compliance” (#478).

- **Service levels**: a month below the target says so in full (“below
  target”), for compliance as for availability, instead of a single “⚠”
  (#501).

- **Requests reporting**: a request fulfilled on the day of its entered deadline counts as on time (REQ-41).
- **Follow-ups**: the date of an instant (implementation of a change, last activity, last verification, computed deadline) is the organisation's; a follow-up already sent may be sent a second time after the upgrade if its displayed date changes.

- **Incidents**: attaching an incident to a parent, and detaching it, are recorded in its history, with the references of the old and the new parent (INC-16, SOC-20, #539).
- **Assisted features**: a known value sent to the model under a token (account, host name, address) is no longer replaced inside a word or a longer address (“administrator”, `10.1.2.34`), and an email is replaced whole (OPT-24, #541).

- **MCP server**: in the rebuild plan of `service_map`, the names of CIs without a duration and those of a cycle are marked as entered by a user (`userEntered`), like the titles of the waves (MCP-07, CAR-21, #563).

- **Rebuild plan**: a dependency cycle now names only the CIs that are part of it, and not everything that depends on it (the service's “Rebuild” tab, CSV export, MCP tool `service_map`; CAR-16, #564).

- **Accessibility**: keyboard focus no longer leaves dialogs, the “Go to” palette or the navigation drawer; the browser tab carries the title of the open page (“INC-2026-0038 — … · S-Aloha”); the “⋯ More” menu of a record closes with Escape or a click elsewhere; the buttons of the mobile bar are 44 px; animations and transitions are switched off when the system asks for reduced motion.

- **Dialogs**: when two dialogs are open one on top of the other (the “Go to” palette during a step dialog), the keyboard stays in the top one and Escape closes only that one; both used to close together.

- **Console**: the choice of a tile is written into the address (`/#decisions`); on returning from a record, the console reopens on that group.
- **Console**: the Decisions tile counts the staging area assets to handle, like the menu counter, and not the staging area views.
- **All pages**: the texts reserved for screen readers no longer scroll the whole page, sidebar included.
- **Light theme**: the counter of the console's lists reaches the minimum contrast (4.5:1).

- **Console**: a tile at zero is no longer an inert link announced as “disabled”, and its number is readable; the legend of Urgent for the User says what they find there (their overdue items and their SLAs at risk).

- **Narrow screen (phone)**: the console no longer scrolls sideways; a record's “More” menu stays on screen; the header of the CI CSV import wraps instead of pushing the page.

- **English edition**: durations in days read "2 d 3 h" instead of the French "2 j 3 h", in the console (time since a cyber incident was reported, legal deadlines, refused host keys) and on a regulatory notification.

- **English edition**: the last French words left in the code are translated. The API names the NIS 2 final report step “Final report” (timeline, next deadline, frozen versions, dashboard; earlier frozen versions are renamed by a migration), the CAB authorisation reads “CAB: …”, the improvement opened by a failed sustainability check is titled “Rework: …”, and the platform health, feature activation and attachment messages no longer carry French words or French spacing. In the interface, linking a similar case that is already linked shows it linked again instead of an error, the resilience page shortens the missing items of a rebuild sheet, the “Proposed” and “Switched off” badges of the request catalogue and the standard change models take their colour, the article's reading tab is named “Reading” and the OUI register button “Import oui.csv”.

- **English edition, NIS 2 framework**: at each start-up, the pillars of the built-in structure went back to their French names, which the structure import refused: an export of the built-in structure could not be imported again.

- **English edition, interface**: four form examples still began with the French "Ex.:" and the service hours example still read "Lun–Ven 7h–19h"; they now read "E.g.:" and "Mon–Fri 7am–7pm" (incident parent reference, CI name, service hours, NIS 2 referential version label).

- **English edition**: the French words that are also English words, which the earlier passes had kept, are translated. The sign-in page reads “Sign in”; a record's tabs read “Links”, “Board” and “Rebuild”, and an article again opens on its “Reading” tab, a project on its board; the record menu reads “⋯ More”; the steps “Analyse”, “Launch”, “Qualify” and “Requalify”, the menu entry and page “Agreements (SLA)”, the “Audit log” page, the theme switch, the copy button, the inventory, staging area, discovery, reporting and change schedule columns (“Location”, “Department”, “Reconciliation”, “Field”, “End”, “Approval”…) and the CI attributes “Hypervisor”, “Firmware” and “Volume (GB)” are in English. An unticked checkbox reads “…: no”, an excluded NIS 2 requirement “Not applicable”, and an invalid incident channel is named “Channel” in the API's message.
- **Site**: the home page of the documentation site is in English, and its quick start builds the English edition.

- **Empty states**: a register whose configuration gives no empty-state text shows “No record” instead of making the page fail (no shipped register was in this case).

- **Rebuild plan**: in the CSV export, the reference and the title of the service, then the CIs of a cycle, each take their own cell, even when a title contains a semicolon.

- **Records**: an incident's “Probable outage” banner carries an alert colour (red, amber once the parent incident is declared major) and its statuses are badges; deletions and removals (“Delete the analysis”, an action's “Delete”, the “×” of a link, a relation, an assignment, a comment) are in red; bulleted lists no longer overflow their frame.

- **Records**: an overdue corrective action is flagged in the problem's record (deadline in red, “late” badge), as in the list of actions; the fields “Reference of the parent incident”, “Requalify as” and “Requalification reason” have a visible label, and their example starts with “e.g.”.

- **Registers**: the create form opened by “+ New” or by the menu (“Report an incident”) no longer stays open above the list when returning to the register, and “Close” closes it for good (it came back on reload and on returning from a record).

- **Interface**: a reserved page opened by its address says “Restricted access” instead of “An error occurred (403)”; the page of a switched-off optional feature says that it is not enabled, and to the Admin where to enable it.

- **Records and settings**: a tab bar wider than the screen wraps instead of
  scrolling (eight records and network discovery at 1,024 px, all records on a phone); the read name of a tab separates the label from its count (“Links 6”); on a phone, a long mention in a record's header wraps instead of widening the page.

- **Audit log**: the “Reference” filter ignores case; it now finds the settings (“Organisation”, “Mail”).

- **Delays**: west of Greenwich, an action is no longer overdue from the afternoon of its deadline (in Papeete, from 2 pm); a request's deadline is compared with the organisation's midnight.

- **Calendar dates**: west of Greenwich, a deadline, a review date or an end of support is no longer shown on the day before; a calendar date is never converted (ORG-11).
- **Requests**: a deadline entered as a day is no longer overdue from that very day west of Greenwich; it runs until midnight, organisation time (REQ-30, ORG-11).

- **Search, attachments**: the reading cap for the XML of an Office document (20 million characters, RAG-12) applies to the whole file, all its parts together; beyond it, the text already extracted is kept.

- **Reporting**: the tab bar no longer scrolls horizontally (short labels, wrapping on a narrow screen), the filters and exports are on the title's line, a zero value no longer has a bar, and chart cards no longer overflow a phone's screen. Elsewhere, a tab bar that is too wide fades the edge where tabs remain and keeps the chosen tab visible.

- **Staging area**: "Next asset →", clicked a second time while the next asset was loading, went back to that asset instead of moving to the following one or returning to the staging area.

- **Tests**: the console's “C3” test waits for the scroll to the group in the address instead of reading it at once; it failed intermittently (#607).

- **Values**: the numbers of a record and of the measurements are written with the edition's separators (“250,000”, “99.8”, “29.0 s”); an unticked checkbox repeats its question (“Major incident: no”) instead of a lone “No”.
- **Registers**: a search or a filter without results says “Nothing matches these filters” and offers to clear them, instead of claiming that the register is empty.
- **Statuses and loading**: the statuses still in plain text (a record's links, an incident's notifications, change models, perimeters, resilience criticalities) are badges; four administration pages load with a skeleton instead of a sentence.
- **Miscellaneous**: an incomplete rebuild sheet says what is missing in short words; “Abandonment reason” is shown only for an abandoned project; the origin of a search result reads “same words”, “same topic”.

- **Administration**: roles read “Administrator”, “Manager”, “User” on the Users and Perimeters pages, as in the console (they showed the raw role names “Admin”, “Manager”, “User”); the audit log names a field as the record does (“Category”, “Assigned to”) and writes dates readably, instead of the technical name and the raw date.

### Security

- **Critical components**: a Vital application of a perimeter the user cannot see appears in “Affects” as “CI in another perimeter”, without a reference or a title; it still counts for the component's criticality (CAR-14, CAR-08).

- **Logos**: only PNG and WebP are accepted, recognised by the file's signature, of 512 KB and 32 to 2,048 pixels per side at most; SVG is refused; logos are served with their type and `nosniff`, without changing the CSP (ORG-05).

### Removed

- **Wiki**: the generated mirror of `docs/` is disabled; the documentation is read in the repository.

### Upgrading

- **New interface dependency**: `@xyflow/react` (React Flow, MIT licence), in a separate chunk.

- **Database migration** `CartographyResilience` (target RTO and RPO of services, rebuild sheet of CIs, `RestorationTests` table), applied at API startup or with `--migrate`.

- **Database migration** `InventoryAgents` (enrolment tokens, agents, frequency per
  perimeter), applied at API startup or with `--migrate`. The `/api/agent/…` routes
  serve only the organisation's network: a reverse proxy exposed on the Internet must not
  publish them.

- **Images**: rebuild or pull the images (`docker compose build --pull`); no setting
  and no database migration to plan. Building from source requires the .NET 11 SDK, and
  `dotnet-ef` version 11 to create a migration.

- The `EnglishSearchConfig` migration rebuilds the full-text column of `SearchPassages`: on a large index, the start-up that applies it takes a little longer.

- **Database migration** `NisConfigurableReferential` (level and withdrawal of requirements,
  current version), applied at API startup or with `--migrate`. Nothing changes for
  an installation that keeps the embedded structure.

- **Database migration** `AssistedDraftingRequests` (draft requests; `Proposals.After` as `text`, requester and request of a proposal), applied at API startup or with `--migrate`.

## [1.1.1] — 2026-12-10

Security fix release, cut from 1.1.0: it brings only the fix for
CVE-2026-128145. No database migration, no configuration change. Images
`ghcr.io/chrraj7/s-aloha-{api,web,features,mcp,annuaire-demo}:v1.1.1` and `latest`.

### Security

- **API dependency**: `Microsoft.Bcl.Cryptography`, pulled in by token validation, moves from 10.0.2 to 10.0.16, which fixes a .NET denial of service ([CVE-2026-128145](https://github.com/advisories/GHSA-jhxf-6qff-p2jg), high severity). The rebuilt images also ship the .NET 10.0.16 runtime, covered by the same advisory up to 10.0.15.

### Upgrading

- From 1.1.0: `docker compose pull` then `docker compose up -d` (or `S_ALOHA_VERSION=v1.1.1`). No other step.

## [1.1.0] — 2026-12-05

Security fix for network discovery (CFG-46), navigation in spaces and page content
reviewed (F15 workstream), quality of the assisted features in the managers'
reporting. No database migration. Images
`ghcr.io/chrraj7/s-aloha-{api,web,features,mcp,annuaire-demo}:v1.1.0` and `latest`.

**Caveats**: those of 1.0.0 remain (RAG-10 and TRI-12 measured on fictitious data,
WinRM to be validated on a real Windows host, F12 and F13 phase 4 specified but not implemented, no
online demo, `dotnet format` missing from the CI); the interface exists only in French.

### Added

- **Reporting › Assisted features**: managers see the quality of assisted triage
  (per field) and of the Assisted CMDB (per task) over the period and their perimeters: share of
  suggestions accepted, corrected, rejected, left or expired, and those pending
  (REP-70, TRI-15, CMA-13). The tab appears when an assisted feature is enabled.

- **Mobile app**: [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile), an
  iOS and Android client of the API (Expo, separate repository), is referenced in the README and the
  documentation: sign-in by token, address to configure (`EXPO_PUBLIC_API_URL`), security
  of the token on the phone.

- **Console**: managers see there the probable outages from assisted triage (“Urgent”) and the
  Assisted CMDB proposals to decide, per task (“Decisions”), when these features
  are enabled.

### Changed

- **Loading**: pages, records and their tabs show a skeleton while
  loading, announced to screen readers, instead of “Loading…” in plain text.

- **Statuses and dates**: statuses are shown everywhere as a coloured badge (console, corrective
  actions, request catalogue) and dates in the same format on every page; the
  card subheadings all look the same.

- **Inventory**: the summary tiles open the list they count (applications to
  complete, end of support passed, warranty expired); an application with incomplete
  governance says so in its row, not only by its colour; the RTO / RPO column no longer
  wraps.

- **Standard change models**: each proposed model has its “Create a
  change” button, which opens the declaration as Standard, with the chosen model; a model suspended
  after a failure is flagged at the top of the page, with its review for managers.

- **Tab accessibility**: on records, reporting, categories, inventory,
  network discovery and the staging area, tabs are browsed with the keyboard arrows
  (Home and End included) and each announces the panel it shows; the measurement period of assisted
  triage and of the Assisted CMDB (30 or 90 days) is a toggle choice.

- **Records**: the verification and discovery of a CI, the life cycle of an article and its published
  versions move to the context column, next to the information; the header of a record
  no longer breaks a date or an amount at the end of a line (projects in particular).
- **NIS 2 compliance**: in the summary, a pillar or an objective with no answer says “Not assessed
  yet”, without a bar stub.

- **Problems**: the register is that of the other practices (filters and page in the address,
  rows as links, “That I manage”, 25 rows per page); its columns give the
  manager and the number of corrective actions, “of which N overdue”.
- **Corrective actions**: each action leads to the record of its problem, on the
  actions tab and at its place; an overdue action says so in full; the status filter has
  its label.
- **Problem record**: the corrective actions tab gives its count with the tabs' common
  badge.

- **Naming convention**: a single “Save changes” for all CI types,
  which says which ones changed.
- **Administration**: the introductions of the search index and of mail speak
  to the user, without the name of an operations setting; Health and Optional features
  refer to each other for the state of the containers.

- **Reporting**: the indicators of the moment (major incidents in progress, changes of the
  week) say that they do not follow the period; the “Open incidents and problems
  by priority” card bears its real name; the printed report states the perimeter, like the CSV
  export.

- **Records**: what is pressing comes above the form: probable outage and assisted
  triage suggestions, regulatory notifications (incident), Assisted CMDB proposals (CI),
  legal deadlines (notification).

- **Records**: the next steps are offered as buttons (“Move to: Resolved”) that bring up
  the fields of the step and say what remains to be filled in; an incident now shows only
  the fields that serve its status (resolution, reason for waiting, for reopening,
  for escalation); the rules of the practice are collapsed; the Links, Comments and
  Attachments tabs show their count.

- **Console**: five rows per list, its total at the top and “See the N” to show everything;
  the team's follow-ups fit in one table, one row per reason, expandable; the
  personal follow-ups join “My work”; probable outages and Assisted CMDB
  proposals marked “Assisted”.
- **Empty console**: it offers to report an incident, make a request, search for
  a solution, and the MCP server if it is enabled.

- **Registers**: 25 rows per page with the total; filters, search and page in the address
  (a view can be shared and is found again on returning from a record); the reference and the title are
  links; a skeleton while loading.
- **Incidents**: views “My incidents”, “Not taken on”, “SLA at risk” and
  “Major” in the panel.
- **Report an incident**: similar cases and triage suggestions opposite the fields; the
  form says what is missing; “It is the same outage” attaches the created incident to the nearby open
  incident instead of making a duplicate.

- **Assisted CMDB**: the queue of proposals first, with badges per task counted,
  the perimeter and CI filters and “select all”; a batch decision shows its
  progress and locks the buttons; launching an analysis opens on demand,
  the history is collapsed; the Admin reads the share accepted over 30 days in one line.
- **Staging area**: list filtered and paginated by the API, rows as links, Assisted CMDB
  proposal in the row; “Reconcile the sure matches” and “Ignore the
  selection”; the record of an asset offers “Next asset →” and places the decision next to
  its evidence.

- **Access tokens**: setting up the MCP server fits in three steps — create a token,
  configure the assistant with a prefilled example, check that the first call arrived;
  “Copy” confirms the copy.
- **Messages and confirmations**: an error is announced to screen readers; the
  browser confirmations give way to a dialog that names the action.
- **Optional features**: a status table at the top of the page, the language model
  before the cards, the settings of each feature collapsed.

- **Console and notifications**: a changed SSH host key or certificate appears in
  “Urgent” for the perimeter's managers and is notified to them, mail included.
- **Sign-in**: after signing in, the requested page opens (link of a notification, shared
  record); a sign-in failure is announced.
- **Request catalogue**: “Request” cards that open the request, with the chosen model;
  managing the catalogue is reserved for managers.
- **Change schedule**: five navigable weeks; freeze periods are laid over
  the weeks, and a change that falls in one is flagged.
- **NIS 2 questionnaire**: several objectives open, “Unanswered only” and “Next unanswered
  requirement”.
- **Texts**: no more internal rule identifiers in the pages.

- **Records**: the steps are named buttons (“Take on”, “Resolve”,
  “Authorise”…); each opens a dialog that asks only for what the step requires. The
  information is read in blocks, each with its “Edit”; the context (assisted triage,
  same outage, underlying cause, similar cases) fits in a column on the right; the
  forced transition, the change of perimeter and deletion move to “⋯ More”.
- **Regulatory notifications**: the time left before the deadline in the header, the timeline
  of the legal steps, “Mark as sent” with the proposed date and the preview of the frozen
  content; each missing section leads to its field.
- **Problems**: the record joins that of the other practices, attachments included.
- An article opens on its reading, an assessment on its questionnaire, a project on its
  board.

- **ITIL without an edition number**: documentation, issue template and social preview image cite the
  ITIL practices without an edition number.

- **Navigation in spaces** (ADR-0027): a rail of spaces (Steering, Practices, Projects,
  Compliance, Assistance, Settings) and a panel that shows the tree of the chosen space,
  sub-entries always visible; the list no longer runs off the screen, for any role.
- **Assistance**: assisted triage, Assisted CMDB and the MCP server have their space in the rail as soon
  as they are enabled, and an “Assisted” badge on the entries they feed.
- **“Go to” palette** (Ctrl K): a page of the menu, a recent record, a creation, or a
  record by its reference; **“+ New”** opens the register's form.
- **Counters** for the staging area and the Assisted CMDB proposals; **pinned and
  recent** in the Steering space.
- **Labels**: “IT service management”, “Continual improvement”, “Assessments”,
  “Compliance”; access tokens have their page (Settings › My account).

### Fixed

- **Configuration menu**: “Staging area” and “Assisted CMDB” are shown according to the
  perimeter manager role, like the API, and no longer according to the AD role (#439).

- **Form accessibility**: each label designates its field, in every
  form; a required field and its help are announced to screen readers.
- **Attachments and vendor import**: a real button opens the file picker,
  reachable with the keyboard.
- **Remove buttons**: “×” says what it removes (link, comment, person); the
  link-by-reference field has a label.

- **Records**: an entry in progress is no longer erased when an action of a panel reloads the
  record (applying a suggestion, attaching, saving the attributes of a CI), nor when changing
  tab; leaving a modified record asks for confirmation.

- **Console**: an incident at risk that one owns is no longer counted twice.
- **Console API**: `GET /api/console?limit=` caps each list and returns its total; without
  `limit`, the response stays whole.

- The change schedule no longer crashes when an emergency change is scheduled.

- On a record with a context column (problem, incident…), the information no longer stays
  displayed above the open tab (root cause analysis, corrective actions…).
- When reporting an incident, the assisted triage suggestions are shown opposite the fields, before
  the similar cases.

- Optional features: the status table is no longer framed twice, and the checkboxes
  of the assisted triage and Assisted CMDB settings line up with their label.

### Security

- **Network discovery**: a scan task that uses a vault credential (SNMP, SSH,
  WinRM, Proxmox VE, vCenter, domain account) is created by the Admin, the only one able to change its
  type, target, port or credential. A perimeter manager could until now aim at
  a host of their choice and receive the credential's secret there; they keep launching,
  scheduling, enabling and the scans without a credential (CFG-46).

### Removed

- The old record edit form and the “Status” list: every record goes through
  the named steps and the read-only blocks.

### Upgrading

- **Images**: `docker compose pull` then `docker compose up -d` (default `latest`), or
  `S_ALOHA_VERSION=v1.1.0` to pin this version. No database migration, no new
  setting.
- **Scan tasks with a credential**: review, in Settings › Configuration › Network
  discovery, the target of each task that uses a vault credential and that a manager
  created or modified: the upgrade changes none of them. A doubtful target is corrected by the Admin,
  and the credential's secret is replaced (CFG-45, CFG-46).

## [1.0.0] — 2026-11-24

First stable version: assisted ticket triage, Assisted CMDB and MCP server (optional,
enabled by the Admin, outside the API), ten linked ITIL practices, NIS 2 compliance,
discovery of the IT estate into a reconciliation staging area, integration with Active Directory. Images
`ghcr.io/chrraj7/s-aloha-{api,web,features,mcp,annuaire-demo}:v1.0.0` and `latest`.

**Caveats**: calibrations of search (RAG-10) and of assisted triage (TRI-12) measured on
fictitious data, to be measured again on real data; WinRM inventory (CFG-57) to be validated on
a real Windows host; assessments against imported frameworks (F12, specified) and the roaming inventory
agent (F13 phase 4) not yet implemented; no online demo; `dotnet
format` missing from the CI; formal governance to come with the second regular contributor.

### Added

- **Incidents**: an incident resolved without reopening is closed automatically after 10 working
  days, at the end of the reopening window; the reporter and the affected user are
  told. A cyber incident with a regulatory notification in progress is not closed
  (INC-10).

- **Optional features**: Administration › Optional features shows
  assisted ticket triage, the Assisted CMDB and the MCP server, their container and their
  dependencies, and switches them on or off; the Health page flags a lost container. The
  audit log states the origin of each change (OPT-01 to OPT-08).

- **Optional features container**: image `s-aloha-features` and compose profile
  `fonctionnalites` (`FEATURES_URL`, `FEATURES_TOKEN`). It will host assisted ticket
  triage and the Assisted CMDB, which the Admin then enables; it offers
  none of them yet (OPT-01, OPT-10).

- **Assisted ticket triage, first state**: the `features` container now offers assisted
  triage, which the Admin enables in Administration › Optional features. After each
  save of a New or In progress incident, it proposes a category, a service and a
  resolver group, from the nearest resolved incidents of the same perimeter, as well
  as an impact, from the criticality of the service and of the linked CIs. Each proposal carries its
  reason. Showing the proposals on the record and while typing will come next (TRI-01,
  TRI-03, TRI-04, TRI-08).

- **Assisted ticket triage, probable outages**: when at least three open incidents of
  the same perimeter look alike, created less than an hour apart, they form a probable
  outage. They are linked by the same service, the same linked CI or, with the embeddings
  service, a close description. The perimeter's managers are notified of it once,
  and each incident of the group receives the proposed High impact. The record's banner
  will come with the interface (TRI-05 to TRI-07).

- **Assisted ticket triage, on the incident record**: an “Assisted triage suggestions” panel
  shows, as long as the incident is New or In progress, one row per field with its reason and its
  sources; the agent applies, corrects or rejects it. A suggested resolver group
  is applied as an escalation, with the reason prefilled and editable. A “Probable outage” banner gathers
  the linked incidents, offers to attach the incident to the parent and, to a manager, to
  declare that parent a major incident (TRI-07, TRI-09).

- **Assisted ticket triage, while typing**: when reporting an incident, from 4 characters of title,
  a “Suggestions” panel proposes, below the similar cases, a category, a service, a
  resolver group or an impact, each with its reason; “Apply” fills in the field, nothing
  is applied on its own. The nearby open incidents are shown there too, if there are any (TRI-02,
  TRI-11).

- **Assisted ticket triage, settings and measurement**: in Administration › Optional
  features, triage when enabled shows its settings (number of neighbours, thresholds, correlation
  window, each suggestion enabled separately), recorded in the audit log, and its measurement
  per field over 30 and 90 days: shares accepted, corrected, rejected and left; a field
  mostly corrected is flagged. Suggestions applied while typing are counted and
  recorded with the origin “Assisted ticket triage” (TRI-09, TRI-10, TRI-13).

- **Language model** (Administration › Optional features): setting of the model used
  by the Assisted CMDB, inside the IT estate or hosted outside it, in the chat
  completion format (Ollama, vLLM, LocalAI, llama.cpp, hosted offerings). A hosted model is
  confirmed explicitly, and the page then permanently reminds that the data leave the
  IT estate. Before each request, addresses, host names, serial numbers, accounts and emails are
  replaced by tokens; the response is validated before any proposal. A trial checks
  the model with the saved settings, and each call is recorded for 90 days, without the prompt or
  the response (OPT-20 to OPT-28).

- **Assisted CMDB** (Configuration › Assisted CMDB, optional feature): a manager
  launches an analysis on their perimeter; the language model proposes to **rename** CIs according
  to the naming convention of their type (Configuration › Naming convention), to **normalise**
  the spelling of the system, the vendor and the model, and to **reclassify** a CI into the right type.
  Each proposal is decided one by one or by selection, in the queue or on the CI's record,
  by the usual rules for CIs; nothing is applied on its own. Addresses, serial numbers and
  accounts are never sent to the model (CMA-01 to CMA-04, CMA-07, CMA-09).

- **Assisted CMDB, merging duplicates**: the **Merge** task spots CIs entered twice
  (“srvpaie1” and “SRV-PAIE-01”, for example). The container itself preselects the close
  pairs of the same environment, and the model judges only those, never the whole CMDB. A
  rejected pair is no longer proposed. In the queue, the manager keeps the CI of their choice: the
  links, the relations and the staging assets of the other are carried over to it, and the duplicate becomes
  Retired, reason “Merged into …”, recorded in the log of both CIs (CMA-05, CMA-06).

- **Assisted CMDB, Link and Criticality**: the **Link** task proposes the missing relations
  (“Depends on”, “Hosts”…) between CIs whose description cites another CI; the relation
  is accepted in the queue, with another type if needed, and never towards itself nor twice. The
  **Criticality** task proposes the criticality of applications that have none. The six tasks of the
  Assisted CMDB are now available when launching an analysis (CMA-02, CMA-09).
- **Assisted CMDB, help with the staging area**: a discovery task can carry the option “Analyse with the
  Assisted CMDB”. At its end, each asset left in the staging area receives a candidate CI or a type for its
  creation, with its reason, on the asset's record; the manager follows it in one click,
  decides otherwise or rejects it. The decision remains that of reconciliation (CMA-08).

- **Assisted CMDB, settings and measurement**: in Administration › Optional features,
  the Assisted CMDB when enabled shows its settings (tasks offered to managers, maximum number of CIs
  per analysis, maximum pairs per request, help with the staging area), recorded in the audit log, and
  its measurement per task over 30 and 90 days: shares accepted, corrected, rejected and expired,
  non-compliant responses of the model, duration of calls and analyses; a task mostly
  rejected is flagged. A withdrawn task is no longer offered when launching an analysis
  (CMA-10, CMA-12).

- **MCP server**: personal access tokens, created and revoked in My preferences
  (name, lifetime of 7 to 90 days, shown only once), listed and revocable by the Admin;
  they open reading only, with their holder's rights of the moment (MCP-03, MCP-04).

- **MCP server**: an MCP-compatible assistant queries S-Aloha read-only, with the
  personal token and the rights of its user, on `https://<S-Aloha address>/mcp`. Six
  tools: search, record by its reference (links and comments included), similar cases,
  “My work”, impact of a CI (dependencies, services, open incidents and changes),
  assisted triage proposals. Nothing is written there; the entered texts are returned as
  data; 60 requests per minute per token. Container `mcp` (image `s-aloha-mcp`,
  compose profile `mcp`), enabled by the Admin (MCP-01 to MCP-09).

- **Change created from a problem** (CHG-23): “Create a change” on the record of a
  problem opens a change that takes its title and description, in its perimeter, and
  linked to the problem.

- **NIS 2 compliance**: the open assessments one owns appear
  in the console's “My work”, until they are validated.

- **Search**: the text of the attachments of a published article, an established problem or a
  resolved incident is found by search and similar cases — plain text, PDF with a text
  layer, Word, Excel and PowerPoint (docx, xlsx, pptx) and OpenDocument (odt, ods, odp),
  100,000 characters at most per file (RAG-12).

- **Service levels**: the managers' console lists in “Follow-ups” the active SLAs
  that expire within 30 days, with their expiry date (SLM-24).

- **Problems**: the problem's history records the RACI reassignment of a corrective action
  (RACI before and after, author, date); an unchanged RACI writes nothing (SOC-20).

- **API health probes** (O1): `GET /health/live` (the process responds) and
  `GET /health/ready` (the database too, 503 otherwise), without a token and without detail, for Docker and
  Kubernetes; healthcheck of the `api` service in `docker-compose.yml`.

- **Console: CIs to verify** (CFG-15): In service CIs whose record has not been verified
  for 12 months appear in My work for their owner (groups included) and
  in Follow-ups for the managers of their perimeter, with the date of the last
  verification; tile counters included.

- **HTTPS** (S2): `docker-compose.https.yml` puts a TLS reverse proxy (Caddy) in front of
  S-Aloha: internal authority, Let's Encrypt or a provided certificate; only ports 80
  (redirect) and 443 are published; the session cookie becomes `Secure`
  ([operations § HTTPS](docs/reference/operations.md#https)).
- **LDAPS with the directory's authority** (S2): `Ldap:CaCertificatePath` points to the PEM file
  of the authority that issued the domain controller's certificate, for sign-in and
  Active Directory discovery. Validation of the certificate and of the name is never disabled
  ([operations § LDAPS](docs/reference/operations.md#ldaps)).

- **Compliance and configuration indicators**: NIS 2 gaps handled and change in the score
  (NIS-30, NIS-31), availability of services under SLA (SLM-31), lead times and abandonments of
  improvements (CSI-30 to CSI-32), use and freshness of articles (KB-30 to KB-32), qualification
  time and outcome of notifications (DRG-21, DRG-22); CMDB accuracy, most involved CIs,
  orphan CIs (CFG-32 to CFG-34).

- **Dashboard indicators**: time to take on and reopening rate of
  incidents (INC-31, INC-33); share of problems closed with a root cause, recurrences after
  a fix and problems with the most incidents (PRB-33 to PRB-35); changes followed
  by an incident, authorisation lead time and respect of time slots (CHG-33 to CHG-35).

- **Attachments** (SOC-25): each record has an “Attachments” tab; files
  (office documents, text, images) go into S3-compatible storage, Garage first, set
  in the console; `docker-compose.yml` provides a Garage node (profile `pieces-jointes`).

- **Email notifications** (SOC-22): everyone chooses, in “My preferences”, to
  receive their notifications by email, as they come or as a daily digest, at the
  address of their choice; links to the records as soon as the interface's address is set
  (Administration › Mail and storage).

- **Measured availability** (SLM-21): each month, the SLA record gives the availability of the
  service (service hours without a major incident) against its target; a month below the target
  alerts the managers and proposes an improvement.
- **Sustainability of improvements** (CSI-15): a completed improvement carries a check
  date; on that date, the owner confirms that the result holds, or opens a new one.
- **Regulatory notifications** (DRG-08): the record offers only the sections of the regime
  (NIS 2: severity, indicators of compromise…; GDPR: nature of the breach,
  likely consequences…) and flags those still empty.

- **Configuration** (CFG-16, CFG-30): attributes specific to each CI type (processors and
  memory of a server, version and publisher of an application…); bulk import of CIs from
  a CSV file (Admin), all or nothing, with the report of the rejected rows.

- **Knowledge** (KB-13, KB-15, KB-16): “useful / not useful” on a published article (one
  vote per reader; an article judged not very useful goes up to its owner); each
  publication is kept as a version, readable again on the record; four eyes: a
  manager does not publish an article of which they are the only author (except Admin).

- **Problems without activity** (PRB-32): an open problem without analysis, action, comment
  or change for 30 days goes up to the managers (Follow-ups, notification).
- **Suspended standard model** (CHG-27): the failure of a Standard change suspends its model
  until a manager's review (put back into service or disabled, with a reason).

- **Incidents of the same outage** (INC-16): an incident attaches to a parent incident;
  resolving the parent resolves its children with the same resolution (“Same outage” panel).
- **Prolonged wait** (INC-26): an incident On hold for more than 5 working days
  goes up to the owner (console, notification) and to the managers (Follow-ups).

- **Mail and storage** (ADM-60 to ADM-63, [ADR-0020](docs/decisions/adr-0020-configurable-s3-attachments-and-smtp.md)):
  new page Administration › Mail and storage to set the SMTP server for
  emails and the S3-compatible object storage (Garage) for attachments, each with a
  trial; secrets encrypted by the vault, never shown again, changes recorded; state
  shown on the Health page. Prerequisite for emails (SOC-22) and attachments (SOC-25).

- **Reporting: Requests tab** (REP-60 to REP-63, indicators REQ-40 to REQ-43): average
  handling time, respect of lead times, approval rate and average satisfaction, overall
  and per catalogue model; reviews by rating; overdue requests, also as the tab's badge.

- **Requests: fulfilment tasks, closure, satisfaction** (REQ-24, REQ-25, REQ-11, REQ-32):
  a catalogue model carries its predefined tasks, created on the request at approval
  (Tasks tab); a request is fulfilled only once its tasks are done or cancelled; the
  requester confirms closure, otherwise it is automatic 5 working days after
  fulfilment; optional satisfaction survey (rating from 1 to 5) once the request is closed.

- **End of batch 2** (RAG-09, RAG-11, SOC-15, NIS-23, CSI-22, CFG-18): similar cases proposed
  as soon as the title of an incident or a request is typed, and an article or problem linked in one
  click from the similar cases; a finished record is changed only by a
  manager (a User reopens it); NIS 2 requirements without text flagged to the Admin;
  improvements proposed more than 30 days ago flagged for the register review;
  service “degraded” when a CI that supports it is out of service.

- **Incidents and problems** (INC-04, INC-05, INC-15, INC-17, PRB-07, PRB-20, PRB-22): reporting
  channel and affected user (notified of the resolution); a major incident is
  resolved linked to a problem, and a major incident already resolved without a problem is flagged
  “problem to open”; escalation to another group with a reason; source of the problem
  (reactive, to be linked to an incident before the analysis, or proactive); conclusion of an analysis
  validated as root cause in one click.

- **Requests: beneficiary, dispute, requalification** (REQ-07, REQ-10, REQ-12): the
  beneficiary is the requester by default; a fulfilled request can be disputed within 5
  working days, with a reason, by the requester, the beneficiary or a manager; a
  non-standard need is requalified as a linked change or incident, the request being
  cancelled with that reason.

- **Changes: commented conflict and follow-ups** (CHG-22, CHG-30 to CHG-32): authorising a
  change in a schedule conflict requires a comment from the authority (at the CAB too); a
  scheduled change whose end has passed without implementation, or implemented more
  than 2 working days ago without closure, is followed up (console of the owner and the managers,
  notification); share of emergency changes per month in reporting.

- **Regulatory notifications of security incidents** (INC-40 to INC-44, DRG-01 to
  DRG-13, REP-44): any role marks an incident “security”; a manager qualifies it
  (significant incident within the meaning of NIS 2, personal data breach), which creates a
  notification per regime retained, with its legal deadlines in calendar hours (NIS 2:
  early warning 24 h, notification 72 h, final report one month after; GDPR: 72 h). Content
  completed by everyone and frozen at each submission, reasons for a GDPR delay, incident not closed as long
  as a notification is in progress. Deadlines near or passed in the managers' Urgent and
  in notifications, respect of deadlines in reporting. New entry
  Compliance & regulation › Notifications.

- **Migrations as a deployment step** (O1): option `--migrate` (applies the migrations
  and stops) and setting `Database:MigrateOnStartup` (true by default); the API started without
  migrating refuses a database that is behind. Catching up SLA deadlines is done as a background task,
  visible in Administration › Health.

- **Discovery: WinRM inventory** (CFG-57): Windows servers and workstations, over WS-Management
  on HTTPS with a domain or local account (NTLM): system, vendor, serial
  number, software, running services, listening ports and network flows. **To be validated on a real
  Windows host**: tested against a fake WS-Management server.

- **Discovery: network flows** (CFG-56): the SSH inventory records the established connections;
  a connection to or from another asset of the staging area proposes “client Connects to server”
  (with the ports seen), validated by the manager like the hosting relations.

- **Discovery: hypervisors and proposed relations** (CFG-54, CFG-55): Proxmox VE scans
  (API token) and VMware vCenter scans (read-only account) — nodes or ESXi hosts, virtual
  machines and containers with their MAC address and their system. The relation “host Hosts
  machine” is proposed in the staging area (Proposed relations view) and enters the CMDB only if
  the manager accepts it. A self-signed certificate is remembered at first contact, like the
  SSH keys (Configuration › Network discovery › Keys and certificates).

- **Discovery: SSH inventory** (CFG-52, CFG-53): new scan type for Linux
  and Unix servers, with an SSH account from the vault (password or private key) without
  administration rights: system, vendor, installed software, running services, listening
  ports, shown on the asset's record. The key of each server is remembered at first
  contact; if it changes, the credential is not sent and the host waits for the Admin to
  accept the new key (Configuration › Network discovery › SSH host keys).

- **Discovery: SNMP v3 and interfaces** (CFG-51): an SNMP scan uses a v2c community or
  a v3 user from the vault (SHA-2 authentication, AES encryption; MD5 and DES refused) and
  reads the interface table of devices (name, state, speed, MAC address), shown on the
  asset's record. The SNMP protocol goes through the SharpSnmpLib library (MIT licence).

- **Discovery: passive fingerprint** (CFG-49, CFG-50): the IP sweep reads the SSH
  and HTTP banners of open ports (system, vendor, more precise type), shown on the
  asset's record; the vendor of a device without SNMP is deduced from the prefix of its MAC
  address, from the IEEE OUI register that the Admin imports in Configuration › Network
  discovery › Vendors (OUI).

- **Configuration › Categories** (ADM-50 to ADM-53, SOC-27): list of incident
  and problem categories kept by the managers; as soon as a practice has an active one, the
  category is chosen from the list (the API refuses a category outside the list). A category
  in use is disabled instead of being deleted. The administration console (A1) is complete.

- **Administration › Duplicate clean-up** (ADM-40 to ADM-43): probable duplicates (same
  practice, same perimeter, same title ignoring accents and case, created at most 7 days
  apart); merge that carries links and comments over to the kept record, or “not a
  duplicate”.

- **Administration › Users and roles** (ADM-10 to ADM-13): members of the role AD groups
  read from the directory, effective role per perimeter and its source, date of last
  sign-in (the only data kept, 13 months), account assignments without access flagged.

- **Administration › Health and Audit log** (ADM-20 to ADM-31): state of the database, the
  directory, embeddings, the vault and background tasks, deployed version; audit
  log of every practice, filterable by author, practice, action, reference and
  period, exportable as CSV.

- **Observability** (O2): JSON log outside development, trace identifier on each
  line and in the `traceparent` header of responses; OpenTelemetry traces and metrics
  (HTTP, PostgreSQL, directory, discovery, notifications) exported if
  `OTEL_EXPORTER_OTLP_ENDPOINT` is defined.
- **Deletions in the interface** (SOC-14, M8): an Admin deletes a record, a
  problem included, and a manager an analysis or a corrective action, after a
  confirmation that recalls the reference and counts what goes with it (links, comments,
  analyses, relations, agreements…).

### Changed

- **API image**: it also listens on port **8081**, an internal port reserved for the
  optional features container; do not publish it (OPT-11).

- **Demo mode**: the optional features container starts automatically, and
  assisted ticket triage is enabled there with a fictitious test set. Resolved incidents
  serve as its neighbours, and a probable outage of four open incidents shows the banner
  and the notification. Docker Compose 2.24 or later is required (ADR-0009).

- **Assisted CMDB, default tasks**: measured on a test set of 55 CIs with a model that runs inside the IT estate,
  Rename, Reclassify and Criticality are offered by default; Normalise, Merge and Link, below 70 % precision,
  are switched off by default and are enabled in Administration › Optional features. A normalisation of an empty
  field is now discarded (CMA-09, CMA-11).

- **Sign-in page**: its four blocks first present assisted ticket triage, the
  Assisted CMDB and the MCP server, then the console by role.

- **Requests**: an approved request moves to In progress only with an appointed owner
  (REQ-13); a catalogue request already receives one from its model at approval.

- **Search and perimeters** (RAG-13): results the user cannot see are discarded
  before ranking; a user with narrow perimeters receives the whole list requested,
  and not a shortened list.

- **Major incidents**: a major incident declared without an owner leaves
  “New” only with a manager as owner; the console flags it
  “Owner to appoint” (INC-13).

- **Contributing**: the journal entry and the changelog note of a PR each go
  into their own file (`docs/archives/journaux/`, `changelog.d/`), so that
  two PRs open at the same time no longer conflict on these files.

- **Search**: the similarity floor moves from 0.5 to 0.47, calibrated on a set of
  queries (RAG-07, RAG-10): more good answers found by meaning, without
  an answer proposed to queries that have none.

- **Search**: vector similarity is computed in PostgreSQL by pgvector
  (HNSW index) instead of in the API's memory; the API's memory no longer grows with
  the index, and every process that reads the database sees the same index (ADR-0022, RAG-05).
- **Requirement**: pgvector 0.8.0 or later (iterative index scan); with an older
  version, the vector query is logged and search stays lexical.

- **`edge` development images**: the state of `main` is published on ghcr.io at each
  merge (green CI), and it is now the default image of the compose files — `latest`
  dated from 2026-10-19. The images of the withdrawn pre-releases 0.1.0 and 0.2.0 are no longer
  offered. Upgrading: `docker compose pull && docker compose up -d`.
- **Visual language v2** ([ADR-0021](docs/decisions/adr-0021-visual-language-v2-dark-and-new-emblem.md)):
  **dark theme by default** (light mode remains one click away, and remembered), night-blue surfaces
  in layers, turquoise accent, softened corners, headings in Geologica and text in IBM Plex Sans,
  text contrast raised to 4.5:1 in both themes. **New emblem** — a hexagonal
  “S” — in the sidebar, the sign-in page and the favicon.
- **Navigation**: an icon of its own for each entry of Configuration and Administration;
  compact entries, Configuration and Administration at the foot of the list, and a menu
  **collapsible** into a rail of icons (flyout menus on hover), remembered in the browser.
- **Reporting in widgets**: compact indicator tiles, subheadings by theme, health
  score as a gauge; charts at the size of their card, volumes and discovery as stacked
  columns (per week beyond 45 days).
- **API responses as DTOs** (A2): the API no longer returns its internal entities, but
  explicit response objects, with the same field names; internal navigations (problem
  of an analysis, raw discovery data…) no longer leave it. The contract is frozen by
  a test.

### Fixed

- **Changes, requests, improvement**: the owner (or the sponsor) of a committed
  record — change authorised, scheduled or implemented, request in progress, improvement
  validated or in progress — is changed only by the current owner, a member of their group
  or a manager of the perimeter. A third party no longer appoints themselves to implement, fulfil
  or commit at the next submission; without an owner, a manager appoints one (CHG-07,
  REQ-25, CSI-11).

- **Incidents**: a parent incident one of whose children is already resolved or closed can again
  change perimeter; its finished children follow it, with their regulatory notifications and the related
  alerts, and only the open children have to be detached first (INC-16, PER-07).

- **Incidents**: saving the record of an incident whose service is outside the catalogue
  no longer erases that service from the record, the list or reporting (SLM-10, INC-20).

- **Changes**: an implemented Emergency change can no longer be sent back to Normal, which
  closed it without a post-implementation review (CHG-15). An Emergency change scheduled during
  a freeze period that becomes Normal has its time slot checked again: the freeze refuses it (CHG-25).

- **Changes**: changing the type, the risk, the plans or the time slot of an
  Assessed change erases the CAB decisions already given; a “CAB” authorisation always covers
  the content that both managers saw (CHG-20).

- **Continual improvement**: once the improvement is validated, its value, its effort and its
  priority change only by a manager; the record freezes them for a user
  (CSI-12).

- **Problems**: the change created from a corrective action and the known error article
  created from the record are born in the problem's perimeter; a user of several
  perimeters is no longer refused (PRB-27, PRB-30, PER-04).

- **Resolving a parent incident** (INC-15, INC-16): resolving a parent also resolved a
  major child without a linked problem, which its direct resolution refused. That child now stays
  open; the API response lists it with the reason (`unresolvedChildren`).

- **Deadline of a request from a model without a target lead time** (REQ-22): a User could no longer
  change the desired deadline of a request from a catalogue model without a target lead time;
  only the computed deadline of a model with a target lead time remains reserved for managers.

- **Fields reserved for managers on a record** (INC-13, PER-06): the “Major
  incident” checkbox, the comment on a change's schedule conflict and the manager
  fields of a regulatory notification followed the AD role. They now follow the
  role on the record's perimeter, like the API: the manager of a perimeter,
  User in AD, declares a major incident from the record; an AD Manager who is a mere User of the
  perimeter no longer sees the checkbox enabled.

- **Knowledge, four eyes** (KB-03, KB-16): a manager who rewrites a published article
  of which they are the only author no longer republishes it alone; the article goes back to draft and
  another manager republishes it ([#215](https://github.com/chrraj7/S-Aloha/issues/215)).

- **Reference data without a perimeter on screen** (PER-13): the buttons of the standard change
  models, the request catalogue, freeze periods and end-of-support dates, and the
  **Configuration** section of the menu, followed the directory role; they now follow, like the API,
  the manager role on at least one perimeter — a directory User who manages a
  perimeter sees them, a directory Manager who is a mere user everywhere no longer sees them. The
  NIS 2 framework stays with the Admin.

- **Manager decisions on records** (PER-06): the review and the archiving request
  of a published article, submission for publication, the sustainability check of an improvement,
  the verification of a CI and the removal of someone else's attachment followed the directory
  role; they now follow, like the API, the role on the record's perimeter.

- **Retiring a service** (SLM-16): a service can no longer be retired as long as it carries an Active
  SLA, an open incident or request; the refusal cites the references concerned. An SLA
  no longer keeps alerting for a retired service.

- **CORS**: an origin of `Cors:AllowedOrigins` written with a trailing slash is
  accepted instead of being refused without a message (#239).

- **Child incidents**: a parent resolved as *Duplicate* leaves its children open and lists them
  with the reason, instead of resolving them as *Duplicate* without a link to the kept incident
  (INC-08, INC-16).

- **Configuration**: a User no longer creates a CI directly with the “Retired” status, reserved for the
  manager like retiring an existing CI (CFG-12).

- **Requalified requests**: the incident created by requalifying a request receives
  its SLA deadlines from its creation (REQ-12, INC-21).

- **Requests**: only the owner of the request (or a member of the owning group) and
  a manager declare it fulfilled (§ 4, REQ-25).

- **Incidents** (INC-27): saving the record of an incident from the interface no longer erases
  its observed start; the incident stays counted in the mean time to detect (MTTD).

- **Requests**: the “Requalify” block appears for the manager of the request's
  perimeter, and no longer according to the directory role (REQ-12, PER-06).

- **Requests**: changing the subject, the service or the beneficiary of an approved or
  in-progress request sends it back to approval; a fulfilled or closed request no longer changes them; only
  the requester and a manager change the beneficiary (REQ-04, REQ-07).

- **Changes**: only the owner of the change and a manager implement
  and close it (§ 4 of the specification).

- **Continual improvement**: only the sponsor and a manager commit an improvement
  and declare it completed; committing it requires a sponsor (CSI-11).

- **Projects and reserved registers**: the project manager's buttons (business case, stages,
  deliverables, deletions) and the creation of a service, an SLA or a NIS 2 assessment
  follow the role on the perimeter, like the API, and no longer the Active Directory role
  (PER-06, PRJ-04).

- **Requests**: an In progress request no longer loses its owner by a simple
  save, and a dispute sent without an owner is refused; the owner
  is replaced, not removed (REQ-13).

- **Projects**: the end-of-stage validation is refused on a closed or abandoned project,
  and its button is no longer offered there (PRJ-07, PRJ-21).

- **Requests**: saving the record of a request whose service is outside the catalogue
  no longer erases that service; the approved request no longer goes back to approval, and
  disputing a fulfilled request is possible again (REQ-04, REQ-10).

- **Child incidents**: resolving a parent incident resolves only its children of the
  same perimeter (INC-16, PER-07).

- **Regulatory notification alerts** (SOC-23, DRG-01): when an incident changes
  perimeter, the alerts of its notifications follow it along with them.

- **“Open a linked problem”** (INC-14): the button on an incident's record failed for
  a user of several perimeters (“Choose the record's perimeter.”) and,
  for an Admin, created the problem in the default perimeter; the problem is now
  created in the incident's perimeter.
- **Regulatory qualification of a security incident** (INC-41, PER-06): the
  “Qualify” form followed the directory role; it now follows the role on the
  incident's perimeter, like the API — a manager of the perimeter sees it, a directory Manager who is a
  mere user of that perimeter no longer sees it.
- **Deadline of a catalogue request** (REQ-22): saving the record of a request from
  a model with a target lead time was refused to a User (“Only a manager changes the
  deadline…”), and brought the deadline back to midnight for a manager; the same day sent back
  by the form now keeps the computed deadline, time included.
- **Reporting charts**: a chart first shown empty (“No data over the
  period”), or shown again after “See the data”, kept a fallback width stretched to
  its card, with enlarged tick marks; it follows the width of its card again.
- **Full report (PDF) of reporting**: the PDF contained only one page, the height of a
  screen; it now unrolls all the tabs (one per page), in light theme and with its
  bars even when the browser does not print backgrounds.
- **My preferences**: the page stayed empty — the call for the email preferences was
  overwritten by the session's (same name in the API client) and the application
  stopped on opening. An **error guard** now prevents any blank page:
  a page that fails shows a message, and the menu stays usable.
- **Demo mode**: loading the sample data stopped at the first
  problem, refused by the rules of the practices added since (problem linked to an incident
  before the analysis, CI linked before a change is assessed, authorisation by someone other than
  the requester, standard change drawn from a model, four-eyes publication, reason
  for waiting, value and effort of an improvement). It loads the whole set again.
- **Import of the OUI register** (CFG-50) refused with 413: nginx limited the request body to
  1 MB, when `oui.csv` is about 4 MB. The limit of `/api/` moves to 16 MB (also covers
  the text of the NIS 2 framework, 5 MB); a size refusal by a proxy is shown clearly.
- **Users and roles** (ADM-10) and the **directory scan** (discovery) failing
  with error 500 against an Active Directory: the referrals that AD returns to its other
  partitions (Configuration, DNS zones) are now skipped.
- **Session cookie** without the `Secure` attribute behind a TLS proxy (Traefik, ingress):
  nginx passes on the scheme received from the upstream proxy.
- Non-JSON lines at startup (“Cannot load library libgssapi_krb5”): Npgsql's GSS
  encryption is disabled, unless explicitly chosen in the connection string.

- **End-of-support dates**: the list (`GET /api/discovery/end-of-life`) is again readable by
  all users, as documented; it required the Manager role.

### Security

- **Audit of the interface's dependencies**: a high or critical advisory always blocks the
  shipped package; on build and test tooling, a dated exception, one advisory at a
  time, can wait for a fixed version.

- **Evidence of a NIS 2 assessment** (PER-08, NIS-08): a piece of evidence is described (reference,
  title, link) only if the reader sees the designated record in their current perimeter;
  elsewhere, it counts without being described (“Record in another perimeter”), in the
  questionnaire as in the export, and cannot be removed.

- **NIS 2 summary and degraded service** (PER-08, NIS-14, NIS-15, CFG-18): the action linked to a
  gap and the CI at fault in a degraded service are described only in the caller's
  perimeters; elsewhere, they count without a reference or a link (“Action in another
  perimeter”, “CI in another perimeter”).

- **Password of the directory service account outside `docker-compose.yml`** (S1): it
  is provided by the environment (`LDAP_BIND_PASSWORD`), like the other secrets; outside
  development, the API refuses to start if it is empty, a bind without a password being
  anonymous. An installation started with `docker-compose.yml` alone must now provide
  this variable; the demo does not change.

- **CORS limited to the configured origins** (S3): the API no longer accepts requests from
  any origin. `Cors:AllowedOrigins` lists the allowed external origins; empty
  by default, which is enough for the provided frontend (same origin, through nginx).

- **Closing incidents** (INC-10): only a manager of the perimeter closes a resolved
  incident; a User resolves or reopens it, but their closure request is refused (403).

- **Regulatory notifications and perimeters** (DRG-01, PER-07): when an incident changes
  perimeter, its notifications follow it; a notification no longer changes perimeter on its own.

- **Discovery and perimeters** (PER-05, PER-06, PER-07, CFG-41): an asset reconciled with a CI
  since moved to another perimeter no longer updates that CI; it goes back to
  reconciliation in its own perimeter only, and the staging area returns the reconciled CI (list, asset
  record) only if the manager can see it.

- **Child incidents and perimeters** (PER-07, INC-16): an incident attached to a parent no longer
  changes perimeter; it is first detached from its parent, then moved.

- **CSV exports of the interface** (REP-08, inventory, compliance summary): a cell
  that contains a carriage return is put in quotes, as in the export of the audit
  log; it stays a single cell when opened in the spreadsheet.

- **Parent incidents and perimeters** (PER-07, INC-16): an incident that has attached children
  no longer changes perimeter; its children are detached first, then it is moved.

- **Relations proposed by discovery** (CFG-55, PER-05, PER-07): a proposal
  describes only the CIs the caller can see, and is accepted only if its two CIs are still in
  the proposal's perimeter; a CI moved between two scans can no longer be linked from
  the old perimeter.

- **No sample secret in `docker-compose.yml`** (S1): the PostgreSQL password, the
  JWT key and the vault key are provided by the environment (`POSTGRES_PASSWORD`,
  `JWT_KEY`, `DISCOVERY_VAULT_KEY`, for example `docker compose --env-file …`); the sample
  values remain only in `docker-compose.demo.yml`. An installation started with
  `docker-compose.yml` alone must now provide these three variables.

- **LDAPS with the directory's authority** (S2): the domain controller's certificate must
  carry the “server authentication” usage, as with the system's validation
  ([operations § LDAPS](docs/reference/operations.md#ldaps)).

- **Pull request checks**: a PR proves its change by a test that fails without
  it (Preuve job), can neither remove nor disable a test (Garde-fous), and its added
  dependencies as well as its workflows are analysed; a red CI on `main` opens a
  `main-rouge` issue. Two expression injections fixed in the image publication
  workflows.

- **Authorised change modified by a manager** (CHG-07, CHG-20, CHG-21, CHG-22): the
  change goes back to assessment when it is made by the requester, when the
  change falls under the CAB (Normal with High risk) or when the new time slot creates a conflict
  without a comment from the authority; otherwise, it counts as an authorisation in the name of the manager who
  made it, and no longer of the one who had authorised the previous version.
- **CSV exports: neutralised cells** (ADM-31, REP-08, inventory, compliance summary):
  a text value that starts with `=`, `+`, `-`, `@`, a tab or a carriage return
  is preceded by an apostrophe, so that the spreadsheet reads it as text; numbers
  stay numbers.
- **Reference data without a perimeter** (PER-13): freeze periods, standard change models,
  request catalogue, end-of-support dates and categories are kept by the Admin or by a manager
  of at least one perimeter, according to the role per perimeter and no longer according to the AD group (ADR-0014
  D4). An account of the AD Manager group assigned User everywhere no longer writes there; an AD User
  who manages a perimeter writes there.
- **Alerts of a moved record** (SOC-23, PER-07): when a record
  changes perimeter, its alerts follow it; they are read according to the new
  perimeter, in the bell as in the email digest.
- **History of a record** (SOC-20): it now follows the visibility of the record
  (PER-05); the history of perimeters and settings is reserved for the Admin.
- **Session token in an HttpOnly cookie** (S5): the token is no longer readable by the page's
  scripts; `SameSite=Strict` cookie, `Secure` over HTTPS, CSRF protection by the
  `X-S-Aloha` header, server-side sign-out; nginx serves a content security policy
  (CSP) and `X-Content-Type-Options`.
- **Tightened CSP**: fonts are served by the application; the policy no longer allows
  any external domain for styles and fonts (`style-src 'self'`,
  `font-src 'self'`).

### Upgrading

- **Images**: the compose files now take the latest published version (`latest`)
  by default, and no longer `edge`; `S_ALOHA_VERSION=v1.0.0` pins this version,
  `S_ALOHA_VERSION=edge` follows `main`. An installation that followed `edge` checks the
  instructions below, those about secrets first (S1: `POSTGRES_PASSWORD`, `JWT_KEY`,
  `DISCOVERY_VAULT_KEY`, `LDAP_BIND_PASSWORD`).

- **PostgreSQL image**: `pgvector/pgvector:0.8.7-pg16` replaces `postgres:16-alpine`. A
  database created by the old image is backed up then restored (or its indexes are
  rebuilt with `REINDEX DATABASE`): text sorting differs between Alpine and Debian
  ([operations § Search](docs/reference/operations.md#search)). A managed
  PostgreSQL must offer the `vector` extension.

- **Last sign-in (ADM-12)**: the `LastLogins` migration creates a table (account, date);
  to be mentioned in the organisation's record of processing activities.
- **Attachments**: the `Attachments` migration adds the `Attachments` table. Enable
  storage in the console (operations, § Attachments and emails). A proxy placed in front of
  `web` must accept requests of the size of the attachments.
- **Emails**: the `MailNotifications` migration adds the `MailPreferences` table and the
  `MailSettings.PublicUrl` column. Fill in the interface's address for links
  in emails.
- **Improvements and notifications**: the `Lot3Fin` migration adds nine columns.
- **Repository and images**: the repository is now `github.com/chrraj7/S-Aloha` and the images
  `ghcr.io/chrraj7/s-aloha-*`; the old addresses redirect, but a `docker-compose.yml`
  copied before this change needs updating.
- **Configuration**: the `ConfigurationLot3` migration adds the `ConfigurationItems.Attributes` column.
- **Knowledge**: the `KnowledgeLot3` migration adds two tables and three columns. The
  articles already published are at version 0 until their next publication. A manager
  who writes an article alone now has it published by another manager or an Admin.
- **Changes**: the `ProblemChangeLot3` migration adds six columns to the standard models.
- **Incidents**: the `IncidentParent` migration adds the `Incidents.ParentId` column.
- **Mail and storage**: the `PlatformSettings` migration adds two settings tables.
  Nothing is enabled: set and try in the console. The secrets depend on
  `Discovery:VaultKey`, which must therefore be fixed.
- **Requests**: the `RequestTasksSatisfaction` migration adds two tables (tasks of the model and
  of the request) and four columns.
- **Incidents and problems**: the `IncidentProblemLot2` migration adds seven columns; the
  existing problems are proactive (none is blocked after the fact), new ones reactive
  by default.
- **Requests**: the `RequestContestRequalify` migration adds two optional columns.
- **Changes**: the `ChangeFollowUps` migration adds two optional columns.
- **Regulatory notifications**: the `RegulatoryNotifications` migration adds seven optional
  columns to incidents and a table.
- **Upstream proxy**: a second nginx in front of S-Aloha (ingress-nginx for example) keeps its own
  1 MB limit; raise it to 16 MB (`nginx.ingress.kubernetes.io/proxy-body-size: 16m`) for
  imports. Traefik imposes none by default.
- **WinRM (CFG-57)**: enable WinRM over HTTPS (port 5986) on the hosts to inventory and
  put the discovery account in “Remote Management Users”. No migration.
- **Hypervisors (CFG-54)**: the `Hypervisors` migration adds a column (existing keys:
  “ssh”) and a table; create a Proxmox token (PVEAuditor role) or a read-only vCenter
  account.
- **SSH inventory (CFG-52)**: the `SshInventory` migration adds two columns and two tables;
  create a dedicated SSH account, without sudo, on the servers to inventory.
- **SNMP v3 (CFG-51)**: the `SnmpV3Interfaces` migration adds three optional columns;
  the v2c communities and the existing tasks remain valid.
- **Vendors (CFG-50)**: the `PassiveFingerprint` migration creates an empty table; to
  benefit from it, import `oui.csv` (https://standards-oui.ieee.org/oui/oui.csv) as Admin.
- **Categories (ADM-52)**: the `Categories` migration takes over the categories already entered on
  incidents and problems; from then on, a category is chosen from this list. Review it
  in Configuration › Categories to disable unwanted variants.
- **Session (S5)**: everyone signs in again once. A script that called
  `POST /api/auth/login` and read `token` in the response adds `"returnToken": true` to its
  request. Behind a TLS reverse proxy, pass on `X-Forwarded-Proto` for a
  `Secure` cookie.

## Stage of 2026-10-19 (formerly pre-release 0.2.0)

All practices leave the MVP stage; configuration gains the application
portfolio, hardware assets and automatic network discovery; the API is hardened
(sample secrets refused, token audience, unreachable directory reported). **Read the
Upgrading section before installing**: database migrations, new secrets to provide.

### Added

- **Augmented CMDB and automatic discovery** (F13 workstream): a CI's record carries its
  technical identification (IP, MAC, system), the **application portfolio** (code,
  department, business owner, IT owner, criticality, RTO / RPO, GDPR, NIS 2, application
  life cycle) and the **hardware assets** (vendor, model, serial number, warranty,
  end of support). **Discovery** by IP sweep, SNMP v2c and the Active Directory directory,
  scheduled per task (frequency, time window); the devices found wait in
  a **staging area** where they are reconciled with CIs (serial number, MAC, host name, IP),
  created as CIs or ignored; unknown assets (shadow IT) flagged. Encrypted **credential vault**
  (SNMP communities, domain accounts), **end-of-support reference data**,
  exportable **inventory report**, **Configuration & inventory** tab of the
  dashboard, staging area block in the managers' console (CFG-39 to CFG-48, REP-50 to REP-53).

- **Projects leaves the MVP**, the last practice: PRJ-22 (forecast of the end date) and PRJ-34
  (console) are in place. **All practices have left the MVP stage**; the mention
  disappears from the README and the feature map.

- **Projects**: **forecast end date** (sprint velocity, scheduled phases or progress),
  compared with the time tolerance (PRJ-22); **console**: projects to validate, projects out of
  tolerance or with overdue milestones to follow up, my projects (PRJ-34). The console also shows
  the overdue requests, which the API already provided (REQ-30).

- **Changes leaves the MVP**: all the rules listed for its exit are in place
  (CHG-14 to CHG-16, CHG-20, CHG-21, CHG-24 to CHG-26); the **(MVP)** mention disappears from the
  README and the feature map. A Standard change requires a standard model; the affected CIs
  of a model are still to come.

- **Change governance**: a normal change with high risk is authorised by the
  **CAB** — two distinct managers approve, one reasoned rejection is enough (CHG-20); **freeze
  periods** on the schedule, where only an emergency change can be scheduled (CHG-25); **standard
  change models**: a Standard change is created from an active model, from which it takes
  the plans and the risk (CHG-26). Migration `ChangeCabFreezeModels`.

- **Changes**: actual dates required for implementation and closure, overrun of
  the scheduled end flagged (CHG-14); post-implementation review required to close an emergency
  or failed change (CHG-15); a normal or emergency change is assessed with at least one
  linked CI (CHG-16); the requester does not authorise their own change, except the Admin (CHG-21).
  Migration `ChangeActualDatesReview`.

- **Requests leaves the MVP**: all the rules listed for its exit are in place (REQ-09,
  REQ-20 to REQ-23, REQ-30, REQ-31); the **(MVP)** mention disappears from the README and the
  feature map. The model remains optional (a free request is possible); tasks (REQ-24,
  REQ-25) remain in batch 3.

- **Request catalogue** (REQ-20): managers keep models (subject, service,
  approval required, target lead time, fulfilment group); a request is created from a model,
  which gives its subject and service. A **pre-approved** model creates the request Approved
  (REQ-21); the **deadline** is computed at approval in service hours and only a
  manager changes it (REQ-22); the **fulfilment group** becomes owner (REQ-23).
  **Overdue requests** marked, followed up and listed in the console (REQ-30). Migration
  `RequestCatalog`.

- **Incidents leaves the MVP**: all the rules listed for its exit are in place (INC-07,
  INC-11, INC-13, INC-20 to INC-22, INC-24, INC-25); the **(MVP)** mention disappears from the README
  and the feature map.

- **Incidents**: the owner of a major incident must be a manager of the incident's
  perimeter, checked in the directory (INC-13); **SLA state** of each incident (at risk,
  breached, suspended, met…) on the record and in the register, and incidents at risk or
  overdue in the Urgent group of the console of the owner and the managers (INC-24).

- **Service levels and Continual improvement leave the MVP**: all the rules listed
  for their exit are in place (SLM-04, SLM-10, SLM-13, SLM-14, SLM-20, SLM-22 to SLM-24;
  CSI-10, CSI-12, CSI-20, CSI-21, CSI-23); the **(MVP)** mention disappears from the README and
  the feature map. Respect of an SLA is measured; without a compliance target filled in, it
  triggers no alert. Measured availability (SLM-21) remains in batch 3.

- **SLA compliance measured** (SLM-20): monthly share of the service's incidents resolved within
  the lead time, per priority, on the SLA record and through `GET /api/agreements/{id}/compliance`;
  optional **compliance target** on the SLA. A completed month below the target **alerts** the
  managers and **proposes an improvement** linked to the SLA (SLM-23, CSI-20). Migration
  `AgreementComplianceTarget`.

- **Service hours**: each service carries its working days, its time range, its public
  holidays and its time zone; the SLA deadlines of incidents are counted in them (SLM-14, INC-22).
  **Reasoned wait**: putting an incident On hold requires a reason (user,
  supplier, change); the SLA clock stops during the wait and the deadlines are
  extended accordingly on resumption (INC-07, INC-22). Migration `ServiceHoursOnHold`.

- **Catalogue service** on incidents, problems and requests: chosen from a list instead
  of free text, its name copied for display and reporting; the incident's SLA deadline
  follows this service (SLM-10, INC-20); a retired service can no longer be chosen for a
  new record or a new SLA (SLM-15). Migration `ServiceCatalogLinks`: the
  old labels equal to the name of a catalogue service are attached to it.

- **Service levels**: an SLA whose validity has passed **expires** on its own, the
  managers are told (SLM-04); **response times** P1 to P4 in the SLA and
  response deadline on the incident (SLM-13); **SLA review**: findings and
  decisions recorded, next review postponed by 12 months (SLM-22). Migration
  `AgreementReviewResponse`.

- **NIS 2 compliance leaves the MVP**: all the rules listed for its exit are in place
  (NIS-08, NIS-09, NIS-14, NIS-16, NIS-17, NIS-18); the **(MVP)** mention disappears from the README
  and the feature map. Evidence is linked to records; attachments
  will follow with SOC-25.

- **NIS 2 compliance — evidence and comparison**: each answer carries its **evidence**,
  records designated by their reference (change, article, CI…), included in
  the export (NIS-08; attachments to come with SOC-25); **Comparison** tab with another
  assessment of the same perimeter: change in scores by pillar, objective and
  theme, requirements whose answer changed (NIS-09). Migration `AssessmentEvidence`
  (new table).

- **NIS 2 compliance**: the summary shows for each gap the linked improvement action and
  its status (NIS-14); date of the next assessment (12 months after validation by
  default), reminder to the lead at the deadline and “To renew” entry in the managers'
  console (NIS-16); **CSV export of the summary** for auditors (NIS-17).
  Migration `AssessmentNextDate` (one nullable column).

- **Problems**: reopening a resolved or closed problem requires a reason (PRB-10); a corrective
  action is declared done only by its approver (A) or a manager, its
  responsible (R) requests approval, the A is notified (PRB-25); **create a change
  from an action**: title and description taken over, change attached to the action and linked
  to the problem (PRB-27, CHG-23). Migration `ProblemReopenActionApproval` (nullable columns).

- **Configuration leaves the MVP**: all the rules listed for its exit are in place
  (CFG-12 to CFG-15, CFG-20 to CFG-22); the **(MVP)** mention disappears from the README and the
  feature map.

- **Configuration**: verification of a CI by its owner or a manager, reminder
  to the owner of an In service CI not verified for 12 months (CFG-15); services affected
  by a CI and by its downstream CIs (CFG-21); **Impact** tab on a change's record
  (CFG-20); a CI moved to Out of service is also notified to the owners of the affected services
  (CFG-22). Migration `CiVerification` (two nullable columns).

- **Continual improvement**: source of each improvement and original record
  linked (CSI-10); value and effort rated at validation, priority computed (CSI-12);
  overdue improvement followed up with its sponsor (CSI-21); **recurrence after a fix**:
  a new incident linked to a resolved or closed problem alerts the managers and proposes
  a linked improvement (PRB-23, CSI-20).

- **Knowledge leaves the MVP**: all the rules listed for its exit are in place
  (KB-10, KB-11, KB-12, KB-17, KB-20, KB-21); the **(MVP)** mention disappears from the README and
  the feature map. RAG-10 (search calibration), waiting for a set of real
  queries, does not condition it (decision of 2026-10-13).

- **Dated notifications** (SOC-21): periodic check (15 minutes, `Notifications:IntervalMinutes`) — SLA at risk → owner; SLA breached and P1 incident → owner and managers (escalation, INC-18); eve of an implementation → owner of the change; overdue corrective action → R, A and managers; article review due → owner; SLA expiring within 30 days → managers, SLA review due → service owner. The same event is notified only once.

- **In-app notifications** (SOC-21, SOC-23): bell with a counter of unread ones;
  every assignment notifies the new owner (or their group); decisions awaited →
  managers of the perimeter (request submitted, change assessed, improvement proposed,
  article submitted, major incident); decisions given → requester (approval, rejection,
  authorisation, publication, validation, problem qualified or closed, incident resolved);
  corrective action assigned → its R and its A. Never for a record the
  recipient cannot see, never to the author of the event.

- **Comments** (SOC-24): “Comments” tab on each record; a comment is
  public (read by the requester) or a work note (read and written by those who handle
  the record, never by a requester who is not involved); removal by the author
  or an Admin.

- **NIS 2 compliance — framework version** (NIS-18): each assessment records the
  ReCyF version assessed; at validation, its applicable requirements are frozen, and a
  new embedded version changes neither its questionnaire, nor its score, nor the reporting
  summary; reopening it realigns it with the current version.

- **Administration › Perimeters** (Admin): list of perimeters (deleted ones greyed out and
  restorable), creation, record with renaming, attached records per practice,
  assignments of users or AD groups chosen from the directory (Manager or User),
  soft deletion and permanent deletion when nothing is attached (PER-01, PER-02,
  PER-12). Step 6 of batch 1 is finished.
- **Perimeters — cross-cutting views** (batch 1, step 6): a link to a record of
  another perimeter stays visible but masked; the console, reporting, search and
  similar cases are limited to the user's perimeters, the console's steering to the
  perimeters they manage; “Perimeter” filter in the console and reporting (PER-08,
  PER-09).

- **Perimeters — rights and visibility** (batch 1, step 6, second part): everyone sees the
  records of their perimeters (plus the service catalogue and published articles)
  and creates in one of them (choice offered as soon as they have several); manager
  decisions require being Manager of the record's perimeter, and the role per
  perimeter takes precedence over the AD role; moving a record requires being manager of both
  perimeters, and is recorded in the log. An account without an assignment keeps its AD role on
  “Organisation” (PER-03 to PER-07, PER-10 amended).

- **Knowledge beyond the MVP**: content rendered as **Markdown** without raw HTML (Reading
  tab, KB-10); review date set to one year at publication (KB-11); known error
  article created from the problem, then proposed for archiving when the problem is
  fixed (PRB-30, KB-12); use of the article (linked incidents and requests, KB-14);
  review confirmed by the owner or archiving requested (KB-17); archiving and reactivating
  reserved for managers (KB-18); draft submitted for publication, which goes up into the
  managers' decisions (KB-21).

- **Perimeters — model and administration** (batch 1, step 6, first part): perimeters
  (department, site, entity) with soft deletion, restoration and controlled permanent
  deletion; assignments of users or AD groups with the Manager or User role;
  counters per practice; everything recorded in the audit log. On upgrade, each
  record is attached to the “Organisation” perimeter: rights are unchanged
  (PER-01, PER-02, PER-10 to PER-12).

- **Reporting**: dashboard with tabs — overall summary with an explained health score,
  incidents, problems, changes and projects, compliance and metrics; period filters
  (7, 30, 90 days, 12 months, custom) and service; alert badges on the tabs;
  CSV export of the active tab (Excel) and PDF of all tabs (REP rules).
- **Incidents**: resolution deadline drawn from the service's active SLA (INC-21,
  partial), first contact resolution (INC-23), observed start and MTTD (INC-27).

- **Projects** (project management, ADR-0015): the method — Scrum, Kanban, V-model,
  PRINCE2 or hybrid — enables the project's components (backlog, sprints and burndown,
  board, phases or stages, milestones, deliverables, risks, project issues, business case,
  tolerances). The project manager creates and leads, a manager validates the launch;
  progress summary and tolerance alerts. New menu section **Projects**
  (green marker) between Practices and Compliance & regulation.

- **AD groups in the token** (batch 1, step 5): an incident, a request, a change,
  an improvement or an action entrusted to an AD group appear in “My work”,
  “Assigned to me” and “My actions” of each of its members; a member of the group
  designated R or A of an action has its rights (SOC-10, PRB-26 — resolves M3).

- **Navigation**: **Compliance & regulation** section (purple marker, all roles)
  between Practices and Configuration; “NIS 2 compliance” moves there under the label “NIS 2”,
  the Practices section keeps only the 8 ITIL practices. Collapsible sections (except
  Steering), choice remembered in the browser; the section of the open page stays expanded.

- **NIS 2 compliance**: assessment against the ANSSI's French Cyber Framework (entity
  category, questionnaire scored 0 to 3, scores per theme, objective and pillar, maturity,
  gaps, improvement actions); structure of the framework embedded, text of the requirements
  imported by the administrator (ADR-0012). First entry of the Configuration section.
- **Hybrid search** (words and meaning): “Search first” block in knowledge,
  “Similar cases” on incident and problem records, Administration › Search
  index; `bge-m3` model in the new `embeddings` service (optional, about
  1.2 GB downloaded at first startup); without it, full-text search (ADR-0013).
- Configuration: impact view of a CI, upstream and downstream, transitive (#30).
- Changes: detection of schedule conflicts, two non-rejected changes on the
  same CI with overlapping time slots (#29).
- **History** on each record: audit log of creations, changed fields
  (old and new value), transitions, deletions and links, with author and date;
  kept for 3 years (SOC-20).
- **Forced transition** by an administrator, outside the life cycle, with a mandatory
  reason recorded in the history (SOC-05).

- **Rights and statuses — step 4 of batch 1**:
  - Incidents: controlled reopening — window of 10 working days, mandatory reason (to
    renew at each reopening), counter `ReopenCount` (INC-11); major character
    declared or withdrawn by a Manager only, priority forced to P1, named owner
    (not a group) appointed by a Manager (INC-13).
  - Service requests: **Cancelled** status (final), cancellation reserved for the requester or
    a Manager, date `CancelledAt` recorded (REQ-09).
  - Configuration: retiring a CI reserved for the Manager (CFG-12), blocked if an open incident or
    change is linked to the CI (CFG-13), linking forbidden to or from a Retired CI
    (CFG-14).
  - Problems: changing an action (title, description, deadline, RACI) reserved
    for the R, the A or a Manager; updating the status alone stays open to everyone
    (PRB-24 — resolves M7).

### Changed

- **Move to .NET 10 (LTS)**: API on `net10.0`, EF Core 10, Npgsql EF 10, JwtBearer 10,
  Swashbuckle 10 (OpenAPI 3), LDAP client 4 (asynchronous); Docker images `sdk:10.0` and
  `aspnet:10.0`. Frontend on **React 19**, Vite 8, Vitest 5. .NET 11 is still only a
  release candidate: it will be adopted at its stable release.

- **Looking up an account in the directory**: Active Directory referrals are
  ignored; an unknown account is refused as owner of a major incident, and
  sign-in no longer logs a false LDAP failure.

- **Page subtitles**: the ITIL version number is removed (“(ITIL)”); the Problems
  page cited an old edition of ITIL whereas the application follows the current
  practices.
- **Problems on the common base**: the Problems module now rests, like the other
  practices, on `Record` and `RecordController` (register, transitions, forced transition,
  perimeters, log); it gains a **problem manager** (AD owner, by default
  the manager who qualifies, in their “My work”, PRB-21). API unchanged for
  existing clients.
- **NIS-15**: creating an improvement action from a gap is now reserved for
  managers (of the assessment's perimeter), as the rights table states; the API
  accepted it from any user.
- **Life cycle validations** (batch 1, step 3): taking on an incident with an
  owner (date of first take-on); resolution code, a duplicate linked to the
  kept incident; reason for rejecting requests and changes; plans required at
  the assessment of a change, scheduled end; owner of an in-service CI or
  service; CI name unique per environment; consistent active SLA (complete and
  increasing targets, only one per service and customer); improvement measurable at validation,
  completed at step 6, reasoned abandonment; problems: closed values, workaround for a
  known error, root cause and finished actions to resolve, closure code, RACI
  rules when changing an action, completion date kept (#23, #24, #28).
- **Constrained status transitions** (SOC-05): each practice accepts only the
  transitions of its documented life cycle; another is refused with the reachable
  statuses, and the record offers only those. Final statuses: incident closed,
  request rejected or closed, change rejected or closed, CI retired, SLA expired, improvement
  completed.
- Sign-in page: title “Steer the IT service, from incident to improvement.”;
  brand subtitle “ITIL platform”.

### Security

- **Sample secrets refused** (S7): outside development, the API refuses to start with the
  JWT key, the discovery vault key, the service account password or the database
  password shipped as samples, or with a JWT key shorter than 64 characters; demo mode accepts them explicitly
  (`Security:AllowSampleSecrets`) and logs it.
- **Token audience** (S8): tokens carry and must carry the `S-Aloha` audience
  (`Jwt:Audience`).

### Fixed

- **Unreachable directory** (R6): sign-in answers “Directory unreachable” (503) instead
  of “invalid credentials”, and the search for people and groups answers 503 instead
  of a 500 error. A domain controller that does not respond is abandoned after
  `Ldap:TimeoutSeconds` (5 s by default) instead of the system's TCP timeout (R7).

### Upgrading

- **Secrets**: an installation outside the demo that keeps the sample JWT key, vault key
  (`Discovery:VaultKey`), database password or service account password no longer
  starts (S7): replace them before
  upgrading. Tokens issued before the upgrade have no audience: everyone signs in again
  once (S8).
- **.NET 10**: rebuild the images (`docker compose build`); no database migration
  comes with this move. In development: .NET 10 SDK and `dotnet-ef` 10
  (`dotnet tool update -g dotnet-ef --version 10.*`); `DOTNET_ROLL_FORWARD` is no longer needed.
- `docker compose up` now starts the `embeddings` service and downloads the
  `bge-m3` model (about 1.2 GB) at first startup; to do without it:
  `docker compose up -d db api web` and an empty `Embeddings__Url`
  ([operations § Search](docs/reference/operations.md#search)).
- **Discovery (CFG-45)**: set `Discovery__VaultKey` (32 characters at least, outside the
  repository) **before** saving a first credential, then never change it: the
  secrets already encrypted would become unreadable. The `CmdbDiscovery` migration is applied at
  startup. The IP sweep needs the API to reach the targeted networks (ping and TCP ports;
  a container without ICMP sticks to ports).
- **Application portfolio and hardware assets (CFG-43, CFG-44)**: an In service or
  Out of service application must now carry its code, its department, its governance
  pair and its criticality; a network or storage device or a workstation, its
  vendor, its serial number and its location. Existing CIs stay readable,
  but their next change will require these fields: complete them from the inventory
  (“Incomplete governance” filter).

## Stage of 2026-10-06 (formerly pre-release 0.1.0)

First public opening of the repository.

### Added

- Action-oriented console, composed server-side according to the role (Admin, Manager,
  User).
- Problem management: priority impact × urgency, root cause analyses (5 Whys,
  Ishikawa 6M, fault tree), known errors, corrective actions with a RACI
  matrix assigned to users or AD groups.
- Seven ITIL practices as MVP: incidents, requests, changes (with schedule),
  configuration (CIs and relations), service levels (catalogue and SLAs), knowledge,
  continual improvement; links between records of all processes.
- Reporting: MTTR for problems and incidents, rate of successful changes, delays,
  volumes per process.
- Active Directory identity (LDAP → JWT), without a local account; light and dark themes.
- Demo mode: Samba AD directory and fictitious sample data, without a company
  AD.
- Images published on `ghcr.io`: `s-aloha-api`, `s-aloha-web`, `s-aloha-annuaire-demo`.
- EF migrations, with takeover of databases created by the development versions.

### Upgrading

- First version: no upgrade from a published version. A database created before
  the EF migrations is taken over automatically
  ([ADR-0008](docs/decisions/adr-0008-ef-migrations.md)).
- Default configuration intended for evaluation: follow the
  [hardening list](docs/reference/security.md#hardening-points-before-production)
  before any move to production.
