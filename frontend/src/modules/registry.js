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
  { id: 'pilotage', label: 'Pilotage', description: 'Console, reporting, épinglés et récents' },
  { id: 'practices', label: 'Pratiques', description: 'Les pratiques de gestion des services' },
  { id: 'projects', label: 'Projets', description: 'Projets de la DSI', tone: 'projects' },
  { id: 'compliance', label: 'Conformité', description: 'Évaluations et déclarations réglementaires', tone: 'compliance' },
  { id: 'assistance', label: 'Assistance', description: 'Tri assisté, CMDB assistée, rédaction assistée, serveur MCP', tone: 'assist' },
  { id: 'settings', label: 'Réglages', description: 'Mon compte, paramétrage, administration', bottom: true },
]

/** Pilotage : transverse à toutes les pratiques. */
export const PILOTAGE = [
  { href: '/', label: 'Ma console', description: 'Ce qui requiert votre intervention', icon: 'console', end: true },
  { href: '/reports', label: 'Reporting', description: 'Indicateurs des processus', icon: 'report' },
  // SCM-30 : poste de pilotage de la continuité, réservé aux gestionnaires d'un périmètre.
  { href: '/continuity/capacity', label: 'Capacité de reconstruction', description: 'Indice, niveaux et priorités', icon: 'capacity', roles: ['Admin', 'Manager'] },
]

