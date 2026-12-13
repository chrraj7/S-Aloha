// Registry of the ITIL practices, the compliance modules, the settings and the
// shortcuts of the assisted features — single source of the navigation
// (ADR-0027): a rail of spaces (Steering, Practices, Projects, Compliance,
// Assistance, Settings) and a panel that shows the tree of the chosen space.
// A module moves from `soon` to `active` on the day its interface exists: nothing
// else to touch on the navigation side. Map and state:
// docs/reference/product.md; NAV rules: docs/reference/frontend.md.

const MANAGERS = ['Manager', 'Admin']

/**
 * Spaces of the rail, in order. A space appears only if it has at least one
 * visible entry (NAV-01). `tone`: colour cue of its title.
 * - Practices, Projects, Compliance: the modules that declare this `group`;
 * - Assistance: shortcuts of the enabled assisted features, to
 *   pages that live elsewhere; it is never the "home" space
 *   of a page (NAV-07);
 * - Settings: My account, Settings, Administration, at the foot of the rail.
 */
export const SPACES = [
  { id: 'pilotage', label: 'Steering', description: 'Console, reporting, pinned and recent' },
  { id: 'practices', label: 'Practices', description: 'The service management practices' },
  { id: 'projects', label: 'Projects', description: 'IT department projects', tone: 'projects' },
  { id: 'compliance', label: 'Compliance', description: 'Assessments and regulatory notifications', tone: 'compliance' },
  { id: 'assistance', label: 'Assistance', description: 'Assisted triage, Assisted CMDB, assisted drafting, MCP server', tone: 'assist' },
  { id: 'settings', label: 'Settings', description: 'My account, settings, administration', bottom: true },
]

/** Steering: cross-cutting to all practices. */
export const PILOTAGE = [
  { href: '/', label: 'My console', description: 'What needs your attention', icon: 'console', end: true },
  { href: '/reports', label: 'Reporting', description: 'Process indicators', icon: 'report' },
]

/** Module groups (Practices, Projects, Compliance spaces). */
export const GROUPS = [
  { id: 'practices', label: 'Practices' },
  { id: 'projects', label: 'Projects', tone: 'projects' },
  { id: 'compliance', label: 'Compliance', tone: 'compliance' },
]

/**
 * Modules, in the order of the service lifecycle for the practices.
 * - `group`  : space (GROUPS); absent, "practices";
 * - `href`   : entry point of the module;
 * - `routes` : URL prefixes that belong to the module (active state);
 * - `pages`  : sub-entries, always visible in the panel; an `href`
 *              can carry a filter (`/problems?status=…`); `short`: short
 *              label in the panel; `counter`: key of a queue counter (NAV-04);
 * - `roles`  : (module or sub-entry) roles that see the entry — absent, all;
 *              manager role on a perimeter (ADR-0014 D4), not the AD role;
 * - `feature`: key of an optional feature; the entry appears
 *              only when it is enabled (OPT-04).
 *
 * An entry appears only when its rule is implemented: no empty
 * page (docs/reference/frontend.md § Target navigation).
 */
