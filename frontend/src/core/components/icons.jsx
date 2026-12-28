import React, { useId } from 'react'

// Jeu d'icônes maison — une seule grammaire : 24×24, trait 1,7, bouts
// arrondis, couleur héritée (currentColor). Pas de bibliothèque d'icônes :
// quelques dizaines de tracés ne justifient pas une dépendance.

const Svg = ({ size = 18, children, ...rest }) => (
  <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor"
    strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden {...rest}>
    {children}
  </svg>
)

/** Emblème Tafarina (ADR-0021) : un « S » hexagonal d'un seul trait dans un
 * hexagone en filet, et un losange au départ du trait — le « premier point » :
 * « Aloha », c'est ce qui passe avant (« Service alohan'ny zavatra rehetra »).
 * Trait en dégradé --mark-from → --mark-to (marque sur fond sombre par défaut). */
export const BrandMark = ({ size = 32 }) => {
  // Identifiant unique : l'emblème est rendu plusieurs fois (barre, tiroir, connexion).
  const gradient = useId()
  return (
    <svg width={size} height={size} viewBox="0 0 48 48" fill="none" aria-hidden>
      <defs>
        <linearGradient id={gradient} x1="0" y1="8" x2="0" y2="40" gradientUnits="userSpaceOnUse">
          <stop offset="0" className="mark-stop-from" />
          <stop offset="1" className="mark-stop-to" />
        </linearGradient>
      </defs>
      <path d="M24 1.8 43.2 12.9v22.2L24 46.2 4.8 35.1V12.9z" className="mark-frame" strokeOpacity=".4" strokeWidth="1.2" />
      <path d="M32 13.4 24 8.8l-8 4.6v6.9l8 4.6 8 4.6v6.9l-8 4.6-8-4.6" stroke={`url(#${gradient})`}
        strokeWidth="3.4" strokeLinejoin="round" strokeLinecap="round" />
      <path d="M35.2 9.2l2.2 2.2-2.2 2.2-2.2-2.2z" className="mark-dot" />
    </svg>
  )
}

export const IconConsole = (p) => <Svg {...p}><rect x="3.5" y="3.5" width="7" height="7" /><rect x="13.5" y="3.5" width="7" height="7" /><rect x="3.5" y="13.5" width="7" height="7" /><rect x="13.5" y="13.5" width="7" height="7" /></Svg>
export const IconCapacity = (p) => <Svg {...p}><path d="M4 17a8 8 0 1 1 16 0" /><path d="m12 17 4-6" /><path d="M3 20.5h18" /></Svg>
export const IconReport = (p) => <Svg {...p}><path d="M4 20V10M10 20V4M16 20v-7M22 20H2" /></Svg>
export const IconIncident = (p) => <Svg {...p}><path d="M12 3 2.5 20h19L12 3Z" /><path d="M12 10v4M12 17v.01" /></Svg>
export const IconRequest = (p) => <Svg {...p}><path d="M4 5h16v11H8l-4 4V5Z" /><path d="M8 10h8" /></Svg>
export const IconProblem = (p) => <Svg {...p}><circle cx="11" cy="11" r="6.5" /><path d="m16 16 5 5M11 8v3l2 1.5" /></Svg>
export const IconChange = (p) => <Svg {...p}><path d="M4 8h13l-3-3M20 16H7l3 3" /></Svg>
export const IconConfig = (p) => <Svg {...p}><circle cx="6" cy="6" r="2.5" /><circle cx="18" cy="6" r="2.5" /><circle cx="12" cy="18" r="2.5" /><path d="M7.6 8 11 15.8M16.4 8 13 15.8M8.5 6h7" /></Svg>
export const IconSla = (p) => <Svg {...p}><circle cx="12" cy="13" r="8" /><path d="M12 9v4l2.5 2.5M9 2.5h6" /></Svg>
export const IconKnowledge = (p) => <Svg {...p}><path d="M4 5.5C6.5 4 9.5 4 12 6c2.5-2 5.5-2 8-.5V19c-2.5-1.5-5.5-1.5-8 .5-2.5-2-5.5-2-8-.5V5.5Z" /><path d="M12 6v13.5" /></Svg>
export const IconContinuity = (p) => <Svg {...p}><path d="M12 3 4.5 6v5.5c0 4.4 3 7.6 7.5 9.5 4.5-1.9 7.5-5.1 7.5-9.5V6L12 3Z" /><path d="m9 12 2.2 2.2L15.5 10" /></Svg>
export const IconThresholds = (p) => <Svg {...p}><path d="M4 7h9M19 7h1M4 17h3M13 17h7" /><circle cx="16" cy="7" r="2.5" /><circle cx="10" cy="17" r="2.5" /></Svg>
export const IconCsi = (p) => <Svg {...p}><path d="M20 12a8 8 0 1 1-2.3-5.7M20 4v4h-4" /></Svg>
export const IconCompliance = (p) => <Svg {...p}><path d="M12 3 4.5 6v5.5c0 4.6 3.1 8 7.5 9.5 4.4-1.5 7.5-4.9 7.5-9.5V6L12 3Z" /><path d="m8.8 12.2 2.2 2.2 4.2-4.6" /></Svg>
export const IconDeclaration = (p) => <Svg {...p}><path d="M6 3h9l4 4v14H6V3Z" /><path d="M15 3v4h4M12.5 10v4M12.5 17v.01" /></Svg>
export const IconProject = (p) => <Svg {...p}><rect x="3.5" y="4.5" width="17" height="15" /><path d="M3.5 9h17M8 13h3M8 16h6M14 13h2" /></Svg>
export const IconLogout = (p) => <Svg size={15} {...p}><path d="M15 4h4v16h-4M10 8l-4 4 4 4M6 12h10" /></Svg>
export const IconMenu = (p) => <Svg {...p}><path d="M4 6h16M4 12h16M4 18h16" /></Svg>
export const IconClose = (p) => <Svg {...p}><path d="M6 6l12 12M18 6 6 18" /></Svg>
export const IconSun = (p) => <Svg size={15} {...p}><circle cx="12" cy="12" r="4" /><path d="M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4" /></Svg>
export const IconMoon = (p) => <Svg size={15} {...p}><path d="M21 12.8A9 9 0 1 1 11.2 3a7 7 0 0 0 9.8 9.8Z" /></Svg>
export const IconPreferences = (p) => <Svg size={15} {...p}><circle cx="12" cy="8" r="4" /><path d="M4 21c.8-4 4-6 8-6s7.2 2 8 6" /></Svg>
export const IconCode = (p) => <Svg size={15} {...p}><path d="m8 7-5 5 5 5M16 7l5 5-5 5M13.5 4l-3 16" /></Svg>

