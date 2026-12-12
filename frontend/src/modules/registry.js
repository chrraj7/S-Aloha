// Registre des pratiques ITIL, des modules de conformité, des réglages et des
// raccourcis des fonctionnalités assistées — source unique de la navigation
// (ADR-0027) : un rail d'espaces (Pilotage, Pratiques, Projets, Conformité,
// Assistance, Réglages) et un panneau qui montre l'arbre de l'espace choisi.
// Un module passe de `soon` à `active` le jour où son interface existe : rien
// d'autre à toucher côté navigation. Cartographie et état :
// docs/reference/produit.md ; règles NAV : docs/reference/frontend.md.

const MANAGERS = ['Manager', 'Admin']

/**
 * Espaces du rail, dans l'ordre. Un espace n'apparaît que s'il a au moins une
 * entrée visible (NAV-01). `tone` : repère de couleur de son titre.
 * - Pratiques, Projets, Conformité : les modules qui déclarent ce `group` ;
 * - Assistance : raccourcis des fonctionnalités assistées activées, vers des
 *   pages qui vivent ailleurs ; ce n'est jamais l'espace « de rattachement »
 *   d'une page (NAV-07) ;
 * - Réglages : Mon compte, Paramétrage, Administration, au pied du rail.
 */
export const SPACES = [
  { id: 'pilotage', label: 'Steering', description: 'Console, reporting, pinned and recent' },
  { id: 'practices', label: 'Practices', description: 'The service management practices' },
  { id: 'projects', label: 'Projects', description: 'IT department projects', tone: 'projects' },
  { id: 'compliance', label: 'Compliance', description: 'Assessments and regulatory notifications', tone: 'compliance' },
  { id: 'assistance', label: 'Assistance', description: 'Assisted triage, Assisted CMDB, assisted drafting, MCP server', tone: 'assist' },
  { id: 'settings', label: 'Settings', description: 'My account, settings, administration', bottom: true },
]

/** Pilotage : transverse à toutes les pratiques. */
export const PILOTAGE = [
  { href: '/', label: 'Ma console', description: 'What needs your attention', icon: 'console', end: true },
  { href: '/reports', label: 'Reporting', description: 'Process indicators', icon: 'report' },
]

/** Groupes de modules (espaces Pratiques, Projets, Conformité). */
export const GROUPS = [
  { id: 'practices', label: 'Practices' },
  { id: 'projects', label: 'Projects', tone: 'projects' },
  { id: 'compliance', label: 'Compliance', tone: 'compliance' },
]

/**
 * Modules, dans l'ordre du cycle de vie du service pour les pratiques.
 * - `group`  : espace (GROUPS) ; absent, « practices » ;
 * - `href`   : point d'entrée du module ;
 * - `routes` : préfixes d'URL qui appartiennent au module (état actif) ;
 * - `pages`  : sous-entrées, toujours visibles dans le panneau ; un `href`
 *              peut porter un filtre (`/problems?status=…`) ; `short` : libellé
 *              court du panneau ; `counter` : clé d'un compteur de file (NAV-04) ;
 * - `roles`  : (module ou sous-entrée) rôles qui voient l'entrée — absent, tous ;
 *              rôle de gestionnaire d'un périmètre (ADR-0014 D4), pas le rôle AD ;
 * - `feature`: clé d'une fonctionnalité optionnelle ; l'entrée n'apparaît
 *              qu'activée (OPT-04).
 *
 * Une entrée n'apparaît que lorsque sa règle est implémentée : pas de page
 * vide (docs/reference/frontend.md § Navigation cible).
 */