export const MODULES = [
  {
    id: 'incident', label: 'Incidents', description: 'Restore the service as fast as possible', status: 'active',
    href: '/incidents', routes: ['/incidents'], assisted: 'assisted-ticket-triage',
    // F15, step 3: predefined views of the register (INC-06, INC-24, INC-12), read from the address.
    pages: [
      { href: '/incidents', label: 'Incident register', short: 'Register' },
      { href: '/incidents?mine=1', label: 'My incidents' },
      { href: '/incidents?' + new URLSearchParams({ status: 'New' }), label: 'Not taken on' },
      { href: '/incidents?sla=at-risk', label: 'SLA at risk' },
      { href: '/incidents?major=1', label: 'Major' },
    ],
  },
  {
    id: 'request', label: 'Requests', description: 'User service requests', status: 'active',
    href: '/requests', routes: ['/requests'],
    pages: [
      { href: '/requests', label: 'Request register', short: 'Register' },
      { href: '/requests/catalog', label: 'Request catalogue', short: 'Catalogue' },
    ],
  },
  {
    id: 'problem', label: 'Problems', description: 'Root causes and known errors', status: 'active',
    href: '/problems', routes: ['/problems', '/actions'],
    pages: [
      { href: '/problems', label: 'Problem register', short: 'Register' },
      { href: '/problems?' + new URLSearchParams({ status: 'Known error' }), label: 'Known errors' },
      { href: '/actions', label: 'Corrective actions' },
    ],
  },
  {
    id: 'change', label: 'Changes', description: 'Changes and releases', status: 'active',
    href: '/changes', routes: ['/changes'],
    pages: [
      { href: '/changes', label: 'Change register', short: 'Register' },
      { href: '/changes/schedule', label: 'Change schedule', short: 'Schedule' },
      { href: '/changes/models', label: 'Standard models' },
    ],
  },
  {
    id: 'configuration', label: 'Configuration', description: 'Assets and dependencies (CMDB)', status: 'active',
    href: '/configuration', routes: ['/configuration'],
    pages: [
      { href: '/configuration', label: 'CI register', short: 'Register' },
      { href: '/configuration/inventory', label: 'Inventory' },
      // F19, CAR-07: the CMDB drawn in three tiers.
      { href: '/configuration/map', label: 'Service mapping' },
      // CAR-13, CAR-14, CAR-17: critical components, tests to redo, service continuity.
      { href: '/configuration/resilience', label: 'Resilience' },
      // CFG-40: managers' work queue, not a setting (docs/reference/frontend.md).
      { href: '/configuration/staging', label: 'Staging area', roles: MANAGERS, counter: 'staging' },
      // CMA-01, CMA-03: analyses and proposal queue, with the Assisted CMDB enabled (OPT-04).
      { href: '/configuration/assisted', label: 'Assisted CMDB', roles: MANAGERS, feature: 'assisted-cmdb', counter: 'assistedCmdb',
        assisted: 'assisted-cmdb' },
    ],
  },
  {
    id: 'service-level', label: 'Service levels', description: 'Catalogue, SLAs and commitments', status: 'active',
    href: '/services', routes: ['/services', '/agreements'],
    pages: [
      { href: '/services', label: 'Service catalogue', short: 'Catalogue' },
      { href: '/agreements', label: 'Agreements (SLA)' },
    ],
  },
  {
    id: 'knowledge', label: 'Knowledge', description: 'Knowledge capture and training', status: 'active',
    href: '/knowledge', routes: ['/knowledge'],
  },
  {
    id: 'csi', label: 'Continual improvement', description: 'Continual service improvement', status: 'active',
    href: '/improvements', routes: ['/improvements'],
  },
  // --- Projects ---
  {
    // Project management: the chosen method (Scrum, Kanban, V-model,
    // PRINCE2, hybrid) enables the components and the tabs of the project.
    id: 'project', group: 'projects', label: 'Projects', description: 'Agile, V-model, PRINCE2', status: 'active',
    href: '/projects', routes: ['/projects'],
    pages: [
      { href: '/projects', label: 'Project register', short: 'Register' },
      // Design audit of 2026-12-11, batch 9 (A57, option A): predefined views of the register, read from the address.
      { href: '/projects?mine=1', label: 'My projects' },
      { href: '/projects?' + new URLSearchParams({ status: 'Scoping' }), label: 'Scoping' },
      { href: '/projects?' + new URLSearchParams({ status: 'In progress' }), label: 'In progress' },
      // PRJ-35: progress, tolerances and risks of the projects in progress.
      { href: '/projects/portfolio', label: 'Portfolio' },
    ],
  },
  // --- Compliance ---
  {
    // Compliance assessments: NIS 2 against ANSSI's Référentiel Cyber France;
    // imported frameworks will join this register (F12, ADR-0025).
    id: 'compliance', group: 'compliance', label: 'Assessments', description: 'NIS 2: French Cyber Framework (ANSSI)', status: 'active',
    href: '/assessments', routes: ['/assessments'],
  },
  {
    // Regulatory notifications of security incidents (DRG): NIS 2, GDPR.
    id: 'regulatory-notifications', group: 'compliance', label: 'Notifications', description: 'Security incidents: ANSSI, CNIL',
    status: 'active', href: '/regulatory-notifications', routes: ['/regulatory-notifications'],
  },
]

/** Group of a module (GROUPS): "practices" by default. */
export const groupOf = (module) => module.group ?? 'practices'

/**
 * Sections of the Settings space, in order. A section appears only if
 * it contains at least one entry visible for the role (no empty section).
 * - My account: the user's preferences and access tokens — everyone;
 * - Settings: how the practices work (categories, discovery,
 *   frameworks) — can be delegated to managers;
 * - Administration: the platform itself — Admin only; `group` files its
 *   entries under an overline (access, platform, traceability and data).
 * An entry: { href, label, description, icon (key of SECTION_ICONS), roles?, feature?, group? }.
 */