// Entrées de Paramétrage et d'Administration : une icône par page, jamais
// une icône commune à toute la section (on ne distinguerait plus les entrées
// dans la barre réduite).
export const IconTag = (p) => <Svg {...p}><path d="M3.5 3.5h8l9 9-8 8-9-9v-8Z" /><circle cx="8" cy="8" r="1.4" /></Svg>
// CMA-04 : convention de nommage des CI — une étiquette qui porte un nom.
export const IconNaming = (p) => <Svg {...p}><rect x="3" y="6" width="18" height="12" /><path d="M7 15l2-6 2 6M7.7 13h2.6M14 9v6M14 9h2.5a1.5 1.5 0 0 1 0 3H14M14 12h3a1.5 1.5 0 0 1 0 3h-3" /></Svg>
export const IconRadar = (p) => <Svg {...p}><circle cx="12" cy="12" r="8.5" /><circle cx="12" cy="12" r="4.5" /><path d="m12 12 6-6" /></Svg>
export const IconFramework = (p) => <Svg {...p}><path d="M9 6h11M9 12h11M9 18h11" /><path d="m3.5 6 1.3 1.3L7 5M3.5 12l1.3 1.3L7 11M3.5 18l1.3 1.3L7 17" /></Svg>
export const IconUsers = (p) => <Svg {...p}><circle cx="9" cy="8" r="3.5" /><path d="M2.5 20c.6-3.6 3.1-5.5 6.5-5.5s5.9 1.9 6.5 5.5M16 4.8a3.5 3.5 0 0 1 0 6.4M18 14.8c2 .7 3.2 2.4 3.5 5.2" /></Svg>
export const IconPerimeter = (p) => <Svg {...p}><path d="M12 21s-7-6.2-7-11.5a7 7 0 0 1 14 0C19 14.8 12 21 12 21Z" /><circle cx="12" cy="9.5" r="2.5" /></Svg>
export const IconIndex = (p) => <Svg {...p}><ellipse cx="12" cy="5.5" rx="7.5" ry="2.5" /><path d="M4.5 5.5v13c0 1.4 3.4 2.5 7.5 2.5s7.5-1.1 7.5-2.5v-13M4.5 12c0 1.4 3.4 2.5 7.5 2.5s7.5-1.1 7.5-2.5" /></Svg>
export const IconMail = (p) => <Svg {...p}><rect x="3" y="5" width="18" height="14" /><path d="m3 6 9 7 9-7" /></Svg>
export const IconHealth = (p) => <Svg {...p}><path d="M2.5 12h4l2.5-6 4 12 2.5-6h6" /></Svg>
export const IconAudit = (p) => <Svg {...p}><path d="M8 4H5v17h14V4h-3" /><rect x="8" y="2.5" width="8" height="3.5" /><path d="M8.5 11h7M8.5 15h7M8.5 19h4" /></Svg>
export const IconFeatures = (p) => <Svg {...p}><rect x="3" y="5" width="18" height="6" /><circle cx="15" cy="8" r="1.5" /><rect x="3" y="13" width="18" height="6" /><circle cx="9" cy="16" r="1.5" /></Svg>
// ADR-0029 : l'organisation, un immeuble.
export const IconOrganisation = (p) => <Svg {...p}><path d="M4 21V4.5l8-2v18.5M12 8l8 2.5V21M2.5 21h19M7.5 8h1.5M7.5 12h1.5M7.5 16h1.5M15.5 13h1.5M15.5 17h1.5" /></Svg>
export const IconDuplicates = (p) => <Svg {...p}><rect x="8.5" y="8.5" width="12" height="12" /><path d="M15.5 8.5v-5h-12v12h5" /></Svg>

