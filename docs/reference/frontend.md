# 🖥️ Frontend

> React 19 + Vite 8 + react-router 7, served by nginx. No component library: native CSS with tokens ([ADR-0004](../decisions/adr-0004-keep-the-dotnet-react-stack.md), [ADR-0005](../decisions/adr-0005-token-based-visual-language-in-native-css.md)).

<sub>[← Documentation](../readme.md) · [Product](product.md) · [Business rules](business-rules.md) · [Architecture](architecture.md) · [Database](database.md) · [Frontend](frontend.md) · [Operations](operations.md) · [Security](security.md) · [Glossary](glossary.md)</sub>

## Structure

```
frontend/
├── index.html                    # metadata, theme script before rendering
├── nginx.conf                    # serves the build, proxies /api/ to the api service
├── public/favicon.svg            # emblem on a navy tile (ADR-0021)
└── src/
    ├── main.jsx
    ├── api.js                    # fetch client (HttpOnly session cookie, X-S-Aloha header, ADR-0018); 401 ⇒ back to /login
    ├── App.jsx                   # declaration of the routes
    ├── styles.css                # tokens, themes, components — see § Design
    ├── assets/fonts/             # Geologica, IBM Plex Sans and Mono (woff2, OFL)
    ├── core/                     # UI core, shared by the practices
    │   ├── about.js              # source code URL and licence (AGPLv3, VITE_SOURCE_URL)
    │   ├── fields.js             # shared fields (title, description, AD owner), date formats, organisation time (ORG-11 to ORG-14)
    │   ├── organisation.js       # organisation read without signing in before the first display, read again after a setting: identity and time zone, useOrganisation (GET /api/organisation, ORG-07)
    │   ├── features.js           # turned-on optional features (GET /api/features), useFeatures, OPT-04
    │   ├── itemTypes.js          # linkable types → label and page (mirror of ItemLinks on the API side)
    │   ├── navigation.js         # navigation tree: visible workspaces, active entry, palette (NAV-01 to NAV-05)
    │   ├── navMemory.js          # pinned and recent items, in the browser (NAV-06)
    │   ├── useNavCounters.js     # counters of the queues (GET /api/console/counters, NAV-04)
    │   ├── components/
    │   │   ├── Layout.jsx        # workspace rail and panel (desktop) / drawer (mobile), from the registry (ADR-0027)
    │   │   ├── CommandPalette.jsx # “Go to” palette (Ctrl K): pages, recent items, creations, record by reference
    │   │   ├── ThemeToggle.jsx   # light / dark switch
    │   │   ├── icons.jsx         # inline SVG icons
    │   │   ├── DirectoryPicker.jsx # search in the AD directory (user or group)
    │   │   ├── RaciEditor.jsx    # RACI editor (role + DirectoryPicker)
    │   │   ├── RecordList.jsx    # register of a practice: filters, creation, table
    │   │   ├── RecordDetail.jsx  # record: action header, what is pressing, tabs, context
    │   │   ├── RecordActions.jsx # steps as named buttons and their dialogs, “⋯ More”
    │   │   ├── RecordBlocks.jsx  # read-only information in blocks, “Edit” per block
    │   │   ├── RecordForm.jsx    # form described by fields; API ↔ form conversions
    │   │   ├── Loading.jsx       # shared loading: announced skeleton (role="status", aria-busy), page or area
    │   │   ├── OrganisationBrand.jsx # co-branding (ORG-02 to ORG-06): logo, panel header, sign-in card, support contact
    │   │   ├── Notice.jsx        # shared feedback message: announced error (role="alert"), success, warning, information
    │   │   ├── ConfirmDialog.jsx # shared confirmation dialog; confirmAction() returns a promise
    │   │   ├── CopyButton.jsx    # “Copy” that confirms, fallback without a clipboard
    │   │   ├── StatusBadge.jsx   # status badge according to the declared tone
    │   │   ├── DataTable.jsx     # shared table: column headers, empty value as “—”, one card per row on a phone
    │   │   ├── Tabs.jsx          # tabs following the ARIA “Tabs” pattern: linked panels, arrows, Home and End (useTabs)
    │   │   ├── Comments.jsx      # comment thread of a record, public or work note (SOC-24)
    │   │   ├── PerimeterSelect.jsx # choice of the perimeter (creation, move), hidden with a single perimeter; core/usePerimeters.js
    │   │   ├── ServiceSelect.jsx # choice of the service in the catalogue (SLM-10); core/useServices.js (withServices for the configurations)
    │   │   ├── Markdown.jsx      # safe Markdown rendering (React elements, never raw HTML), KB-10
    │   │   └── LinkedItems.jsx   # linked items (every practice), added by reference
    │   └── pages/
    │       ├── Login.jsx         # brand panel (features: FEATURES), AD form
    │       ├── Console.jsx       # “My console”, action-oriented
    │       ├── Preferences.jsx   # email notification preferences (SOC-22); AccessTokensPage (access tokens, MCP-03)
    │       ├── SearchIndexAdmin.jsx # state and rebuild of the search index (Admin)
    │       ├── admin/            # Perimeters, PerimeterDetail, Users, Organisation, PlatformSettings, Health, AuditLog, Duplicates
    │       ├── settings/         # Categories
    │       ├── Reporting.jsx     # tabbed dashboard, period and service filters, exports
    │       └── reporting/        # one component per tab, charts.jsx (SVG charts), exportCsv.js
    └── modules/
        ├── registry.js           # workspaces, modules, sections, Assistance, creations — single source of the navigation
        ├── problem-management/
        │   ├── components/       # FiveWhys, Ishikawa, FtaTree
        │   └── pages/            # Problems (shared register), ProblemDetail (tabs), Actions
        ├── incident-management/          # config.jsx + pages Incidents, IncidentDetail
        ├── service-request-management/   # config.jsx + pages Requests, RequestDetail
        ├── change-enablement/            # config.jsx + pages Changes, ChangeDetail, ChangeSchedule, StandardChanges
        ├── service-configuration-management/ # config.jsx + pages ConfigurationItems, ConfigurationItemDetail, Inventory, Cartography, Staging, StagingAsset, DiscoverySettings; map/ (F19 mapping: layout.js in three tiers, CmdbMapPanel, CmdbFlow loaded separately with React Flow); components/Reconstruction
        ├── service-level-management/     # config.jsx + pages Services, ServiceDetail, Agreements, AgreementDetail
        ├── knowledge-management/         # config.jsx + pages Articles, ArticleDetail (Reading tab, article lifecycle)
        ├── continual-improvement/        # config.jsx + pages Improvements, ImprovementDetail
        ├── compliance-assessment/        # config.jsx + pages Assessments, AssessmentDetail, ReferentialSettings
        ├── regulatory-notifications/     # config.jsx + pages Declarations, DeclarationDetail
        └── project-management/           # config.jsx, rights.js, pages Projects, ProjectDetail;
                                          # components: Overview, Agile, BurndownChart, Registers, PartTable
```

### Modules described by configuration

Each module fits in a `config.jsx` read by the core's generic components
(`RecordList`, `RecordDetail`): API client (`api.js` › `records(path)`),
`basePath`, `linkType`, statuses with a tone (`tone`: `new`, `progress`, `wait`, `done`,
`bad`, `closed` — `.badge.t-*` classes) and `manager` mark of the reserved statuses, form
fields (`text`, `textarea`, `select`, `date`, `datetime`, `number`, `checkbox`, `person`),
register columns, badges and mentions of the header. A field can depend on the other
values and on the record (`when(form, record)`: the application portfolio is only shown
for an application, the hardware identification only for a device; on an incident,
the resolution only in the Resolved or Closed status, the on-hold reason only On hold, the reopening
reason only when reopening, the escalation reason only when changing owner), be
mandatory for some statuses only (`requiredIn`), carry help (`hint`, text or
function of the values); `type: 'heading'` is a block heading, without a value. A page only adds what is
specific to the practice:

- `tab = { label, render(record, reload) }`: the **practice's own tab** — Conflicts
  (change), Relations and impact (CI), Agreements (SLA) (service); a practice with
  several tabs passes a **list** `[{ label, render }]` (NIS 2 assessment:
  Questionnaire, Summary, Comparison; change: Conflicts, Impact);
- `children(record, reload)`: complement to the **Information** tab (e.g. “Open a
  linked problem” and the “Similar cases” box on an incident; “Similar cases” on a
  problem; services affected and verification on a CI);
- `RecordList` accepts an `intro` shown under the register's title (the knowledge's “Search
  first” block).