export const MODULES = [
  {
    id: 'incident', label: 'Incidents', description: 'Restore the service as fast as possible', status: 'active',
    href: '/incidents', routes: ['/incidents'], assisted: 'assisted-ticket-triage',
    // F15, étape 3 : vues prédéfinies du registre (INC-06, INC-24, INC-12), lues dans l'adresse.
    pages: [
      { href: '/incidents', label: 'Incident register', short: 'Register' },
      { href: '/incidents?mine=1', label: 'Mes incidents' },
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
      // F19, CAR-07 : la CMDB dessinée en trois tiers.
      { href: '/configuration/map', label: 'Service mapping' },
      // CAR-13, CAR-14, CAR-17 : composants critiques, tests à refaire, continuité des services.
      { href: '/configuration/resilience', label: 'Resilience' },
      // CFG-40 : file de travail des gestionnaires, pas un réglage (docs/reference/frontend.md).
      { href: '/configuration/staging', label: 'Staging area', roles: MANAGERS, counter: 'staging' },
      // CMA-01, CMA-03 : analyses et file des propositions, la CMDB assistée activée (OPT-04).
      { href: '/configuration/assisted', label: 'Assisted CMDB', roles: MANAGERS, feature: 'assisted-cmdb', counter: 'assistedCmdb',
        assisted: 'assisted-cmdb' },
    ],
  },
  {
    id: 'service-level', label: 'Service levels', description: 'Catalogue, SLAs and commitments', status: 'active',
    href: '/services', routes: ['/services', '/agreements'],
    pages: [
      { href: '/services', label: 'Service catalogue', short: 'Catalogue' },
      { href: '/agreements', label: 'Accords (SLA)' },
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
  // --- Projets ---
  {
    // Gestion de projet : la méthode choisie (Scrum, Kanban, cycle en V,
    // PRINCE2, hybride) active les composants et les onglets du projet.
    id: 'project', group: 'projects', label: 'Projects', description: 'Agile, V-model, PRINCE2', status: 'active',
    href: '/projects', routes: ['/projects'],
    pages: [
      { href: '/projects', label: 'Project register', short: 'Register' },
      // Audit de design du 2026-12-11, lot 9 (A57, option A) : vues prédéfinies du registre, lues dans l'adresse.
      { href: '/projects?mine=1', label: 'My projects' },
      { href: '/projects?' + new URLSearchParams({ status: 'Scoping' }), label: 'Scoping' },
      { href: '/projects?' + new URLSearchParams({ status: 'In progress' }), label: 'In progress' },
      // PRJ-35 : avancement, tolérances et risques des projets en cours.
      { href: '/projects/portfolio', label: 'Portfolio' },
    ],
  },
  // --- Conformité ---
  {
    // Évaluations de conformité : NIS 2 au Référentiel Cyber France de l'ANSSI ;
    // les référentiels importés rejoindront ce registre (F12, ADR-0025).
    id: 'compliance', group: 'compliance', label: 'Assessments', description: 'NIS 2: French Cyber Framework (ANSSI)', status: 'active',
    href: '/assessments', routes: ['/assessments'],
  },
  {
    // Déclarations réglementaires des incidents de sécurité (DRG) : NIS 2, RGPD.
    id: 'regulatory-notifications', group: 'compliance', label: 'Notifications', description: 'Security incidents: ANSSI, CNIL',
    status: 'active', href: '/regulatory-notifications', routes: ['/regulatory-notifications'],
  },
]

/** Groupe d'un module (GROUPS) : « practices » par défaut. */
export const groupOf = (module) => module.group ?? 'practices'

/**
 * Sections de l'espace Réglages, dans l'ordre. Une section n'apparaît que si
 * elle contient au moins une entrée visible pour le rôle (pas de section vide).
 * - Mon compte : préférences de l'utilisateur et ses jetons d'accès — tous ;
 * - Paramétrage : le fonctionnement des pratiques (catégories, découverte,
 *   référentiels) — délégable aux gestionnaires ;
 * - Administration : la plateforme elle-même — Admin seul ; `group` range ses
 *   entrées sous un surtitre (accès, plateforme, traçabilité et données).
 * Une entrée : { href, label, description, icon (clé de SECTION_ICONS), roles?, feature?, group? }.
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
      { href: '/admin/perimeters', label: 'Perimeters', description: 'Directions, sites, affectations', icon: 'perimeters', group: 'Access' },
      { href: '/admin/organisation', label: 'Organisation', description: 'Name, logo, support contact, time zone', icon: 'organisation',
        group: 'Platform' },
      { href: '/admin/features', label: 'Optional features', description: 'Assisted triage, Assisted CMDB, assisted drafting, MCP server', icon: 'features',
        group: 'Platform' },
      { href: '/admin/platform', label: 'Mail and storage', description: 'Email SMTP, S3 storage of attachments', icon: 'platform',
        group: 'Platform' },
      { href: '/admin/search', label: 'Search index', description: 'State and rebuild', icon: 'search-index', group: 'Platform' },
      { href: '/admin/health', label: 'Health', description: 'Database, directory, services, version', icon: 'health', group: 'Platform' },
      { href: '/admin/audit', label: "Journal d'audit", description: 'All practices, export', icon: 'audit', group: 'Traceability and data' },
      { href: '/admin/duplicates', label: 'Duplicate clean-up', description: 'Detection and merge', icon: 'duplicates', group: 'Traceability and data' },
    ]
  },
]

/**
 * Espace Assistance (NAV-07) : une section par fonctionnalité assistée,
 * visible quand l'Admin l'a activée ; chaque entrée mène à une page qui existe
 * déjà ailleurs (formulaire d'incident, file des propositions, jetons…).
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
    // RED-02, RED-13 : les brouillons se demandent depuis les fiches (incident résolu, problème relié à un incident majeur).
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
 * « + Nouveau » (NAV-05) : les créations courantes, vers le formulaire du
 * registre (`?new=1`). Mêmes conditions que le bouton du registre :
 * `roles` pour les registres réservés aux gestionnaires d'un périmètre.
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
 * L'entrée (module, sous-entrée, section) est-elle visible pour ce rôle ? Une entrée
 * liée à une fonctionnalité optionnelle (`feature`) exige aussi qu'elle soit activée
 * (`features` : ensemble des clés activées, core/features.js).
 */
export const visibleFor = (entry, role, features) =>
  (!entry.roles || entry.roles.includes(role)) && (!entry.feature || !!features?.has(entry.feature))