// Sections entières, dans le rail (une icône par section, menu volant des entrées).
export const IconSettings = (p) => <Svg {...p}><path d="M4 6h10M18 6h2M4 12h4M12 12h8M4 18h12M20 18h0" /><circle cx="16" cy="6" r="2" /><circle cx="10" cy="12" r="2" /><circle cx="18" cy="18" r="2" /></Svg>

// Navigation en espaces (ADR-0027) : rail, palette, épinglés et récents.
export const IconSearch = (p) => <Svg {...p}><circle cx="10.5" cy="10.5" r="6.5" /><path d="m15.5 15.5 5 5" /></Svg>
export const IconPlus = (p) => <Svg {...p}><path d="M12 5v14M5 12h14" /></Svg>
export const IconKey = (p) => <Svg {...p}><circle cx="8" cy="15" r="4" /><path d="m11 12 8.5-8.5M16.5 6.5l2.5 2.5M14.5 8.5l2 2" /></Svg>
export const IconPin = (p) => <Svg {...p}><path d="M9 3.5h6l-1 5.5 3 3H7l3-3-1-5.5ZM12 12v8.5" /></Svg>
export const IconClock = (p) => <Svg {...p}><circle cx="12" cy="12" r="8.5" /><path d="M12 7.5V12l3 2" /></Svg>
export const IconLayers = (p) => <Svg {...p}><path d="M12 3 2.5 8 12 13l9.5-5L12 3Z" /><path d="m2.5 12 9.5 5 9.5-5M2.5 16l9.5 5 9.5-5" /></Svg>
export const IconAssist = (p) => <Svg {...p}><path d="M12 2.5 15.5 6 12 9.5 8.5 6Z" /><path d="M6 12.5 9.5 16 6 19.5 2.5 16Z" /><path d="M18 12.5 21.5 16 18 19.5 14.5 16Z" /></Svg>
export const IconCollapse = (p) => <Svg size={15} {...p}><path d="m11 7-5 5 5 5M18 7l-5 5 5 5" /></Svg>

