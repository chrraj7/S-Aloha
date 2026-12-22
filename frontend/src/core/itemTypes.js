// Types d'enregistrements reliables entre processus : libellé et page de
// détail. Miroir de ItemLinks.Kinds côté API (backend/Core/Links/ItemLink.cs).
export const ITEM_TYPES = {
  incident: { label: 'Incident', path: '/incidents' },
  request: { label: 'Demande', path: '/requests' },
  problem: { label: 'Problème', path: '/problems' },
  change: { label: 'Changement', path: '/changes' },
  ci: { label: 'CI', path: '/configuration' },
  service: { label: 'Service', path: '/services' },
  agreement: { label: 'SLA', path: '/agreements' },
  article: { label: 'Article', path: '/knowledge' },
  improvement: { label: 'Amélioration', path: '/improvements' },
  assessment: { label: 'Évaluation NIS 2', path: '/assessments' },
  notification: { label: 'Déclaration réglementaire', path: '/regulatory-notifications' },
  project: { label: 'Projet', path: '/projects' },
  exercise: { label: 'Exercice', path: '/continuity/exercises' },
}

// Objets sans fiche propre : une notification ou une ligne de la console mène à leur page.
// CFG-53, F15 constat 75 : une clé d'hôte ou un certificat changé (miroir de HostKeyChange côté API).
// CFG-62 : un agent d'inventaire à relancer.
const PAGES = { 'host-key': '/settings/discovery?tab=ssh', agent: '/settings/discovery?tab=agents', 'continuity-programme': '/continuity/programme', 'continuity-preparation': '/continuity/preparation',
  'continuity-offline-kit': '/continuity/offline-kit' }

export const hrefOf = (type, id) => PAGES[type] ?? `${ITEM_TYPES[type]?.path ?? ''}/${id}`