/** Groupes de modules (espaces Pratiques, Projets, Conformité). */
export const GROUPS = [
  { id: 'practices', label: 'Pratiques' },
  { id: 'projects', label: 'Projets', tone: 'projects' },
  { id: 'compliance', label: 'Conformité', tone: 'compliance' },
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
    id: 'incident', label: 'Incidents', description: 'Rétablir le service au plus vite', status: 'active',
    href: '/incidents', routes: ['/incidents'], assisted: 'assisted-ticket-triage',
    // F15, étape 3 : vues prédéfinies du registre (INC-06, INC-24, INC-12), lues dans l'adresse.
    pages: [
      { href: '/incidents', label: 'Registre des incidents', short: 'Registre' },
      { href: '/incidents?mine=1', label: 'Mes incidents' },
      { href: '/incidents?' + new URLSearchParams({ status: 'Nouveau' }), label: 'Non pris en charge' },
      { href: '/incidents?sla=risque', label: 'SLA en risque' },
      { href: '/incidents?major=1', label: 'Majeurs' },
    ],
  },
  {
    id: 'request', label: 'Demandes', description: 'Demandes de service utilisateurs', status: 'active',
    href: '/requests', routes: ['/requests'],
    pages: [
      { href: '/requests', label: 'Registre des demandes', short: 'Registre' },
      { href: '/requests/catalog', label: 'Catalogue de demandes', short: 'Catalogue' },
    ],
  },
  {
    id: 'problem', label: 'Problèmes', description: 'Causes racines et erreurs connues', status: 'active',
    href: '/problems', routes: ['/problems', '/actions'],
    pages: [
      { href: '/problems', label: 'Registre des problèmes', short: 'Registre' },
      { href: '/problems?' + new URLSearchParams({ status: 'Erreur connue' }), label: 'Erreurs connues' },
      { href: '/actions', label: 'Actions correctives' },
    ],
  },
  {
    id: 'change', label: 'Changements', description: 'Changements et mises en production', status: 'active',
    href: '/changes', routes: ['/changes'],
    pages: [
      { href: '/changes', label: 'Registre des changements', short: 'Registre' },
      { href: '/changes/schedule', label: 'Calendrier des changements', short: 'Calendrier' },
      { href: '/changes/models', label: 'Modèles standard' },
    ],
  },
  {
    id: 'configuration', label: 'Configuration', description: 'Actifs et dépendances (CMDB)', status: 'active',
    href: '/configuration', routes: ['/configuration'],
    pages: [
      { href: '/configuration', label: 'Registre des CI', short: 'Registre' },
      { href: '/configuration/inventory', label: 'Inventaire' },
      // F19, CAR-07 : la CMDB dessinée en trois tiers.
      { href: '/configuration/map', label: 'Cartographie' },
      // CAR-13, CAR-14, CAR-17 : composants critiques, tests à refaire, continuité des services.
      { href: '/configuration/resilience', label: 'Résilience' },
      // CFG-40 : file de travail des gestionnaires, pas un réglage (docs/reference/frontend.md).
      { href: '/configuration/staging', label: 'Sas de staging', roles: MANAGERS, counter: 'staging' },
      // CMA-01, CMA-03 : analyses et file des propositions, la CMDB assistée activée (OPT-04).
      { href: '/configuration/assisted', label: 'CMDB assistée', roles: MANAGERS, feature: 'assisted-cmdb', counter: 'assistedCmdb',
        assisted: 'assisted-cmdb' },
    ],
  },
  {
    id: 'service-level', label: 'Niveaux de service', description: 'Catalogue, SLA et engagements', status: 'active',
    href: '/services', routes: ['/services', '/agreements'],
    pages: [
      { href: '/services', label: 'Catalogue des services', short: 'Catalogue' },
      { href: '/agreements', label: 'Accords (SLA)' },
    ],
  },
  {
    // SCM-01 : exercices de reprise et de crise ; le pilotage de la capacité de reconstruction est dans l'espace Pilotage.
    id: 'continuity', label: 'Continuité', description: 'Exercices de reprise et de crise', status: 'active',
    href: '/continuity/exercises', routes: ['/continuity/exercises', '/continuity/programme', '/continuity/preparation', '/continuity/offline-kit'],
    pages: [
      { href: '/continuity/exercises', label: 'Registre des exercices', short: 'Registre' },
      // SCM-10 : exercices de l'année, taux de réalisation, ce qui reste à exercer.
      { href: '/continuity/programme', label: 'Programme annuel' },
      // SCM-41 : état des points de préparation, pour les gestionnaires.
      { href: '/continuity/preparation', label: 'Préparation' },
      // SCM-42 : dossier de reconstruction à garder hors du système d'information.
      { href: '/continuity/offline-kit', label: 'Dossier hors ligne' },
    ],
  },
  {
    id: 'knowledge', label: 'Connaissances', description: 'Capitalisation et formation', status: 'active',
    href: '/knowledge', routes: ['/knowledge'],
  },
  {
    id: 'csi', label: 'Amélioration continue', description: 'Amélioration continue des services', status: 'active',
    href: '/improvements', routes: ['/improvements'],
  },
  // --- Projets ---
  {
    // Gestion de projet : la méthode choisie (Scrum, Kanban, cycle en V,
    // PRINCE2, hybride) active les composants et les onglets du projet.
    id: 'project', group: 'projects', label: 'Projets', description: 'Agile, cycle en V, PRINCE2', status: 'active',
    href: '/projects', routes: ['/projects'],
    pages: [
      { href: '/projects', label: 'Registre des projets', short: 'Registre' },
      // Audit de design du 2026-12-11, lot 9 (A57, option A) : vues prédéfinies du registre, lues dans l'adresse.
      { href: '/projects?mine=1', label: 'Mes projets' },
      { href: '/projects?' + new URLSearchParams({ status: 'Cadrage' }), label: 'En cadrage' },
      { href: '/projects?' + new URLSearchParams({ status: 'En cours' }), label: 'En cours' },
      // PRJ-35 : avancement, tolérances et risques des projets en cours.
      { href: '/projects/portfolio', label: 'Portefeuille' },
    ],
  },
  // --- Conformité ---
  {
    // Évaluations de conformité : NIS 2 au Référentiel Cyber France de l'ANSSI ;
    // les référentiels importés rejoindront ce registre (F12, ADR-0025).
    id: 'compliance', group: 'compliance', label: 'Évaluations', description: 'NIS 2 : Référentiel Cyber France (ANSSI)', status: 'active',
    href: '/assessments', routes: ['/assessments'],
  },
  {
    // Déclarations réglementaires des incidents de sécurité (DRG) : NIS 2, RGPD.
    id: 'regulatory-notifications', group: 'compliance', label: 'Déclarations', description: 'Incidents de sécurité : ANSSI, CNIL',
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
    id: 'account', label: 'Mon compte', entries: [
      { href: '/preferences', label: 'Préférences', description: 'Notifications par courriel', icon: 'preferences', end: true },
      { href: '/preferences/tokens', label: 'Jetons d’accès', description: 'Serveur MCP : un assistant lit Tafarina avec vos droits',
        icon: 'tokens', feature: 'mcp-server', assisted: 'mcp-server' },
    ]
  },
  {
    id: 'settings', label: 'Paramétrage', roles: MANAGERS, entries: [
      { href: '/settings/categories', label: 'Catégories', description: 'Incidents et problèmes', icon: 'categories' },
      { href: '/settings/naming', label: 'Convention de nommage', description: 'Noms des CI, pour la CMDB assistée', icon: 'naming',
        feature: 'assisted-cmdb', assisted: 'assisted-cmdb' },
      { href: '/settings/discovery', label: 'Découverte du réseau', description: 'Tâches de scan, coffre, fins de support',
        icon: 'discovery' },
      { href: '/settings/nis2', label: 'Référentiel NIS 2', description: 'Structure et texte des exigences',
        icon: 'nis2-framework', roles: ['Admin'] },
      // SCM-27 : seuils et règles de la continuité des services.
      { href: '/settings/continuity', label: 'Continuité', description: 'Seuils, épreuves exigées, quatre yeux', icon: 'continuity-settings', roles: ['Admin'] },
    ]
  },
  {
    id: 'administration', label: 'Administration', roles: ['Admin'], tone: 'admin', entries: [
      { href: '/admin/users', label: 'Utilisateurs et rôles', description: 'Annuaire, rôles, connexions', icon: 'users', group: 'Accès' },
      { href: '/admin/perimeters', label: 'Périmètres', description: 'Directions, sites, affectations', icon: 'perimeters', group: 'Accès' },
      { href: '/admin/organisation', label: 'Organisation', description: 'Nom, logo, contact du support, fuseau horaire', icon: 'organisation',
        group: 'Plateforme' },
      { href: '/admin/features', label: 'Fonctionnalités optionnelles', description: 'Tri assisté, CMDB assistée, rédaction assistée, serveur MCP', icon: 'features',
        group: 'Plateforme' },
      { href: '/admin/platform', label: 'Messagerie et stockage', description: 'SMTP des courriels, stockage S3 des pièces jointes', icon: 'platform',
        group: 'Plateforme' },
      { href: '/admin/search', label: 'Index de recherche', description: 'État et reconstruction', icon: 'search-index', group: 'Plateforme' },
      { href: '/admin/health', label: 'Santé', description: 'Base, annuaire, services, version', icon: 'health', group: 'Plateforme' },
      { href: '/admin/audit', label: "Journal d'audit", description: 'Toutes pratiques, export', icon: 'audit', group: 'Traçabilité et données' },
      { href: '/admin/duplicates', label: 'Nettoyage des doublons', description: 'Détection et fusion', icon: 'duplicates', group: 'Traçabilité et données' },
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
    id: 'triage', label: 'Tri assisté des tickets', feature: 'assisted-ticket-triage', entries: [
      { href: '/incidents?nouveau=1', label: 'Déclarer un incident', description: 'Catégorie, service, groupe et impact suggérés à la saisie',
        icon: 'incident' },
      { href: '/admin/features#assisted-ticket-triage', label: 'Réglages et mesure', description: 'Seuils, index des incidents ouverts, compteurs',
        icon: 'features', roles: ['Admin'] },
    ]
  },
  {
    id: 'cmdb', label: 'CMDB assistée', feature: 'assisted-cmdb', entries: [
      { href: '/configuration/assisted', label: 'Propositions à décider', description: 'Renommer, normaliser, reclasser, fusionner, relier',
        icon: 'configuration', roles: MANAGERS, counter: 'assistedCmdb' },
      { href: '/settings/naming', label: 'Convention de nommage', description: 'Noms des CI attendus', icon: 'naming', roles: MANAGERS },
      { href: '/admin/features#assisted-cmdb', label: 'Réglages et mesure', description: 'Tâches, seuils, compteurs', icon: 'features',
        roles: ['Admin'] },
    ]
  },
  {
    // RED-02, RED-13 : les brouillons se demandent depuis les fiches (incident résolu, problème relié à un incident majeur).
    id: 'drafting', label: 'Rédaction assistée', feature: 'assisted-drafting', entries: [
      { href: '/admin/features#assisted-drafting', label: 'Réglages', description: 'Tâches, sources envoyées, demandes par heure', icon: 'features',
        roles: ['Admin'] },
    ]
  },
  {
    id: 'mcp', label: 'Serveur MCP', feature: 'mcp-server', entries: [
      { href: '/preferences/tokens', label: 'Mes jetons d’accès', description: 'Un assistant lit Tafarina avec vos droits', icon: 'tokens' },
      { href: '/admin/features#mcp-server', label: 'Jetons de tous les comptes', description: 'Révocation', icon: 'features', roles: ['Admin'] },
    ]
  },
]