// Types de CI et services, sur les briques de la cartographie (F19) : une silhouette par famille d'équipement.
export const IconCiService = (p) => <Svg {...p}><path d="M7 18.5h10.5a4 4 0 0 0 .6-8 6 6 0 0 0-11.6-1.4A4.5 4.5 0 0 0 7 18.5Z" /></Svg>
export const IconCiApplication = (p) => <Svg {...p}><rect x="3" y="4" width="18" height="16" /><path d="M3 8.5h18M6 6.3h.01M8.5 6.3h.01" /><rect x="6.5" y="11.5" width="4" height="5" /><path d="M13.5 12h4M13.5 14.5h4M13.5 17h2.5" /></Svg>
export const IconCiServer = (p) => <Svg {...p}><rect x="4" y="3.5" width="16" height="7" /><rect x="4" y="13.5" width="16" height="7" /><path d="M7.5 7h.01M7.5 17h.01M11 7h5.5M11 17h5.5" /></Svg>
export const IconCiDatabase = (p) => <Svg {...p}><ellipse cx="12" cy="5.5" rx="7.5" ry="2.5" /><path d="M4.5 5.5v13c0 1.4 3.4 2.5 7.5 2.5s7.5-1.1 7.5-2.5v-13M4.5 12c0 1.4 3.4 2.5 7.5 2.5s7.5-1.1 7.5-2.5" /></Svg>
export const IconCiData = (p) => <Svg {...p}><rect x="3.5" y="4" width="17" height="16" /><path d="M3.5 9h17M3.5 14.5h17M9.5 9v11" /></Svg>
export const IconCiNetwork = (p) => <Svg {...p}><rect x="3" y="13" width="18" height="6.5" /><path d="M6.5 16.2h.01M9.5 16.2h.01M12.5 16.2h.01M16.5 13V9.5" /><path d="M13.5 7.5a4.2 4.2 0 0 1 6 0M11.5 5.2a7 7 0 0 1 10 0" /></Svg>
export const IconCiStorage = (p) => <Svg {...p}><rect x="4" y="3.5" width="16" height="17" /><circle cx="12" cy="10.5" r="4" /><path d="M12 10.5h.01M7.5 17.5h9" /></Svg>
export const IconCiWorkstation = (p) => <Svg {...p}><rect x="3" y="4" width="18" height="12" /><path d="M9 20h6M12 16v4" /></Svg>
export const IconCiSoftware = (p) => <Svg {...p}><path d="M12 2.8 20 7v10l-8 4.2L4 17V7l8-4.2Z" /><path d="m4 7 8 4.2L20 7M12 11.2v10" /></Svg>
export const IconCiOther = (p) => <Svg {...p}><rect x="4" y="4" width="16" height="16" /><path d="M8.5 12h.01M12 12h.01M15.5 12h.01" /></Svg>

/** Icône d'un élément de la cartographie : un service, ou un CI selon son type (à défaut, « Autre »). */
const CI_ICONS = {
  Application: IconCiApplication, Serveur: IconCiServer, 'Base de données': IconCiDatabase, Données: IconCiData,
  Réseau: IconCiNetwork, Stockage: IconCiStorage, 'Poste de travail': IconCiWorkstation, Logiciel: IconCiSoftware,
}
export const ciIconFor = (kind, ciType) => (kind === 'service' ? IconCiService : CI_ICONS[ciType] ?? IconCiOther)

/** Icône de chaque entrée de section (Paramétrage, Administration) du registre. */
export const SECTION_ICONS = {
  preferences: IconPreferences,
  tokens: IconKey,
  categories: IconTag,
  naming: IconNaming,
  discovery: IconRadar,
  'nis2-framework': IconFramework,
  'continuity-settings': IconThresholds,
  users: IconUsers,
  perimeters: IconPerimeter,
  'search-index': IconIndex,
  organisation: IconOrganisation,
  platform: IconMail,
  features: IconFeatures,
  health: IconHealth,
  audit: IconAudit,
  duplicates: IconDuplicates,
}

/** Icône de chaque processus du registre (modules/registry.js). */
export const MODULE_ICONS = {
  incident: IconIncident,
  request: IconRequest,
  problem: IconProblem,
  change: IconChange,
  configuration: IconConfig,
  'service-level': IconSla,
  knowledge: IconKnowledge,
  csi: IconCsi,
  continuity: IconContinuity,
  compliance: IconCompliance,
  'regulatory-notifications': IconDeclaration,
  project: IconProject,
}

/** Icône de chaque espace du rail (modules/registry.js, SPACES). */
export const SPACE_ICONS = {
  pilotage: IconConsole,
  practices: IconLayers,
  projects: IconProject,
  compliance: IconCompliance,
  assistance: IconAssist,
  settings: IconSettings,
}

/** Toutes les icônes d'entrée, par clé : modules, sections, Pilotage. */
export const NAV_ICONS = { console: IconConsole, report: IconReport, capacity: IconCapacity, ...SECTION_ICONS, ...MODULE_ICONS }

// Icônes en ligne dans un texte (audit de design, A19) : à la place d'émojis dont le dessin dépend du système.
// `.inline-icon` les cale sur la ligne de base.
export const IconFreeze = (p) => <Svg {...p}><path d="M12 2.5v19M3.8 7.2l16.4 9.6M20.2 7.2 3.8 16.8M9.5 4l2.5 2.5L14.5 4M9.5 20l2.5-2.5 2.5 2.5" /></Svg>
export const IconBox = (p) => <Svg {...p}><rect x="4.5" y="4.5" width="15" height="15" /></Svg>

/** Personne ou groupe d'annuaire devant un nom ; le groupe est aussi dit en toutes lettres aux lecteurs d'écran. */
export const AssigneeIcon = ({ type }) => (type === 'Group'
  ? <><IconUsers size={14} className="inline-icon" /><span className="sr-only">Groupe : </span></>
  : <IconPreferences size={14} className="inline-icon" />)
