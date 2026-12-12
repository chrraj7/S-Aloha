// Types d'enregistrements reliables entre processus : libellé et page de
// détail. Miroir de ItemLinks.Kinds côté API (backend/Core/Links/ItemLink.cs).
export const ITEM_TYPES = {
  incident: { label: 'Incident', path: '/incidents' },
  request: { label: 'Request', path: '/requests' },
  problem: { label: 'Problem', path: '/problems' },
  change: { label: 'Change', path: '/changes' },
  ci: { label: 'CI', path: '/configuration' },
  service: { label: 'Service', path: '/services' },
  agreement: { label: 'SLA', path: '/agreements' },
  article: { label: 'Article', path: '/knowledge' },
  improvement: { label: 'Improvement', path: '/improvements' },
  assessment: { label: 'NIS 2 assessment', path: '/assessments' },
  notification: { label: 'Regulatory notification', path: '/regulatory-notifications' },
  project: { label: 'Project', path: '/projects' },
}

// Objets sans fiche propre : une notification ou une ligne de la console mène à leur page.
// CFG-53, F15 constat 75 : une clé d'hôte ou un certificat changé (miroir de HostKeyChange côté API).
// CFG-62 : un agent d'inventaire à relancer.
const PAGES = { 'host-key': '/settings/discovery?tab=ssh', agent: '/settings/discovery?tab=agents' }

export const hrefOf = (type, id) => PAGES[type] ?? `${ITEM_TYPES[type]?.path ?? ''}/${id}`