export const SECTIONS = [
  {
    id: 'account', label: 'My account', entries: [
      { href: '/preferences', label: 'Preferences', description: 'Email notifications', icon: 'preferences', end: true },
      { href: '/preferences/tokens', label: 'Access tokens', description: 'MCP server: an assistant reads S-Aloha with your permissions',
        icon: 'tokens', feature: 'mcp-server', assisted: 'mcp-server' },
    ]
  },
  {
    id: 'settings', label: 'Settings', roles: MANAGERS, entries: [
      { href: '/settings/categories', label: 'Categories', description: 'Incidents and problems', icon: 'categories' },
      { href: '/settings/naming', label: 'Naming convention', description: 'CI names, for the Assisted CMDB', icon: 'naming',
        feature: 'assisted-cmdb', assisted: 'assisted-cmdb' },
      { href: '/settings/discovery', label: 'Network discovery', description: 'Scan jobs, vault, ends of support',
        icon: 'discovery' },
      { href: '/settings/nis2', label: 'NIS 2 framework', description: 'Structure and text of the requirements',
        icon: 'nis2-framework', roles: ['Admin'] },
    ]
  },
  {
    id: 'administration', label: 'Administration', roles: ['Admin'], tone: 'admin', entries: [
      { href: '/admin/users', label: 'Users and roles', description: 'Directory, roles, sign-ins', icon: 'users', group: 'Access' },
      { href: '/admin/perimeters', label: 'Perimeters', description: 'Departments, sites, assignments', icon: 'perimeters', group: 'Access' },
      { href: '/admin/organisation', label: 'Organisation', description: 'Name, logo, support contact, time zone', icon: 'organisation',
        group: 'Platform' },
      { href: '/admin/features', label: 'Optional features', description: 'Assisted triage, Assisted CMDB, assisted drafting, MCP server', icon: 'features',
        group: 'Platform' },
      { href: '/admin/platform', label: 'Mail and storage', description: 'Email SMTP, S3 storage of attachments', icon: 'platform',
        group: 'Platform' },
      { href: '/admin/search', label: 'Search index', description: 'State and rebuild', icon: 'search-index', group: 'Platform' },
      { href: '/admin/health', label: 'Health', description: 'Database, directory, services, version', icon: 'health', group: 'Platform' },
      { href: '/admin/audit', label: 'Audit log', description: 'All practices, export', icon: 'audit', group: 'Traceability and data' },
      { href: '/admin/duplicates', label: 'Duplicate clean-up', description: 'Detection and merge', icon: 'duplicates', group: 'Traceability and data' },
    ]
  },
]

/**
 * Assistance space (NAV-07): one section per assisted feature,
 * visible when the Admin has enabled it; each entry leads to a page that already exists
 * elsewhere (incident form, proposal queue, tokens…).
 */
export const ASSISTANCE = [
  {
    id: 'triage', label: 'Assisted ticket triage', feature: 'assisted-ticket-triage', entries: [
      { href: '/incidents?new=1', label: 'Report an incident', description: 'Category, service, group and impact suggested while typing',
        icon: 'incident' },
      { href: '/admin/features#assisted-ticket-triage', label: 'Settings and measurement', description: 'Thresholds, index of open incidents, counters',
        icon: 'features', roles: ['Admin'] },
    ]
  },
  {
    id: 'cmdb', label: 'Assisted CMDB', feature: 'assisted-cmdb', entries: [
      { href: '/configuration/assisted', label: 'Proposals to decide', description: 'Rename, normalise, reclassify, merge, link',
        icon: 'configuration', roles: MANAGERS, counter: 'assistedCmdb' },
      { href: '/settings/naming', label: 'Naming convention', description: 'Expected CI names', icon: 'naming', roles: MANAGERS },
      { href: '/admin/features#assisted-cmdb', label: 'Settings and measurement', description: 'Tasks, thresholds, counters', icon: 'features',
        roles: ['Admin'] },
    ]
  },
  {
    // RED-02, RED-13: drafts are requested from the records (resolved incident, problem linked to a major incident).
    id: 'drafting', label: 'Assisted drafting', feature: 'assisted-drafting', entries: [
      { href: '/admin/features#assisted-drafting', label: 'Settings', description: 'Tasks, sources sent, requests per hour', icon: 'features',
        roles: ['Admin'] },
    ]
  },
  {
    id: 'mcp', label: 'MCP server', feature: 'mcp-server', entries: [
      { href: '/preferences/tokens', label: 'My access tokens', description: 'An assistant reads S-Aloha with your permissions', icon: 'tokens' },
      { href: '/admin/features#mcp-server', label: 'Tokens of all accounts', description: 'Revocation', icon: 'features', roles: ['Admin'] },
    ]
  },
]

/**
 * "+ New" (NAV-05): the common creations, to the register's
 * form (`?new=1`). Same conditions as the register's button:
 * `roles` for the registers reserved for managers of a perimeter.
 */
export const CREATIONS = [
  { href: '/incidents?new=1', label: 'Incident', icon: 'incident', assisted: 'assisted-ticket-triage' },
  { href: '/requests?new=1', label: 'Service request', icon: 'request' },
  { href: '/problems?new=1', label: 'Problem', icon: 'problem' },
  { href: '/changes?new=1', label: 'Change', icon: 'change' },
  { href: '/configuration?new=1', label: 'Configuration item', icon: 'configuration' },
  { href: '/knowledge?new=1', label: 'Knowledge article', icon: 'knowledge' },
  { href: '/improvements?new=1', label: 'Improvement', icon: 'csi' },
  { href: '/projects?new=1', label: 'Project', icon: 'project' },
  { href: '/assessments?new=1', label: 'NIS 2 assessment', icon: 'compliance', roles: MANAGERS },
]

/**
 * Is the entry (module, sub-entry, section) visible for this role? An entry
 * tied to an optional feature (`feature`) also requires it to be enabled
 * (`features`: set of enabled keys, core/features.js).
 */
export const visibleFor = (entry, role, features) =>
  (!entry.roles || entry.roles.includes(role)) && (!entry.feature || !!features?.has(entry.feature))
