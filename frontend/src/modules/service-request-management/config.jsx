import { api } from '../../api'
import { IconIncident } from '../../core/components/icons'
import { titleField, descriptionField, ownerField, dateTimeFr, dueDateFr } from '../../core/fields'

// Gestion des demandes de service (ITIL) : traiter les demandes prédéfinies
// initiées par les utilisateurs, de façon efficace et conviviale.
export const requestConfig = {
  title: 'Requests',
  sub: 'Request an access, hardware or information, and follow the handling of your request.',
  api: api.requests, basePath: '/requests', linkType: 'request',
  createLabel: '+ New request', createTitle: 'New service request',
  empty: 'No request recorded.', ownerLabel: 'Handled by me',
  statuses: [
    { value: 'Submitted', tone: 'new' }, { value: 'Approved', tone: 'progress', manager: true },
    { value: 'Rejected', tone: 'bad', manager: true }, { value: 'Cancelled', tone: 'closed' },
    { value: 'In progress', tone: 'progress' }, { value: 'Fulfilled', tone: 'done' }, { value: 'Closed', tone: 'closed' },
  ],
  fields: [
    titleField('Title', 'E.g.: VPN access for a newcomer'),
    { key: 'requestedItem', label: 'Requested item', placeholder: 'Taken from the template if empty; otherwise: VPN access, laptop…' },
    { key: 'requestedFor', nameKey: 'requestedForDisplayName', label: 'Beneficiary', type: 'person' },
    // REQ-22 : calculée depuis le modèle à l'approbation ; ensuite, un gestionnaire seulement la modifie.
    // Un instant ou un jour saisi : lu par `dueDateFr` (ORG-11).
    { key: 'dueDate', label: 'Due date', type: 'date', format: dueDateFr },
    // REQ-06 : la prise en charge exige un responsable.
    { ...ownerField('Handled by'), requiredIn: ['In progress'] },
    descriptionField('Details'),
    { key: 'rejectionReason', label: 'Rejection reason', type: 'textarea', rows: 2, create: false, requiredIn: ['Rejected'],
      when: f => f.status === 'Rejected' || !!f.rejectionReason,
      placeholder: 'Required to reject: passed on to the requester.' },
    // REQ-10 : contestation d'une demande satisfaite (demandeur, bénéficiaire, gestionnaire).
    { key: 'contestReason', label: 'Dispute reason', type: 'textarea', rows: 2, create: false, requiredIn: ['In progress'],
      when: (f, r) => !!f.contestReason || (r?.status === 'Fulfilled' && f.status === 'In progress'),
      placeholder: 'Required to send a fulfilled request back to In progress: what does not match.' },
  ],
  columns: [
    { h: 'Requested item', fold: true, v: r => r.requestedItem },
    { h: 'Beneficiary', fold: true, v: r => r.requestedForDisplayName || '—' },
    // REQ-30 : en retard le lendemain de l'échéance.
    { h: 'Due date', sort: 'dueDate', v: r => <span style={r.overdue ? { color: 'var(--accent-red)', fontWeight: 700 } : {}}>{dueDateFr(r.dueDate)}{r.overdue && <> <IconIncident size={13} className="inline-icon" /><span className="sr-only"> (passed)</span></>}</span> },
  ],
  meta: r => [r.approvedAt && `Approved by ${r.approvedBy} on ${dateTimeFr(r.approvedAt)}`,
    r.overdue && { text: `Overdue: due on ${dueDateFr(r.dueDate)} passed`, tone: 'bad' },
    r.contestReason && `Disputed: ${r.contestReason}`, r.cancelReason && `Cancelled — ${r.cancelReason}`,
    r.autoClosed && 'Closed automatically, without a dispute within 5 working days',
    r.satisfactionScore && `Satisfaction: ${r.satisfactionScore}/5${r.satisfactionComment ? ` — ${r.satisfactionComment}` : ''}`],
  help: 'A request is created from a catalogue template, which gives its item, service, target time and the group that handles it. It is approved (or rejected) by a manager before being handled, unless the template is pre-approved. The beneficiary is the requester by default. Once fulfilled, it can be disputed within 5 working days, with a reason. A non-standard need is requalified as a change or an incident. The template\'s tasks are created at approval; the request is only fulfilled once its tasks are completed or cancelled. The requester confirms the closure, otherwise it is automatic 5 working days after fulfilment.',
  suggestOnTyping: true,
  linkHint: 'Catalogue service concerned, standard change triggered…',
  // F15, étape 6 : fiche cible.
  blocks: [
    { title: 'Request', fields: ['title', 'requestedItem', 'serviceId', 'requestedFor', 'description'] },
    { title: 'Handling', fields: ['ownerId', 'dueDate'] },
    { title: 'Decisions', fields: ['rejectionReason', 'contestReason'] },
  ],
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => (['Rejected', 'Cancelled'].includes(to) ? 'stop' : to === 'In progress' && from === 'Fulfilled' ? 'back' : undefined),
  stepLabel: (from, to) => (to === 'In progress' ? (from === 'Fulfilled' ? 'Dispute' : 'Take on') : {
    Approved: 'Approve', Rejected: 'Reject', Cancelled: 'Cancel the request', Fulfilled: 'Mark fulfilled', Closed: 'Confirm the closure',
  }[to]),
}

/** REQ-20 : choix du modèle à la création (modèles actifs du catalogue). */
export const catalogField = items => ({
  key: 'catalogItemId', label: 'Catalogue template', type: 'select', numeric: true, onlyCreate: true,
  options: items.map(i => ({ value: i.id, label: i.requiresApproval ? i.name : `${i.name} (pre-approved)` })),
})