- `urgent(record, reload, ui)`: what is pressing, under the header and before the tabs (probable
  outage, timeline of a notification's legal steps); `aside(record, reload, ui)`: the
  **context column** of the Information tab (triage suggestions, same outage, underlying
  cause, similar cases; verification and discovery of a CI, lifecycle and versions of an
  article, F15, findings 56 and 71). In the header, the author and each `meta` item stay
  in one piece (`.meta-item`, finding 59). `ui` opens a step (`ui.step(status)`, if `ui.can(status)`)
  or a field (`ui.edit(key)`).

**Target record** (work stream F15, step 6), the only record of all the practices since the removal
of the old edit form:
- header: status, the practice's badges, “Created by”, then the practice's mentions (`meta(record)`), over the whole
  width and separated by a regular space; a pressing mention is written `{ text, tone: 'bad' }` and leaves the
  grey as a badge (an incident's response or resolution deadline passed, overdue request);
- tab opened in the address: `?tab=history` (the tab's name without accents or spaces, `tabSlug`); the default
  tab is not written, an unknown name goes back to it; a link can therefore lead to the history or the links of a record;
- action header: the allowed steps as **named buttons** (`stepLabel(from, to)`, otherwise the
  status's verb); each button opens a dialog that only asks for the step's fields —
  those that the target status makes mandatory (`requiredIn`) or makes appear (`when`), or
  those the practice chooses (`stepFields(to, record)`), with proposed values
  (`stepDefaults`) and a preview (`stepPreview`: the frozen content of a notification); the required
  fields left empty elsewhere block the step (“To complete first in the record”);
  `actions`: actions without a change of status (“Escalate…”); “⋯ More”: the Admin's forced
  transition (mandatory reason), change of perimeter, deletion;
  The **main button** (filled, first) is the first step forward: a step that the practice declares
  `stops` or `goes back` (`stepIntent(from, to)` of its configuration) stays outlined, and without a step forward no
  button is filled — “Retire”, “Suspend”, “Archive” or “Reopen” are never the most
  visible button (maintainer's decision of 2026-12-12, issue 591; a project in progress has no filled button)
- information **read-only in blocks** (`blocks: [{ title, fields }]`, otherwise the headings,
  otherwise one block), only the fields that apply; “Edit” opens one block at a time and
  only sends its fields, on the most recent record; leaving a modified block asks for a
  confirmation;
- `defaultTab`: the tab opened first, or a list by preference (Reading of an article,
  Questionnaire of an assessment, Board otherwise Backlog of a project).

`RecordDetail` shows the tabs in the order **Information → the practice's tab →
Links** (Links if `config.linkType`). An empty tab shows an explicit message; a
record opens on Information, except for a default tab. The Problem record moved onto the
core (F15, finding 53): Information · Root cause analysis · Corrective actions · Links ·
Comments · Attachments · History. The steps offered are the current status and its
allowed successors (`core/useTransitions.js`, graph served by the API, SOC-05); those reserved
for managers do not appear for the other roles. The API remains the sole judge.

Dependency rule: `modules/*` can import `core/*`; `core/*` imports no module,
except the registry `modules/registry.js` (read by `Layout`).

## Routes

| Route | Page | Place in the navigation (workspace › entry) |
|---|---|---|
| `/login` | `core/pages/Login` | — (public) |
| `/` | `core/pages/Console` | Steering › My console |
| `/reports` | `core/pages/Reporting` | Steering › Reporting |
| `/problems` | `modules/problem-management/pages/Problems` | Practices › Problems |
| `/problems/:id` | `modules/problem-management/pages/ProblemDetail` | Practices › Problems |
| `/actions` | `modules/problem-management/pages/Actions` | Practices › Problems |
| `/incidents`, `/incidents/:id` | `modules/incident-management/pages/*` | Practices › Incidents |
| `/requests`, `/requests/:id`, `/requests/catalog` | `modules/service-request-management/pages/*` (register, record, request catalogue) | Practices › Requests |
| `/changes`, `/changes/schedule`, `/changes/models`, `/changes/:id` | `modules/change-enablement/pages/*` (register, schedule, standard templates `StandardChanges`, record) | Practices › Changes |
| `/configuration`, `/configuration/:id` | `modules/service-configuration-management/pages/ConfigurationItems`, `ConfigurationItemDetail` | Practices › Configuration |
| `/configuration/inventory` | `modules/service-configuration-management/pages/Inventory` | Practices › Configuration › Inventory |
| `/configuration/resilience` (`?tab=tests`, `?tab=services`) | `modules/service-configuration-management/pages/Resilience` | Practices › Configuration › Resilience |
| `/configuration/map` (`?ci=&depth=`: map of a CI; otherwise `perimeter`, `environment`, `tier`, `type`, `criticality`, `service` filters) | `modules/service-configuration-management/pages/Cartography` | Practices › Configuration › Mapping |
| `/configuration/staging`, `/configuration/staging/:id` | `modules/service-configuration-management/pages/Staging`, `StagingAsset` | Practices › Configuration › Staging area (managers) |
| `/configuration/assisted` | `modules/service-configuration-management/pages/AssistedCmdb` | Practices › Configuration › Assisted CMDB (managers, feature turned on); also Assistance › Assisted CMDB |
| `/services`, `/services/:id`, `/agreements`, `/agreements/:id` | `modules/service-level-management/pages/*` | Practices › Service levels |
| `/knowledge`, `/knowledge/:id` | `modules/knowledge-management/pages/*` | Practices › Knowledge |
| `/improvements`, `/improvements/:id` | `modules/continual-improvement/pages/*` | Practices › Continual improvement |
| `/assessments`, `/assessments/:id` | `modules/compliance-assessment/pages/Assessments`, `AssessmentDetail` | Compliance › Assessments |
| `/regulatory-notifications`, `/regulatory-notifications/:id` | `modules/regulatory-notifications/pages/Declarations`, `DeclarationDetail` | Compliance › Notifications |
| `/projects`, `/projects/:id` | `modules/project-management/pages/Projects`, `ProjectDetail` | Projects › Projects › Register; `?mine=1`, `?status=Scoping`, `?status=In progress`: My projects, In scoping, In progress |
| `/projects/portfolio` (`?perimeter=`) | `modules/project-management/pages/Portfolio` | Projects › Projects › Portfolio |
| `/preferences` | `core/pages/Preferences` | Settings › My account › Preferences: email notifications (SOC-22); also the rail's account menu |
| `/preferences/tokens` | `core/pages/Preferences` (`AccessTokensPage`, with `AccessTokens`) | Settings › My account › Access tokens (MCP server turned on, MCP-03); also Assistance › MCP server |
| `/settings/categories` | `core/pages/settings/Categories` | Settings › Settings › Incident and problem categories (managers) |
| `/settings/naming` | `modules/service-configuration-management/pages/AssistedCmdb` (`NamingConventions`) | Settings › Settings › Naming convention (managers, assisted CMDB turned on) |
| `/settings/discovery` | `modules/service-configuration-management/pages/DiscoverySettings` | Settings › Settings › Network discovery (managers); `?tab=` tabs: jobs, credentials, ends of support, keys and certificates, vendors (OUI) |
| `/settings/nis2` | `modules/compliance-assessment/pages/ReferentialSettings` | Settings › Settings › NIS 2 framework (Admin) |
| `/admin/perimeters`, `/admin/perimeters/:id` | `core/pages/admin/Perimeters`, `PerimeterDetail` | Settings › Administration › Access › Perimeters (Admin) |
| `/admin/search` | `core/pages/SearchIndexAdmin` | Settings › Administration › Platform › Search index (Admin) |
| `/admin/users`, `/admin/organisation`, `/admin/platform`, `/admin/features`, `/admin/health`, `/admin/audit`, `/admin/duplicates` | `core/pages/admin/Users`, `Organisation`, `PlatformSettings`, `OptionalFeatures` (with `TriageSettings`: settings and measure of triage, TRI-10, TRI-13; `AssistedCmdbSettings`: of the assisted CMDB, CMA-10, CMA-12; `AssistedDraftingSettings`: assisted drafting settings, RED-13; one card per feature, anchored `#<key>`), `Health`, `AuditLog`, `Duplicates` | Settings › Administration › Users and roles, Organisation, Optional features, Mail and storage, Health, Audit log, Duplicate clean-up (Admin) |

All the routes except `/login` go through `Private` (token present) and are rendered in
`Layout`. The real rights are checked by the API.

The shared register (`RecordList`), the problems' one included since 2026-12-05 (F15,
finding 18), opens its creation form when the address carries `?new=1` and the
user can create (NAV-05). The form follows the address: it closes when the address no longer
asks for it (back to the register through the menu). While entering, it takes the place of the list and
its filters (maintainer's decision of 2026-12-12: 750 px high, it pushed the whole list
off the screen); “← Back to the register” closes it, brings the list back and removes the request from
the address, so that it comes back neither on reload nor on returning from a record.

**Shared register** (work stream F15, step 3):
- filters, search and page live in the address (`status`, `q`, `mine=1`, `page`, filter
  specific to the module, predefined view such as `major=1`): a view can be shared, returning from a
  record finds it again; changing a filter goes back to the first page;
- 25 lines per page with “1–25 of 214” and “‹ Previous”, “Next ›”, when the API
  paginates (`records(path).page`, total read from `X-Total-Count`); otherwise the whole list;
  Pagination is a shared component, `core/components/Pager.jsx` (range, “‹ Previous”, “Next ›”,
  nothing when everything fits on one page): registers, staging area and audit log use it.
- A register can name its search field and its button (`searchLabel`, `searchSubmit`): in
  Knowledge, “Search first” searches by meaning (field “Describe the symptom”, button “Find”)
  and the register's field is called “Filter the articles”. On a phone, the filter bar is a grid:
  the search and its button on one line, each filter on its own, under its label.
- Outside the registers, a filter bar uses the same class (`.registry-toolbar`) and the
  `core/components/FilterField.jsx` component: each field under a visible label, never a placeholder alone
  (users, audit log, inventory, mapping, history of a record).
- the register states its order under the filter bar (“Most recent first.”, or “Sorted by priority, ascending
  order.” with “Back to most recent”); the Reference and Status headers, and the column of a practice that
  carries `sort` (Priority, Deadline), are buttons: ascending, descending, then back to the default order;
  the sort lives in the address (`sort=priority`, `sort=-priority`), goes to the API and is announced through `aria-sort`;
- the reference and the title of each line are links; three skeleton lines and
  `aria-busy` while loading; labelled bar fields, bar as `role="search"`;
- the creation form goes into two columns when the practice helps with the entry: at the
  top of the column, what fills in the fields (`config.createExtras`: triage suggestions,
  same outage), then the similar cases, sometimes long; it says what is missing (“To fill in:
  Title, Impact.”) instead of a mute greyed-out button; `config.afterCreate(record, form)` is the
  practice's own follow-up (attaching the created incident to its parent, INC-16).

## Module registry

`frontend/src/modules/registry.js` is the **single source of the navigation**
([ADR-0027](../decisions/adr-0027-navigation-in-workspaces.md)). It exports:

- `SPACES` — the rail's workspaces, in order: **Steering**, **Practices**, **Projects**
  (`tone: 'projects'`), **Compliance** (`tone: 'compliance'`), **Assistance**
  (`tone: 'assist'`) and **Settings** (`bottom: true`, at the foot of the rail); each with a
  `label` and a `description` (the rail's flyout menu only);
- `PILOTAGE` — My console (`/`, `end: true`: it only covers `/`) and Reporting;
- `GROUPS` — the groups of modules: **Practices** (`id: 'practices'`), **Projects**
  (`id: 'projects'`) and **Compliance** (`id: 'compliance'`, obligations outside ITIL: NIS 2,
  regulatory notifications, tomorrow the imported frameworks);
- `MODULES` — the modules, in the order of the lifecycle for the practices: `id`, `label`,
  `description`, `status` (`active` | `soon`), `group` (key of `GROUPS`; absent,
  `'practices'`, read by `groupOf(module)`), `assisted` (key of the assisted feature that
  feeds the entry: “Assisted” badge) and, for an active module, `href` (entry point),
  `routes` (URL prefixes that activate it) and `pages` (sub-entries, always visible in
  the panel). A sub-entry: `{ href, label, short?, roles?, feature?, counter?, assisted? }`;
  `short` is the label shown in the panel (“Register”), `label` stays its accessible
  name; `counter` is the key of a queue counter (`staging`, `assistedCmdb`,
  NAV-04);
- `SECTIONS` — the sections of the Settings workspace: **My account** (`id: 'account'`, everyone:
  Preferences, Access tokens if the MCP server is turned on), **Settings**
  (`id: 'settings'`, `roles: ['Manager','Admin']`) and **Administration**
  (`id: 'administration'`, `roles: ['Admin']`, `tone: 'admin'`). An entry:
  `{ href, label, description, icon, roles?, feature?, group?, assisted? }`, where `icon` is a
  key of `SECTION_ICONS` **specific to the entry**: two entries of `PILOTAGE`, `MODULES` and
  `SECTIONS` never share an icon (checked by `Layout.rail.test.jsx`); `group`
  sorts the Administration entries under a subtitle (Access, Platform, Traceability and
  data);
- `ASSISTANCE` — the Assistance workspace: one section per assisted feature (`feature`),
  with its shortcuts to pages that exist elsewhere (NAV-07);
- `CREATIONS` — the creations of “+ New” and of the palette, towards `…?new=1` (NAV-05);
- `roles` (section, module, sub-entry, creation; optional): roles that see the entry;
  absent, everyone. `visibleFor(entry, role, features)` decides (an entry that carries `feature`
  also requires this optional feature to be turned on, OPT-04); the navigation
  hides the reserved entries (the API remains the sole judge of the rights). The whole navigation receives
  the **manager role** (`useManagesPerimeter`) and not the AD role: “Admin” for
  the Admin, “Manager” for the manager of at least one perimeter, “User” otherwise, the AD
  role as long as the list is not loaded (ADR-0014 D4, PER-03; checked by
  `Layout.perimeter.test.jsx`).

`frontend/src/core/navigation.js` derives from it what the rail, the panel, the drawer and
the palette show: `navTree(role, features)` (visible workspaces, with their blocks and their entries;
a workspace or a section without a visible entry does not appear), `activeIn(space, location)`
(the active entry and sub-entry), `homeSpace(tree, location)` (the workspace of the open
page), `destinations(tree)` (the palette's pages) and `creationsFor(role, features)`.
These functions are checked by `core/navigation.test.js`.

**Filtered sub-entry**: an `href` can carry a register filter
(`/problems?status=Known+error`); the page reads this filter from the URL and adapts its title.
The filter is encoded with `URLSearchParams` **on both sides** (registry and page): the space
becomes “+”, otherwise the URLs do not compare.

**Active entry** (only one per workspace): the full URL (path, filter and anchor), then the
path and the filter, then the path, then the longest prefix — the record `/problems/12`
activates the register, the record `/configuration/staging/3` activates “Staging area”, not the
register `/configuration`. An address with a filter or an anchor only applies to itself
(“Report an incident” is not active on an incident record). The entries are
`Link`s (and not `NavLink`s, which only compare the path); the active entry carries
`aria-current="page"`.

A `soon` module appears greyed out, not clickable, with the “Soon” badge.

### Adding a module

1. Create `src/modules/<practice>/`: a `config.jsx` (see § Modules described by
   configuration) and pages that pass this configuration to `RecordList` and
   `RecordDetail`; add the client in `api.js` and the type in `core/itemTypes.js`.
2. Declare its routes in `App.jsx`, under the practice's comment.
3. In `registry.js`, move the module to `status: 'active'` and fill in `href`, `routes`,
   `pages`. Nothing else to touch in the navigation.
4. On the backend side: [`architecture.md`](architecture.md#3-code-organisation-core-and-modules).
5. Update [`product.md`](product.md#map-of-the-itil-practices-and-status).

## Target navigation

> Instruction for designing the interface (Design agent included): the navigation
> **derives from the [functional reference](practices/readme.md)**. Each entry below
> refers to the rule that justifies it; a 🔜 entry appears in the menu **when its
> rule is implemented**, never before (no empty page). The registry
> `frontend/src/modules/registry.js` remains the single source of the menu
> ([ADR-0027](../decisions/adr-0027-navigation-in-workspaces.md)).

### Principles

- **Workspaces, not a list.** A 64 px **rail**, always visible, carries the workspaces:
  **Steering**, **Practices**, **Projects**, **Compliance**, **Assistance** (as soon as an
  assisted feature is turned on) and, at the foot, **Settings**. A 216 px **panel**
  shows the tree of the displayed workspace. The list therefore no longer goes beyond the screen, for any role.
- **Order of the service lifecycle** for the practices (incidents → requests →
  problems → changes → configuration → service levels → knowledge →
  continual improvement).
- Each practice opens on its **register**; the sub-entries are the practice's other **objects**
  (§ 3 of its document) and its **views** (schedule, impact). In the panel,
  they are **always visible**, as pills under their module.
- **Projects** = running the IT department's projects ([project management](practices/project-management.md)):
  a time-bound undertaking, not a service practice.
- **Compliance** = the **regulatory obligations** that do not belong to an ITIL practice
  (NIS 2 assessments, regulatory notifications, tomorrow the imported frameworks). A
  future regulatory module declares `group: 'compliance'` there in the registry.
- **Settings** brings together **My account** (everyone), the **Settings** section (how the practices work:
  catalogues, templates, periods, frameworks; can be delegated to the managers) and
  **Administration** (the platform itself: access and roles, security, health, traceability;
  Admin only). “Doing” and “setting” no longer sit side by side.
- **Assistance** brings together the shortcuts of the three assisted features (assisted triage,
  assisted CMDB, MCP server) towards pages that exist elsewhere: it is their showcase in
  the navigation, never an empty page. [Assisted drafting](assisted-drafting.md) (F17)
  has its section there (settings, Admin); its gestures live on the records: “Knowledge” box of a resolved
  incident, “Prepare the major incident review” on the problem, side-by-side review
  for the requester only ([§ 4](assisted-drafting.md#4-interface)).
- A **work queue** (drafts to publish, CIs to verify, staging area) is not
  configuration: it stays a sub-entry of its practice, possibly reserved by `roles`,
  and carries a **counter**.
- A section or a workspace only appears if it has **at least one visible entry** for the role
  (no empty section).
- What is **specific to a record** (history, comments, links, impact) is a
  **tab of its record**, not a menu entry.

### Navigation rules

| Rule | Statement | Status |
|---|---|---|
| NAV-01 | **Workspace rail**: brand (link to the console), “Go to”, “+ New”, then Steering, Practices, Projects, Compliance, Assistance; at the foot, Settings, the bell (SOC-21) and the account menu. A workspace without a visible entry for the role does not appear; the workspace of the open page carries the border with the brand gradient | ✅ |
| NAV-02 | **Contextual panel**: the tree of the displayed workspace, sub-entries always visible, only one active entry (`aria-current="page"`). The displayed workspace is that of the open page, or the one chosen in the rail as long as it contains the open page; a click on the displayed workspace, or “Collapse the panel”, leaves the rail alone (choice remembered in the browser, key `s-aloha-nav-rail`); the rail alone shows the entries of a workspace in a flyout menu, on hover or focus | ✅ |
| NAV-03 | **“Go to” palette** (Ctrl K, ⌘ K, or the rail's magnifier): menu pages visible for the role and the features, recent records, allowed creations; a reference (`INC-2026-0007`, any case) opens its record through `GET /api/links/resolve`, 404 outside one's perimeters (PER-08). Arrows, Enter, Escape; modal window (`role="dialog"`, `listbox` list) | ✅ |
| NAV-04 | **Queue counters**: staging assets to handle and open assisted CMDB proposals, next to their entry, through `GET /api/console/counters` (managed perimeters only), read again when changing page at most once a minute; nothing at zero, nothing for whoever manages no perimeter | ✅ |
| NAV-05 | **“+ New”**: common creations allowed to the role (incident, request, problem, change, CI, article, improvement, project; assessment for the managers), towards the register's form through the `?new=1` address; the “Assisted” badge marks the incident when triage is turned on | ✅ |
| NAV-06 | **Pinned and recent items** in the Steering workspace: “Pin the open page” (page or record, 8 at most); the last 5 records opened. Kept in the browser (`s-aloha-nav-pinned`, `s-aloha-nav-recent`), internal addresses only, without failure if the storage is blocked | ✅ |
| NAV-07 | **Assistance workspace**: one section per turned-on assisted feature, shortcuts to existing pages (Report an incident, Proposals to decide, Naming convention, My access tokens; for the Admin, the feature's card). It is never the home workspace of a page | ✅ |
| NAV-08 | **Account menu** (avatar at the foot of the rail): name and role, My preferences, light or dark theme, sign-out, source code (AGPLv3); Escape or a click elsewhere closes it. The “Source code” link also stays at the foot of the panel | ✅ |
| NAV-09 | **Mobile drawer** (< 1024 px): the workspaces as a row of buttons, the panel below, then the account; it closes when following a link. The top bar keeps the magnifier (palette), the bell and sign-out | ✅ |

### Steering

| Entry | Visible to | Rule | Status |
|---|---|---|---|
| My console (“Perimeter” filter as soon as one has several, PER-09) | Everyone | [core § 2](business-rules.md#2-consoles-per-role) | ✅ |
| Reporting: tabbed dashboard (summary, incidents, requests, problems, changes and projects, compliance, configuration and inventory; assisted features for the managers, with a feature turned on), period, service, CSV and PDF export | Everyone | [REP-01 to REP-70](reporting.md), [SOC-18, SOC-19](business-rules.md#7-reporting) | ✅ |
| Pinned and recent items | Everyone | NAV-06 | ✅ |
| Notifications: **bell** at the foot of the rail (top bar on mobile) with a counter, not a menu entry; `core/components/NotificationBell.jsx` | Everyone | [SOC-21](business-rules.md#8-notifications) | ✅ |

### Practices

| Practice | Sub-entry | Visible to | Rule | Status |
|---|---|---|---|---|
| [Incidents](practices/incident-management.md) | Incident register | Everyone | INC-01 | ✅ |
| | Predefined views of the register, in the panel: my incidents, not taken on, SLA at risk, major ones | Everyone | INC-06, INC-24, INC-12 | ✅ |
| [Requests](practices/service-request-management.md) | Request register | Everyone | REQ-01 | ✅ |
| | New request **from the catalogue** (choice of a template) | Everyone | REQ-20 | ✅ |
| | Request catalogue: cards of the offered templates with their conditions and “Request” (the request opens, the template chosen: a field of the record in the address prefills the form), search; “Manage the catalogue” (managers): table and form of the templates | Everyone; write Manager | REQ-20 | ✅ |
| [Problems](practices/problem-management.md) | Problem register: the shared register (filters and page in the address, lines as links, “Of which I am manager”); columns priority, category, manager, actions with “of which N overdue” | Everyone | PRB-01 | ✅ |
| | Corrective actions (cross-cutting follow-up): each action leads to the problem's record, actions tab, anchored on it (`#action-12`); delay written “overdue”; labelled status filter | Everyone | PRB-15 | ✅ |
| | Known errors: sub-entry `/problems?status=Known+error` | Everyone | PRB-11 | ✅ |
| [Changes](practices/change-enablement.md) | Change register | Everyone | CHG-01 | ✅ |
| | Change schedule: five navigable weeks (`?du=`), conflicts and **freeze periods** set on the weeks they cover, a non-emergency change in a freeze flagged; management of the freezes collapsed (managers) | Everyone | CHG-08, CHG-09, CHG-25 | ✅ |
| | Standard change templates: “Create a change” per offered template (report opened as Standard, the template chosen: `/changes?new=1&changeType=Standard&standardModelId=…`); a suspended template flagged at the top of the page, with “Review” for the managers | Everyone; write Manager | CHG-26, CHG-27 | ✅ |
| [Configuration](practices/service-configuration-management.md) | CI register (filter by type) | Everyone | CFG-01, CFG-07 | ✅ |
| | Inventory: application portfolio and hardware assets, CSV export, printing; summary tiles as toggle buttons that open the filtered list (applications to complete, assets, end of support passed, warranty expired); “Incomplete governance” written in the line, not only its colour | Everyone | CFG-39 | ✅ |
| | Staging area: tile filters (to handle, in conflict, unknown, reconciled, ignored, proposed relations), view filtered and paginated by the API (25 lines, address `?view=&page=`), lines as links, assisted CMDB proposal in the line, batch decisions (“Reconcile the safe matches”: matches at 100%; “Ignore the selection”, confirmed) with progress; record of an asset with “Next asset →” and the decision next to its evidence (reconcile with the proposed CI, create the prefilled CI, reconcile with another CI, ignore, restore), the discovered / CMDB comparison, and what discovery saw (banners, interfaces, services, listening ports, filterable software); Proposed relations view (“Hosts”, “Connects to”: accept once both assets are reconciled, or dismiss) | Manager, Admin | CFG-40 to CFG-42, CFG-49 to CFG-56 | ✅ |
| | CIs to verify: console lists (My work for the owner, Follow-ups for the manager) | Everyone (owners), Manager | CFG-15 | ✅ |
| | Inventory agents to follow up: console list (Follow-ups: silent for more than 30 days, or of a version older than the API), towards the “Inventory agents” tab | Manager | CFG-62 | ✅ |
| | Mapping (`/configuration/map`): map of the CMDB in three tiers, filters, search for an item, table view and CSV export; the map opens at a readable scale (floor 0.6: `OPENING` of `map/CmdbFlow.jsx`), even if partial, with “Show all” and “Readable view” in its corner; on a phone (640 px and below), the filters collapse under a “Filters (n)” button, n being the number of filters set (`.map-filters`, `.map-filters-toggle`); each brick carries the icon of its type (`ciIconFor` of `core/components/icons.jsx`: service, application, server, database, data, network, storage, workstation, software, “Other” otherwise), the type staying written; at 640 px and below, the table view opens first; map of a CI (“Show on the map”, “Relations and impact” tab); “Mapping” tab of a service's record; “Rebuild” tab of a CI's record (sheet, restore tests). React Flow, in a chunk loaded the first time a map is shown ([ADR-0031](../decisions/adr-0031-mapping-and-resilience.md)) | Everyone | [CAR-05 to CAR-11, CAR-15, CAR-17](mapping-and-resilience.md) | ✅ (2026-12-09; outage simulation, CAR-12, continuity gaps on a service's map, CAR-13, and a service's “Rebuild” tab, CAR-16 and CAR-18, the same day) |
| | Resilience (`/configuration/resilience`, `?tab=` tabs: critical components, `tests`, `services`): critical components, restore tests to redo, continuity of the services; tests to redo also in the console (My work for the owner, Follow-ups for the manager) | Everyone | [CAR-13, CAR-14, CAR-17, CAR-18](mapping-and-resilience.md) | ✅ (2026-12-09) |
| [Service levels](practices/service-level-management.md) | Service catalogue | Everyone | SLM-01 | ✅ |
| | Agreements (SLA) | Everyone | SLM-02 | ✅ |
| | SLA compliance (monthly table): dashboard, Compliance tab, “SLA compliance, per service”; availability on the SLA's record | Everyone | SLM-20, SLM-21 | ✅ |
| | SLA expiring: console list (Follow-ups, Active SLAs whose end of validity falls within 30 days) | Manager | SLM-24 | ✅ |
| [Knowledge](practices/knowledge-management.md) | Knowledge base, with the “Search first” block (hybrid search) at the top of the register | Everyone | KB-04, RAG-05 | ✅ |
| | Drafts to publish: “Decisions” block of the console (KB-21); record: **Reading** tab (Markdown, KB-10); “Article lifecycle” (submission, review, archiving requested, usage) and published versions in the context column | Manager, Admin (submission: everyone) | KB-21, KB-10, KB-17 | ✅ (console, record) / 🔜 (menu sub-entry) |
| [Continual improvement](practices/continual-improvement.md) | Improvement register | Everyone | CSI-01 | ✅ |

### Projects

Workspace open to **every role**, **turquoise** marker; modules declared `group: 'projects'`.

| Module | Sub-entry | Visible to | Rule | Status |
|---|---|---|---|---|
| [Projects](practices/project-management.md) (“Agile, V-model, PRINCE2”) | Project register | Everyone | PRJ-01 | ✅ |
| | Predefined views of the register, in the panel: my projects (`?mine=1`, those I run), in scoping, in progress (`?status=`) | Everyone | PRJ-01 | ✅ (2026-12-12) |
| | Portfolio (`/projects/portfolio`): projects in progress or suspended, average progress, out of tolerance, open and critical risks; progress table (out of tolerance first), projects by method, risk matrix; the components are those of reporting's “Changes & projects” tab | Everyone | PRJ-35 | ✅ (2026-12-11) |

Record of a project: **Information** (with the summary PRJ-30 to PRJ-33, and the choice of the
components for a hybrid project), then one tab per **active component** — Steps, Phases,
Milestones, Deliverables, Backlog, Sprints (and burndown), Board, Business case and tolerances,
Risks, Project issues — then **Links** and **History**. An inactive component has no
tab (PRJ-03). The end-of-step validation button only appears on the current
step (PRJ-21).

### Compliance

Workspace open to **every role**, **purple** marker; it only contains the modules
declared `group: 'compliance'` in the registry.

| Module | Sub-entry | Visible to | Rule | Status |
|---|---|---|---|---|
| [Assessments](practices/nis2-compliance.md) (shared register of the assessments) | Assessment register (“ReCyF assessments (ANSSI)”); record: Information · Questionnaire · Summary · Links | Everyone | NIS-02, NIS-04, NIS-10 | ✅ |
| [Regulatory notifications](practices/regulatory-notifications.md) (“Regulatory notifications” page, `/regulatory-notifications`) | Register (regime, incident, authority, next deadline in red if passed); record: content, submissions, deadlines and submitted content · Links · Comments · History | Everyone (decisions: Manager) | DRG-01 to DRG-13 | ✅ |

The “Regulatory notifications” box and the qualification stay on the **record of a cyber
incident** (INC-41): they are items of the incident, not menu entries. ✅
The managers' console takes them up in “Urgent” (incidents to qualify, deadlines
close or passed).

### Assistance

Workspace visible as soon as an assisted feature is turned on (OPT-04), **circled
turquoise** marker; one section per feature (NAV-07).

| Section | Entries | Visible to | Rule | Status |
|---|---|---|---|---|
| Assisted ticket triage | Report an incident (`/incidents?new=1`, suggestions while typing); Settings and measure (`/admin/features#assisted-ticket-triage`, Admin) | Everyone; Admin | [TRI-01 to TRI-14](assisted-ticket-triage.md) | ✅ |
| Assisted CMDB | Proposals to decide (`/configuration/assisted`, with a counter); Naming convention; Settings and measure (Admin) | Managers; Admin | [CMA-01 to CMA-12](assisted-cmdb.md#3-rules) | ✅ |
| Assisted drafting | Settings (`/admin/features#assisted-drafting`, Admin); drafts are requested from the records (resolved incident: “Knowledge” box; problem linked to a major incident: review), `core/components/AssistedDraft.jsx` | Admin; requester | [RED-02, RED-09, RED-13](assisted-drafting.md#3-rules) | ✅ |
| MCP server | My access tokens (`/preferences/tokens`); Tokens of every account (`/admin/features#mcp-server`, Admin) | Everyone; Admin | [MCP-03, MCP-09](mcp-server.md) | ✅ |

### My account

Section of the Settings workspace, open to **everyone**.

| Entry | Content | Rule | Status |
|---|---|---|---|
| Preferences (`/preferences`) | Email notifications: none, immediate, daily digest | [SOC-22](business-rules.md#8-notifications) | ✅ |
| Access tokens (`/preferences/tokens`), with the MCP server turned on; “Assisted” badge | Getting started in three steps (create, set up with a prefilled example, check through the last use), list, revoke; “Copy” with a confirmation. “My preferences” presents the assistant's access in a card | [MCP-03](mcp-server.md) | ✅ |

### Settings (section)

Section of the Settings workspace, reserved for the **managers** (manager role of a
perimeter, or Admin). One entry per configuration object, grouped by practice in
the order of the lifecycle; some objects are set from their practice (stated in the
table).

| Entry | Visible to | Rule | Status |
|---|---|---|---|
| Categories (incidents, problems) | Manager, Admin | [ADM-50 to ADM-53](administration.md) | ✅ |
| Request catalogue (templates): Requests menu, `/requests/catalog` | Manager, Admin | [REQ-20](practices/service-request-management.md) | ✅ |
| Standard change templates: Changes menu, `/changes/models` | Manager, Admin | [CHG-26](practices/change-enablement.md) | ✅ |
| Freeze periods: block of the change schedule, `/changes/schedule` | Manager, Admin | [CHG-25](practices/change-enablement.md) | ✅ |
| CI import (CSV): “Import CIs (CSV)” card of the CI register | Admin | [CFG-30](practices/service-configuration-management.md) | ✅ |
| Network discovery (`/settings/discovery`): scan jobs (IP sweep, SNMP, Active Directory, SSH, Proxmox VE, vCenter, WinRM; target, port, credential, frequency, window, start, last run; the manager only creates the IP sweep and the directory without a credential, and sees greyed out the type, the target, the port and the credential of a job that uses one, CFG-46), vault credentials (Admin: SNMP v2c communities, SNMP v3 users, SSH accounts by password or key, Proxmox tokens, vCenter and Windows accounts; secret never shown again), ends of support, host keys and certificates kept (acceptance: Admin), vendors by MAC prefix (OUI import: Admin) | Manager, Admin | [CFG-45 to CFG-57](practices/service-configuration-management.md) | ✅ |
| Service hours (calendars): opening and closing fields of the service's record | Manager, Admin | [SLM-14](practices/service-level-management.md) | ✅ |
| Naming convention (`/settings/naming`), with the assisted CMDB turned on; “Assisted” badge | Manager, Admin | [CMA-04](assisted-cmdb.md#3-rules) | ✅ |
| NIS 2 framework (`/settings/nis2`): version in force (shipped or imported), import of the requirements' text, import of the structure as CSV or XLSX (check, then save; refused lines listed), export, return to the shipped structure, level of each requirement | Admin | [NIS-20, NIS-21, NIS-26, NIS-27](practices/nis2-compliance.md#5-business-rules) | ✅ |

The **service catalogue** stays in the Service levels practice: it is an object of
the practice, viewed by everyone, not a setting.

The vault tab of “Network discovery” stays reserved for the Admin, like “NIS 2
framework”. The “Inventory agents” tab (managers and Admin, CFG-58 to CFG-62; the agent itself: [inventory agent](inventory-agent.md)) creates the enrolment
tokens there (shown only once), follows and revokes the agents, sets each perimeter's sending
frequency, without a new entry.

### Administration

Section of the Settings workspace, reserved for the **Admin**. Its entries are sorted under three
subtitles (registry's `group` field): **Access** (Users and roles, Perimeters),
**Platform** (Organisation, Optional features, Mail and storage, Search index,
Health), **Traceability and data** (Audit log, Duplicate clean-up).

| Entry | Content | Rule | Status |
|---|---|---|---|
| Users and roles (`/admin/users`) | Members of the AD role groups (directory), effective role per perimeter and its source, last sign-in; mapping AD groups → roles (read-only); “no access” assignments | [ADM-10 to ADM-13](administration.md) | ✅ |
| Organisation (`/admin/organisation`) | Identity card: name, short name, sign-in page message, support contact (email, phone, link), logos for a light and for a dark background uploaded and removed at once, preview of the panel's header and of the sign-in card in light and dark (fixed backgrounds, whatever the page's theme); each card only sends its fields. Time card: the organisation's time zone (IANA name, list with search; reason shown if it cannot be found), the organisation's time at opening, working calendar offered to new services (days, slot, public holidays), daily digest time; the saved time zone applies at once to the display (time zone, header, tab) | [ORG-01 to ORG-18](organisation.md) | ✅ |
| Optional features (`/admin/features`) | Assisted ticket triage, assisted CMDB, assisted drafting, MCP server: state (unavailable, turned off, turned on — the API says “Off”, the screen “Turned off”, the word of the other settings), dependencies, turn on or off with a confirmation; the checked container (message, version, triage index) collapsed under “Technical detail”, opened when the feature is unavailable; at the top, the state table, which carries its frame (no card around it); one card per feature, anchored `#<key>` (target of Assistance's “Settings and measure”), its setting boxes on one line (`fieldset.field` without a frame, `.check` labels); a navigation entry that carries `feature` only appears turned on (`core/features.js`, read at sign-in and when the console opens) | [OPT-01 to OPT-04](optional-features.md) | ✅ |
| Mail and storage (`/admin/platform`) | SMTP (server, encryption, account, sender, interface address, test email); S3 storage (address, bucket, keys, maximum size, test upload); secrets never shown again | [ADM-60 to ADM-63](administration.md) | ✅ |
| Health (`/admin/health`) | Database, directory, embeddings, vault, mail, storage, background jobs, deployed version; a container or an optional feature refers to Optional features, each of whose cards refers to Health | [ADM-20, ADM-21](administration.md) | ✅ |
| Audit log (`/admin/audit`) | Global log, filterable by author, practice, action, reference, period; pages of 100; CSV export | [ADM-30, ADM-31](administration.md) | ✅ |
| Duplicate clean-up (`/admin/duplicates`) | Probable pairs side by side; “Keep …” (confirmed merge, `DeleteDialog`), “Not a duplicate” | [ADM-40 to ADM-43](administration.md) | ✅ |
| Perimeters | Perimeters (creation, renaming, soft deletion, restoration, permanent deletion if nothing is attached), record with counters per practice and assignments of users or AD groups (Manager, User) | [PER-01 to PER-12](perimeters.md) | ✅ |
| Search index | State of the embeddings service and of the index per source, rebuild; amber notice if the service is unreachable | [RAG-08](search.md) | ✅ |

In the Settings workspace, an Admin sees My account, Settings and Administration; a
manager, My account and Settings; a User, My account.

### Shared tabs of the records

All the record pages share the same tab structure, in this order;
a tab without content stays visible with an explicit empty state.

**Accessible tabs** (finding 90 of the audit of 2026-11-30): every tab bar goes through
`core/components/Tabs.jsx` (record, reporting, categories, inventory, network discovery, views
of the staging area), following the ARIA “Tabs” pattern: named `tablist`, the chosen tab linked to its
panel (`aria-controls`, `tabpanel` named by its tab, `useTabs().panel(id)`), a single tab
in the tab order, left and right arrows looping, Home and End; the tab reached
is chosen at once. A tab bar never scrolls horizontally: wider than its space,
it wraps (`.tabs`), no tab is hidden and the focus ring stays whole. The
count of a record tab is separate from its label in the name read out (“Links 6”). A choice of period (measures over 30 or 90 days of the assisted
features) is not a tab: a group of toggle buttons (`aria-pressed`).

**What is pressing first, entry protected** (`RecordDetail`, work stream F15, step 1b):

- the Information tab shows, **above the form**, what is pressing (`urgent(record,
  reload)`): probable outage, assisted triage suggestions and regulatory notifications on the
  record of an incident; assisted CMDB proposals on that of a CI; legal deadlines and
  sections to complete on that of a notification. The rest (`children`) comes below;
- **the entry survives** the actions of the boxes, which reload the record: the form is only
  recreated when changing record; a modified field keeps the value entered, the others
  take that of the reloaded record. It stays mounted on the other tabs, hidden
  by the `hidden` attribute, which the base rule `[hidden] { display: none !important; }` of
  `styles.css` puts before the grid of the context column;
- as long as an entry is not saved, “Unsaved changes.” announces it, and
  leaving the record (application link, “Go to” palette, sign-out, closing or
  reloading the tab) asks for a confirmation (`core/unsavedGuard.js`).

**A lighter record** (work stream F15, step 1c):

- **next steps as buttons** above the status (“Move to: On hold, Resolved”),
  according to the transition graph and the statuses reserved for the manager: a button chooses
  the status (a second click undoes it), the step's fields appear, and “To fill in for
  “Resolved”: Resolution, Resolution code.” says what is missing; “Save” stays
  the action;
- only the fields that serve are shown (`when(form, record)`), their value goes back as
  it is;
- the **practice's rules** (`config.help`) are collapsed under the header;
- the Links, Comments and Attachments tabs **say what they contain** (count
  pill, read again when changing tab); nothing to count, no pill. A tab specific to
  the practice gives its count through the same pill (`count`, e.g. a problem's Corrective
  actions), never in its label;
- the address of a corrective action (`/problems/4#action-12`) opens the problem's record on
  the actions tab, the action brought on screen and under the focus.

| Tab | Content | Rule | Status |
|---|---|---|---|
| Information | Fields of § 3 read-only in blocks, “Edit” per block; transition actions (§ 4) as buttons named after the step (“Take”, “Authorise”…) in the header; context column | § 3 and § 4 of each practice | ✅ |
| Deletion (“⋯ More”) | “Delete…” (Admin; analysis or action of a problem: Manager); dialog `core/components/DeleteDialog.jsx` that recalls the reference and lists what goes with it, focus on “Cancel”, Escape to close | SOC-14 | ✅ |
| Proposals (Information) | Optional feature turned on only (OPT-04): shared box of the open proposals (`core/components/Proposals.jsx`), one line per field, accept (by modifying the record, `X-S-Aloha-Proposal` header), correct, reject; “Probable outage” banner of the incident record (`OutageBanner`, TRI-07) | OPT-15, TRI-07, TRI-09 | ✅ |
| Specific to the practice | Root cause analysis and Corrective actions (problem), Relations and impact (CI), Agreements (SLA) (service), Conflicts (change) | PRB-05, CFG-04, SLM-02, CHG-09 | ✅ |
| Links | Linked records, every practice; dedicated tab; a record of another perimeter is listed masked, without a link or removal (PER-08) | SOC-12, PER-08 | ✅ |
| Comments | Chronological thread, public or work note (marked, invisible to the requester); `core/components/Comments.jsx` | SOC-24 | ✅ |
| Attachments | List (name, size, author, date), download by link, upload bounded in size and types, removal by the author or a manager; warning if the storage is not turned on; `core/components/Attachments.jsx` | SOC-25 | ✅ |
| History | Audit log of the record (`core/components/History.jsx`); an Admin forces a transition outside the graph from “⋯ More”, mandatory reason, traced in the log | SOC-20, SOC-05 | ✅ |

A transition button only appears if the transition is **allowed** from the current
status (§ 4 table) and **authorised** for the role (§ 2); its conditions (reason, mandatory
field) are shown in a dialog before sending.

### Console

The upcoming blocks of each practice are listed in § 8 of its document, with their group
(Urgent, Decisions, Follow-ups, My work). The console keeps its groups and its order
([core § 2](business-rules.md#2-consoles-per-role)); a new block joins its group
without creating a new one.

## Design

Token-based visual language, in native CSS without Tailwind
([ADR-0005](../decisions/adr-0005-token-based-visual-language-in-native-css.md)), in its
**version 2**: dark by default, layered surfaces, new emblem
([ADR-0021](../decisions/adr-0021-visual-language-v2-dark-and-new-emblem.md)). Everything is
in `frontend/src/styles.css`.

**Accessibility of the shell** (design audit of 2026-12-11): every modal dialog — confirmation,
deletion, step dialog, change of perimeter, “Go to” palette, navigation drawer — keeps the
keyboard focus (`core/useFocusTrap.js`: Tab and Shift+Tab loop inside it). Two dialogs one on top of the other (the
palette opened during a step dialog, a confirmation over a dialog): only the top one holds the
focus, and Escape only closes it (`closesBox`); when it closes, the one below takes over. The browser tab
carries the title of the open page, read from its `h1` (or its `data-title`: “My console”), before the name
of the organisation (`setPageTitle`, `core/organisation.js`). A record's “⋯ More” menu closes with
Escape or a click elsewhere. The mobile bar's buttons are 44 × 44 px. When the system asks for
reduced motion (`prefers-reduced-motion`), animations and transitions are turned off.

**Settings and report pages** (design audit of 2026-12-11): a badge is reserved for what calls for an action
or attests a state — a value not filled in is written in grey; a tile that brings no filter opens its
tab without looking pressed; an empty list only shows a creation button, that of its empty state; a
long page with a single “Save” keeps it stuck at the bottom of the screen (`.sticky-save`) and its text areas
grow with their content; a secondary record reads as `.record-fields` and is entered under visible
labels (`form-grid`), like the practices' records. A file is chosen through `core/components/FileButton.jsx` (a button that
opens the hidden field: framework import, CI import, logos); a page with two settings cards has only one
“Save”, which only sends the modified card and says so (Organisation; the logos, applied on upload,
say so too); a deleted line is greyed out by the `is-removed` class, without opacity; the directory search
field (`DirectoryPicker`) always carries a name (`label`, when no `<label>` designates it); the help text
of a card fits in 70 characters per line (`.card-help`).

**Messages and confirmations** (work stream F15, step 5b): a feedback message goes through `Notice`
— an error in red, announced at once (`role="alert"`); a success, a warning
or a piece of information without interrupting the reading (`role="status"`). A role is shown by its screen name (`core/roles.js`:
Administrator, Manager, User), never by its technical value alone; the audit log names a field
as the record does (labels of the practices' configurations) and writes a technical date in the organisation's time. A register's subtitle says what is done there (“Report an outage, follow its resolution and its SLA.”), without reciting the framework, and its title is the label of its menu entry (“CI register”, “Agreements (SLA)”; `modules/titres.test.jsx`). No emoji stands in for an icon: a person, a group, a wait, a freeze are drawn with the set of `icons.jsx` (`AssigneeIcon`, `IconClock`, `IconFreeze`, `IconBox`, `.inline-icon` class within the text), the group also being said to screen readers. A notice written without a tone (`.notice` alone) takes that of a piece of
information: there is no bare frame any more; an incident's “Probable outage” banner has the alert tone (`bad`, red,
as long as the parent incident is not major; `warn` afterwards) and its statuses go through `StatusBadge`. A
deletion or a removal in a row of actions is outlined in red (`btn ghost danger`), never in the blue of an
ordinary action. A content list (without a class, or `.small`) keeps a 20 px indent. A number is written in the British way by
`numberFr` (`core/fields.js`: comma as the thousands separator, decimal point), including the `number` fields of a record; an unticked
box repeats its question (“Major incident: no”). An empty list gives way to the shared empty state,
`core/components/EmptyState.jsx`: a title that says what is missing, an explanation, the action that gets out of it (`plain`
in a card or a tab already framed). An empty register shows its title (`empty` of the configuration, or
`{ title, text }`; otherwise, “No record”) and the creation button if the role allows it — the bar then shows neither a second one nor
the order; a filter without a result says “Nothing matches these filters”, with “Clear the filters”. The empty request
catalogue leads the manager to “Manage the catalogue” and everyone to a free request. A field of a tool row carries its
label above it (`inline-field`), never a mere example; an example starts with “E.g.:”. An action to confirm goes through
`confirmAction({ title, body, confirmLabel, danger })`, never through `window.confirm`: the title
names the action, the focus goes on “Cancel” and does not leave the dialog, Escape closes; red border for a destructive
action, blue otherwise. A deletion that takes other items with it keeps `DeleteDialog`.

### Tokens

Defined on `:root` (light theme) and redefined on `.dark` (dark theme, **by default**).
**Every colour goes through a token** defined in both themes.

| Family | Tokens |
|---|---|
| Backgrounds (layers 0 to 3) | `--bg-app`, `--bg-surface`, `--bg-surface-raised`, `--bg-surface-hover`, `--bg-overlay`; `--bg-nav` (side bar, dark in both themes) |
| Texts | `--text-primary`, `--text-secondary`, `--text-tertiary`, `--text-disabled`, `--text-on-nav` |
| Borders and focus | `--border-subtle`, `--border-default`, `--border-strong` (field borders, ≥ 3:1), `--focus-ring` |
| Accents | `--accent-{blue,teal,emerald,red,amber,violet}` and their `-soft` variant; `--on-accent` (text on an accent fill) |
| Charts | `--chart-series`, `--chart-reference`, `--chart-1` to `--chart-3` |
| Shadows | `--shadow-sm`, `--shadow-md`, `--shadow-lg`, `--glow-focus` |
| Corners | `--radius-xs` 3 · `--radius-sm` 6 · `--radius-md` 10 · `--radius-lg` 14 px |
| Brand (independent of the theme) | `--brand-navy`, `--brand-navy-deep`, `--brand-blue`, `--brand-teal`, `--brand-gradient`, `--brand-line`, `--focus-line`; `--mark-from`, `--mark-to` (the emblem's stroke) |
| Typography | `--font-display` (Geologica), `--font-sans` (IBM Plex Sans), `--font-mono` (IBM Plex Mono) |

Contrasts checked: every text at **4.5:1** at least on every surface, in both
themes; each accent at 4.5:1 on its `-soft` variant.

**Historical aliases** — `--ink`, `--muted`, `--line`, `--blue`, `--blue-soft`, `--ok`,
`--warn`, `--danger` are removed on 2026-12-12: their uses carry the token itself
(`--text-secondary`, `--border-default`, `--accent-red`…), and the consistency test refuses their return.
An inline text size goes through a token (`fontSize: 'var(--fs-sm)'`), never through a number of pixels;
the number of inline styles is capped, in total and per file (`INLINE_TOTAL`, `INLINE_PER_FILE` of
`core/coherence.f15.test.js`), and this cap goes down at each clean-up pass: a new style goes
through a class. The utilities that replace the most common inline styles are at the end of
`styles.css`, where they win as those styles did: `.secondary` (secondary text, distinct from
`.muted`, tertiary), `.push-right`, `.gap-above`, `.gap-below` (16 px), `.card-hint` (help under a card heading),
`.gap-below-sm` (8 px), `.gap-above-sm` (8 px), `.gap-above-md` and `.gap-below-md` (12 px), `.gap-below-lg` (20 px), `.align-end`, `.page-back` (back link above a title), `.tab-intro` (introduction of a settings
tab), `.para-gap` (paragraph followed by another), `.flush` (without a margin), `.field-date`, `.field-grow`,
`.text-danger`, `.heading-tight` and `.heading-spaced` (bare h3 heading), `label.inline-check` (checkbox and its
label on one line), `.auto-width` (checkbox of a “Choose” column), `.text-xs`,
`.form-heading.flush-top` (form heading at the top of a block), `label.inline-check.regular` (checkbox label
in normal weight), `.delta.is-up` and `.delta.is-down` (change in a score), `.badge.trailing` (badge that follows a text in a cell); `Notice` accepts `className` for its margins; a value specific to a screen goes
through a component class (record of a problem, network discovery, record of a CI, NIS 2 framework, questionnaire
and summary of an assessment, records of an article, an agreement, a perimeter, an incident and a request,
request catalogue, overview of a project, platform settings, assisted CMDB, map panel, language
model, “Search first”, staging asset, record of a change, tables of a project, assisted triage, comparison
of assessments, standard change templates, links and comments of a record, administration pages and preferences, detail of a service, staging area, CI import, resilience, inventory, rebuild, root cause analyses, change schedule, follow-up of an improvement, common components of records and registers, emblem, board and burndown of an agile project), never through an
inline style; only a computed value stays there (indent of a CI according to its distance in the impact view, length of a bar,
position of a chart tooltip, size of a logo or of a band of the map), and the consistency test refuses an
inline style made only of literals. Removing a style never removes another attribute: roles, labels and identifiers are compared before and
after. Each pass is
checked by screenshots before and after on a test stack, identical to the pixel. `--navy` was removed on
2026-12-05: card headings go through `.card-title` (`.tight` under a
heading followed by an explanation) and `.subsection-title` (finding 91).

**Consistency** (findings 87 and 93, guarded by `core/coherence.f15.test.js`): a status
is shown through `StatusBadge` (tone of the module, or that of the shared statuses when the page
does not have its configuration), never through a class taken from the label or as bare text; a date
through the functions of `core/fields.js`, never through an inline `toLocaleDateString`. They carry
the organisation's time ([ORG-11 to ORG-14](organisation.md), ADR-0029), whose time zone is read
at load time by `core/organisation.js`: an **instant** (creation, resolution, log)
is shown in this time zone (`dateFr`, `dateTimeFr`, `timeFr`, `dayMonthFr`, `shortDateFr`,
`longDateFr`, `weekdayFr`), followed by the offset (“09:12 UTC+1”) when the workstation's differs;
a **calendar date** (deadline, review date, validity dates) is never
converted (`calendarFr`, `calendarShortFr`, `calendarDayMonthFr`, `calendarLongFr`; `dueDateFr`
for the deadline of a request, day entered or computed instant); “today” is the organisation's
day (`todayIso`, `dayOf`, `shiftDay`, `startOfDay`); a “date and time” field is
read and entered in its time (`toZonedInput`, `fromZonedInput`, and `zoneLabel` next to the
field). The same test refuses outside `core/fields.js` the day in UTC
(`new Date().toISOString().slice(0, 10)`) and the workstation's time (`getHours()`, `getDate()`…).
The CSV export (`core/pages/reporting/exportCsv.js`) takes up these functions, without an offset:
the header of a column of times names the time zone (`zoned`). The functions keep their historical
names ending in `Fr`; in the English edition they format in `en-GB`.

### Typography

- **Fonts served by the application** (`src/assets/fonts`, OFL licences attached):
  Geologica (variable) for the titles, key figures and the brand name, in weight 500;
  IBM Plex Sans for the text; IBM Plex Mono for the references (`.row-ref`, `.mono`).
  No call to an external service: an installation without Internet keeps its typography.
- Scale as tokens on `:root`: `--fs-2xs` 11.5 · `--fs-xs` 12 · `--fs-sm` 13 ·
  `--fs-base` 15 · `--fs-md` 16 · `--fs-lg` 20 · `--fs-xl` 28 · `--fs-2xl` 32 px;
  `html` at 16 px (`--fs-md`). **Every new font size goes through these tokens**, without a hard-coded
  px value: the consistency test refuses a `font-size` in px in the stylesheets (apart from the declaration
  of the tokens) as in inline styles.
- Common sizes: cells, fields, buttons, tabs and menu 15 (`--fs-base`), labels 13, badges,
  overlines and column headers 11.5, chart graduations 11.5, page title 32 (28 on mobile),
  figures of tiles and indicators 32, subtitle 16 in `--text-secondary`; brand name 20 in the
  menu, 28 on the sign-in page.

### Emblem

- `BrandMark` (`core/components/icons.jsx`): a hexagonal “S” drawn in a single stroke inside a
  thin-lined hexagon, and a diamond at the start of the stroke — the “first point” of *Aloha*.
  Stroke in a `--mark-from` → `--mark-to` gradient (the brand's blue → turquoise); on the
  sign-in card in the light theme, dark inks (`#1463d6` → `#00745c`).
- Rendered in the side bar (32 px), the mobile bar and the sign-in page, without a background
  tile; each instance has its own gradient identifier (`useId`).
- **Co-branding** ([ORG-02 to ORG-06](organisation.md), ADR-0029): an organisation logo that is set
  takes the place of the emblem in the rail, the drawer and the mobile bar (version for a dark
  background, otherwise the light one); its name goes to the top of the panel, “S-Aloha” below, and into
  the tab's title (“Papeete · S-Aloha”). Without settings, nothing changes.
- Favicon (`public/favicon.svg`): the emblem on a rounded navy tile.

### Principles

- **Softened corners** through the `--radius-*` tokens: badges and chips 3 px, buttons, fields and
  navigation links 6 px, cards, tables and tiles 10 px, modal windows 14 px.
- **Skeleton loading** (finding 89 of the audit of 2026-11-30): a page, a record or
  an area waiting for its data shows `core/components/Loading.jsx` (`.skeleton` lines of
  various widths, a title for a whole page with `page`), announced by `role="status"`,
  `aria-busy` and “Loading…” for screen readers only; never “Loading…” as
  plain text. The shared register and the staging area keep their table lines as
  skeletons.
- **Side bar** ([ADR-0027](../decisions/adr-0027-navigation-in-workspaces.md)) on
  `--bg-nav`, always dark: a 64 px **rail** and a 216 px **panel** (280 px in
  all). The rail carries the brand, the palette's magnifier, “+”, the workspaces (20 px
  icons in 44 × 40 px buttons), then at the foot Settings, the bell and the avatar of the
  account menu. The panel carries the brand as text (“S-Aloha”, “IT service
  management”), the workspace's title and “Collapse the panel”, the workspace's list, then the
  *Source code* link (AGPLv3). Only the list scrolls.
- **Compact entries** (34 px): 18 px icon and label; the register's description
  goes into a tooltip. The active link carries a 16% blue background and a border with the brand's
  gradient; the workspace of the open page carries the same border in the rail.
- **Sub-entries as pills** (`.nav-chip`, 12.5 px) under their module, always visible;
  the active pill has a blue background and a blue underline.
- **Counter** (`.nav-count`): bold figure on a 22% blue background, to the right of the entry;
  **“Assisted” badge** (`.nav-pill`): circled turquoise capitals, on the entry that a
  turned-on assisted feature feeds.
- **Rail alone** (desktop): panel collapsed, choice remembered (`localStorage`, key
  `s-aloha-nav-rail`; comfort only). On hover or focus of a workspace, a **flyout
  menu** (fixed position, never clipped) gives its name, its description and its entries. The
  “+ New” and account menus open in the same way to the right of the rail (`.popover`).
- **Palette** (`.palette`): window of 600 px at most, in the upper third of the screen, on an
  `--bg-overlay` veil; options grouped (Record, Recent, Go to, Create) under a diamond.
- **Section markers**: a **diamond** before the title (the emblem's first point) —
  blue for Steering, the practices and My account, **turquoise** for Projects
  (`.nav-section.projects`), **purple** for Compliance (`.nav-section.compliance`),
  **circled turquoise** for the Assistance sections (`.nav-section.assist`), **hollow**
  for the Settings section (`.nav-section.settings`: “setting” is not “doing”), **amber** for
  Administration (`.nav-section.admin`). Section titles at 60% opacity, above
  4.5:1 on `--bg-nav`. The same diamond, in the list's tone, precedes the title of the console's
  lists.
- **The brand's gradient** is reserved for the emblem, the active link's border and the
  active tab's underline (`--focus-line`): it dresses neither buttons nor backgrounds.
- **Canvas** (`.bg-canvas`): fine 24 px grid and blue glow in a corner, to avoid a
  flat background on sparse pages.
- Status, priority and RACI role **badges**, in sentence case; clickable tables.
- **Accessibility**: `:focus-visible` as a 2 px `--focus-ring` ring, offset by 2 px;
  `aria-label` on icon buttons, which say what they remove (“Remove the link to
  PRB-2026-0012”). **Each label designates its control**: `htmlFor` and an identifier taken
  from `useId` (never a fixed identifier, which two instances would duplicate; in a loop,
  the index is added to the identifier); a mandatory field carries `aria-required`, its help is
  linked through `aria-describedby` (`RecordForm`). The title of a group of controls is written
  `<span className="field-label">`, the same look as a label. A file is chosen through a
  real button that opens the hidden file field (`Attachments`, vendors import), never
  through a `<label>` dressed as a button. `Accessibilite.test.jsx` refuses any orphan label
  (`<label>Text</label>` without a designated control) in the code.
- **Printing** (`@media print`, `core/printTheme.js`): the shell, bounded to the window on
  screen (`.shell` at 100vh, `.main` that scrolls), unfolds entirely — otherwise a single
  screen height is printed; printing **always in the light theme** (`dark` class removed
  at `beforeprint`, given back at `afterprint`); content colours kept
  (`print-color-adjust: exact`) so that bars, pills and badges stay on paper.
- **Error guard** (`core/components/ErrorBoundary.jsx`): an exception at rendering shows
  “This page could not be displayed” (reload, back to the console, technical detail
  collapsed) instead of a blank page. A guard surrounds the open page in `Layout` — the
  navigation stays usable, and changing page resets it (`key` = path); a root
  guard (`main.jsx`) covers the shell itself.
- **Never a component declared in the rendering of another**: React recreates it at each
  render and the entry loses the focus (defect M1 of the fault tree). A sub-component
  is declared at module level (e.g. `FtaNode` in `FtaTree.jsx`).

### Console

`core/pages/Console.jsx`, fed by `GET /api/console` (content per role:
[business rules § 2](business-rules.md#2-consoles-per-role)).

- Header: today's date (computed at display) and role, “Hello, <first name>”, a sentence
  specific to the role.
- Summary tiles (`.c-tile`): Urgent, Decisions, Follow-ups, My work; they count
  the **totals**; a tile leads to its group and writes it into the address (`/#decisions`): on
  returning from a record, the console reopens on this group; a tile at zero fades and becomes a
  plain summary (`div`, figure in `--text-tertiary`, ≥ 4.5:1), not a disabled link in the tab
  order, since its group is not shown (finding C4); Urgent's caption follows the role:
  “My delays and SLA at risk” for the User (finding C13). The staging
  area counts its **assets** to handle (to reconcile or in conflict), like the menu's counter
  (NAV-04), and not its views.
- Groups in the order of handling: Urgent, Decisions, Follow-ups, My work, To follow up.
  “To follow up” has no tile: when it is not empty, a “To follow up (n)” link under the
  tiles (`.c-also`) leads to it. A line's title, cut by the width, stays whole in a tooltip.
- Compact `.c-list` lists (reference, title, metadata, chevron); tone of the list through the
  `tone-red`, `tone-blue`, `tone-amber`, `tone-emerald`, `tone-neutral` classes. The page asks for
  **five lines per list** (`GET /api/console?limit=5`); a list's header gives its
  total, and “See the N” reloads the whole console (work stream F15, step 2b).
- Assisted triage's **probable outages** in Urgent and **Assisted CMDB: proposals to
  decide** (per task) in Decisions, with the “Assisted” badge (`.c-pill`), with the
  features turned on.
- **Follow-ups** as a table (`.c-table`): one line per reason (number, the oldest);
  “See the N” unfolds the reason's list under the table. Personal follow-ups
  join My work under the heading “To chase myself”, in the group's tone.
- No banner and no emoji; empty state “All up to date”, with the starting gestures:
  report an incident (“Assisted” badge if triage is turned on), make a request from the
  catalogue, search for a solution, and the MCP server if it is turned on.

### Sign-in page

- The brand panel (left) does not list the modules. From
  top to bottom: brand, “IT service management for the IT department”, title “Steer the IT service, from
  incident to improvement.”, the Malagasy maxim and its
  translation, explanation of the name, then “What you do there”: four feature
  blocks (`FEATURES` constant of `Login.jsx`): first the three assisted
  features, which the Admin turns on (assisted ticket triage, assisted CMDB, MCP server;
  [optional features](optional-features.md)), then the console per role.
  No more than four: beyond, the page scrolls at 1024×768.
- Message and blocks form a single vertically centred whole: no scrolling from
  1024×768 to 1920×1080; contrast ≥ 8:1 for all the panel's texts.
- **A feature block corresponds to a real feature**: update it
  when a feature changes (e.g. “SLA targets” as long as SLA achievement is not
  measured, work stream F1).
- **Organisation** ([ORG-03 to ORG-06](organisation.md)): set by the Admin, it is shown at the
  top of the sign-in card (logo of the active theme, name, “with S-Aloha”, message as plain
  text), and its support contact under the button; the brand panel and its four blocks
  do not change, the “Source code · AGPLv3” link stays (ORG-04).

### Light / dark theme

- The theme is a `dark` class on `<html>`.
- It is set **before the first render** by a script at the top of `index.html`: **dark by
  default**, unless the user has chosen the light mode (`localStorage`, key
  `s-aloha-theme`) — [ADR-0021](../decisions/adr-0021-visual-language-v2-dark-and-new-emblem.md).
  Decided in React, it would make the screen flash at load time.
- `ThemeToggle` only switches the class and saves the choice; if the storage is
  unavailable (private browsing), the theme stays in memory for the session.

### Responsive

| Width | Behaviour |
|---|---|
| ≥ 1024 px | fixed rail and panel (collapsible panel); sign-in page with the brand panel |
| < 1024 px | side bar replaced by a top bar (menu, magnifier, bell, sign-out) and a **drawer**: workspaces as buttons, panel below (NAV-09); compact sign-in |
| ≤ 640 px | grids on one column; **one card per line** for the tables that carry the `cards` class (the eleven registers, the corrective actions, the assisted CMDB proposals), the other tables scroll horizontally; a record's “More” menu opens over the width of the action bar |

The page itself never scrolls sideways: a frame that scrolls horizontally (`.table-wrap`, `.table-scroll`,
`.c-table`, and the table itself at 640 px and below) is `position: relative`, to frame its positioned
elements too (the `.sr-only` of a column header); an `auto-fit` grid bounds its column with
`min(<width>, 100%)`. Checked on 2026-12-11 on 51 pages and forms, at 390 px and at 820 px wide.

**Folded columns** (maintainer's decision of 2026-12-12, issue 591): a column declared `fold` in a
register's configuration is secondary. When the table's frame is 860 px or less (a 1,024 px window with the
panel open: 664 px), it leaves the columns and is read under the line's title, as a grey line: nothing is
hidden, and the status stays on screen. What says the urgency stays in columns (priority, SLA, deadline, review);
what says who and what folds (service, assignee, category, owner, method…). The measure is that of the frame
(container query), not of the window: with the panel collapsed, the columns come back. Under 640 px, the card per line
takes up each value in its place.

**Card per line** (design audit of 2026-12-11, maintainer's decision): under 640 px, a `table.cards` table
shows each line as a card instead of scrolling sideways. `data-label="<column>"` on a cell writes the column's
name above its value; `data-cell` places it: `ref` and `status` on the first line of the card, `title`,
`wide` and `actions` over the whole width, the other cells two by two. The table's header stays in the page for
screen readers. A new register or decision queue table adopts this pattern; the buttons of a line
go into the `actions` cell.

**Shared table** (`core/components/DataTable.jsx`, finding A22 of the same audit): a list is written through its columns
(`{ h, v, cell?, label?, hidden? }`) and its lines, no longer through a hand-written `<table>`. The component writes the column
headers (`scope="col"`), an actions header reserved for screen readers (`hidden`), “—” for an empty value,
the sentence of an empty list (`empty`), the frame that scrolls horizontally and the card per line under 640 px (the first
column is the card's title if none is). It also carries loading (`busy`: `aria-busy` and waiting
lines), the cell that names the line (`rowHeader`) and its own frame (`wrap="c-table"`). In the card, the
title opens the card, or comes under the reference and the status when the line carries them. First batch migrated on 2026-12-11: the reporting tables,
the records' Links and History tabs, the inventory, resilience, the standard change templates, the
perimeters, the users, health, the audit log, the search index, the access tokens; second batch
the same day: the measures of the assisted features, the state of the optional features, the change
schedule, the gaps of an assessment, the components of a project, the rebuild plan of a service, the
monthly compliance of an agreement, the notifications of an incident; third batch on 2026-12-12: the CMDB map as a
table, the request catalogue, the tasks of a request, the agreements of a service, the restore tests of a
CI, the assignments of a perimeter; then the shared register (the eleven registers) and the console's follow-ups.
Last batch the same day: the corrective
actions, the staging area (assets and proposed relations), the assisted CMDB (analyses and proposals), network
discovery (jobs, credentials, ends of support, keys and certificates, tokens and agents), the NIS 2
settings, the language model calls, the comparison of requirements, the record of a staging asset, the data of a
chart and two lists without a visible header (`headless`); a “select all” box goes through `head`. Still
written by hand, because each line there is a component edited in place: the questionnaire of an
assessment, the scores of a comparison, the categories. The comparison of two assessments
first shows only the scores that moved (“Gaps only”, ticked by default; the number of hidden lines
is stated, with “Show all”) and an objective unfolds its themes; the summary puts “By pillar” above
“By security objective”, each on two columns of bars (`.bars-2`). A new table
goes through it; the tables with their own structure (questionnaire, comparison of assessments, schedule,
lines edited in place) stay hand-written as long as they are not taken up.

## Session in the browser

- The **token** is never accessible to the frontend: the API sets it in an `HttpOnly` cookie
  (S5, [ADR-0018](../decisions/adr-0018-token-in-httponly-cookie-and-csp.md)). The browser only
  keeps the **displayed profile** (`user`, not secret) in `sessionStorage`; a new tab
  or a reload finds the session again through `GET /api/auth/me` (`Private` in `App.jsx`).
- Each request (`api.js`) carries the `X-S-Aloha: 1` header, required by the API on any
  modification (CSRF protection).
- Sign-out: `POST /api/auth/logout` (cookie cleared), then profile forgotten.
- A **403** or **404** response without a message from the API is said in plain words: “Restricted access: your
  role does not allow you to open this page or take this action.”, “Not found: this record
  or page does not exist, or no longer exists.”; a message from the API takes precedence. The page of a
  turned-off optional feature (assisted CMDB, naming convention) goes through
  `FeatureGate`: it says that the feature is not turned on, and to the Admin where to turn it on,
  without calling the API (OPT-04).
- A **401** response from the API (session expired) forgets the profile and sends to `/login?next=…`;
  so does a protected page opened without a session (`Private`). After sign-in, the requested page
  opens (`safeNext`: an internal path only, never another origin or `/login`;
  otherwise the console). A failed sign-in is announced (`role="alert"`).
- The CSP of `nginx.conf` allows the inline theme script of `index.html` through its SHA-256
  hash: modifying this script requires updating the hash (`src/security/csp.test.js`
  checks it).
- Security implications: [`security.md`](security.md).
