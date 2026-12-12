import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateTimeFr } from '../../core/fields'

// Habilitation des changements (ITIL) : maximiser le nombre de changements
// réussis en évaluant les risques, en autorisant et en gérant le calendrier.
export const changeStatuses = [
  { value: 'Requested', tone: 'new' }, { value: 'Assessed', tone: 'wait' },
  { value: 'Authorised', tone: 'progress', manager: true }, { value: 'Rejected', tone: 'bad', manager: true },
  { value: 'Scheduled', tone: 'progress' }, { value: 'Implemented', tone: 'done' }, { value: 'Closed', tone: 'closed' },
]

/** Statuts de la mise en œuvre : dates réelles et résultat (CHG-14). */
const DONE = ['Implemented', 'Closed']

export const changeConfig = {
  title: 'Changes',
  sub: 'Propose a change, have it authorised and schedule it; follow its implementation.',
  api: api.changes, basePath: '/changes', linkType: 'change',
  createLabel: '+ Request a change', createTitle: 'Request for change',
  empty: 'No change recorded.', ownerLabel: 'Under my responsibility',
  statuses: changeStatuses,
  fields: [
    titleField('Title', 'E.g.: Migration of the file server to the new storage'),
    { key: 'changeType', label: 'Type', type: 'select', options: ['Standard', 'Normal', 'Emergency'], required: true, default: 'Normal' },
    { key: 'risk', label: 'Risk', type: 'select', options: ['Low', 'Medium', 'High'], required: true, default: 'Medium' },
    { key: 'plannedStart', label: 'Planned start', type: 'datetime', requiredIn: ['Scheduled'] },
    { key: 'plannedEnd', label: 'Planned end', type: 'datetime', requiredIn: ['Scheduled'] },
    ownerField('Change owner'),
    descriptionField('Justification and scope'),
    { key: 'implementationPlan', label: 'Implementation plan', type: 'textarea', rows: 3 },
    { key: 'backoutPlan', label: 'Backout plan', type: 'textarea', rows: 3 },
    // CHG-14 : dates réelles (début exigé pour Mis en œuvre, fin pour Clos).
    { key: 'actualStart', label: 'Actual start', type: 'datetime', create: false, requiredIn: ['Implemented'],
      when: f => DONE.includes(f.status) || !!f.actualStart },
    { key: 'actualEnd', label: 'Actual end', type: 'datetime', create: false, requiredIn: ['Closed'], when: f => DONE.includes(f.status) || !!f.actualEnd },
    { key: 'outcome', label: 'Outcome', type: 'select', options: ['Successful', 'Failed'], create: false, when: f => DONE.includes(f.status) || !!f.outcome },
    // CHG-15 : exigée avant de clore un changement urgent ou échoué.
    { key: 'pirNotes', label: 'Post-implementation review', type: 'textarea', rows: 3, create: false, requiredIn: ['Closed'],
      when: f => !!f.pirNotes || (f.status === 'Closed' && (f.changeType === 'Emergency' || f.outcome === 'Failed')),
      placeholder: 'What happened, causes, lessons. Required to close an emergency or failed change.' },
    // CHG-22 : exigé de l'autorité qui autorise un changement en conflit de calendrier.
    { key: 'conflictComment', label: 'Comment on the schedule conflict', type: 'textarea', rows: 2, create: false, managerOnly: true,
      placeholder: 'Required to authorise a change in conflict: why the conflict is acceptable, or how it will be handled.' },
    { key: 'rejectionReason', label: 'Rejection reason', type: 'textarea', rows: 2, create: false, requiredIn: ['Rejected'],
      when: f => f.status === 'Rejected' || !!f.rejectionReason,
      placeholder: 'Required to reject: passed on to the requester.' },
  ],
  // F15, étape 6 : fiche cible.
  blocks: [
    { title: 'Description', fields: ['title', 'description'] },
    { title: 'Assessment', fields: ['changeType', 'risk', 'serviceId', 'implementationPlan', 'backoutPlan'] },
    { title: 'Scheduling', fields: ['ownerId', 'plannedStart', 'plannedEnd'] },
    { title: 'Implementation', fields: ['actualStart', 'actualEnd', 'outcome', 'pirNotes'] },
    { title: 'Decisions', fields: ['conflictComment', 'rejectionReason'] },
  ],
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => ({ Rejected: 'stop', Requested: 'back' }[to]),
  stepLabel: (from, to) => ({
    Requested: 'Send back to requested', Assessed: 'Assess', Authorised: 'Authorise', Rejected: 'Reject', Scheduled: 'Schedule',
    'Implemented': 'Mark implemented', Closed: 'Close',
  }[to]),
  columns: [
    { h: 'Type', v: r => r.changeType },
    { h: 'Risk', fold: true, v: r => r.risk },
    { h: 'Planned start', v: r => <>{dateTimeFr(r.plannedStart)}{r.overrun && <span className="badge t-bad trailing">Overrun</span>}</>},
  ],
  meta: r => [r.authorizedAt && `Authorised by ${r.authorizedBy} on ${dateTimeFr(r.authorizedAt)}`,
    r.overrun && `Overrun: planned end on ${dateTimeFr(r.plannedEnd)}${r.actualEnd ? `, actual end on ${dateTimeFr(r.actualEnd)}` : ''}`,
    // CHG-30, CHG-31 : relance en cours.
    r.followUp && `To follow up: ${r.followUp.toLowerCase()}`],
  help: 'Standard: pre-authorised. Normal and emergency: implementation and backout plans for the assessment, then authorisation by a manager. Scheduled: start and end. A rejection is justified. Changing the type, the risk, the plans or the slot of an authorised change asks for a new authorisation. Standard: created from a standard model, whose plans and risk it takes. Normal with high risk: authorised by the CAB (two managers). Scheduling refused within a freeze period, except emergency. Normal and emergency: at least one linked CI (Links tab) for the assessment; the requester does not authorise their own change. Implemented: actual start; Closed: actual end and outcome, post-implementation review for an emergency or failed change. A change in a schedule conflict is authorised with a comment. Followed up when its planned end passes without implementation, or if it stays implemented more than 2 working days without being closed.',
  linkHint: 'Problem or request at the origin, changed CIs…',
}

/** CHG-26 : choix du modèle standard à la création (obligatoire pour un changement Standard). */
export const standardModelField = models => ({
  key: 'standardModelId', label: 'Standard model (Standard change)', type: 'select', numeric: true, onlyCreate: true,
  options: models.map(m => ({ value: m.id, label: `${m.name} (risk ${m.risk.toLowerCase()})` })),
})