/**
 * « + Nouveau » (NAV-05) : les créations courantes, vers le formulaire du
 * registre (`?nouveau=1`). Mêmes conditions que le bouton du registre :
 * `roles` pour les registres réservés aux gestionnaires d'un périmètre.
 */
export const CREATIONS = [
  { href: '/incidents?nouveau=1', label: 'Incident', icon: 'incident', assisted: 'assisted-ticket-triage' },
  { href: '/requests?nouveau=1', label: 'Demande de service', icon: 'request' },
  { href: '/problems?nouveau=1', label: 'Problème', icon: 'problem' },
  { href: '/changes?nouveau=1', label: 'Changement', icon: 'change' },
  { href: '/configuration?nouveau=1', label: 'Élément de configuration', icon: 'configuration' },
  { href: '/knowledge?nouveau=1', label: 'Article de connaissance', icon: 'knowledge' },
  { href: '/improvements?nouveau=1', label: 'Amélioration', icon: 'csi' },
  { href: '/continuity/exercises?nouveau=1', label: 'Exercice de continuité', icon: 'continuity', roles: MANAGERS },
  { href: '/projects?nouveau=1', label: 'Projet', icon: 'project' },
  { href: '/assessments?nouveau=1', label: 'Évaluation NIS 2', icon: 'compliance', roles: MANAGERS },
]

/**
 * L'entrée (module, sous-entrée, section) est-elle visible pour ce rôle ? Une entrée
 * liée à une fonctionnalité optionnelle (`feature`) exige aussi qu'elle soit activée
 * (`features` : ensemble des clés activées, core/features.js).
 */
export const visibleFor = (entry, role, features) =>
  (!entry.roles || entry.roles.includes(role)) && (!entry.feature || !!features?.has(entry.feature))
