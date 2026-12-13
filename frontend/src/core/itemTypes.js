// Record types that can be linked across processes: label and detail
// page. Mirror of ItemLinks.Kinds on the API side (backend/Core/Links/ItemLink.cs).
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

// Objects without a record page of their own: a notification or a console line leads to their page.
// CFG-53, F15 finding 75: a changed host key or certificate (mirror of HostKeyChange on the API side).
// CFG-62: an inventory agent to follow up.
const PAGES = { 'host-key': '/settings/discovery?tab=ssh', agent: '/settings/discovery?tab=agents' }

export const hrefOf = (type, id) => PAGES[type] ?? `${ITEM_TYPES[type]?.path ?? ''}/${id}`
