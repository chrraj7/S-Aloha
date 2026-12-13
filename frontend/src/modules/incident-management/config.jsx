import React from 'react'
import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateTimeFr } from '../../core/fields'
import TriageSuggestions from './TriageSuggestions'

// Gestion des incidents (ITIL) : minimiser l'impact négatif des incidents
// en rétablissant le service normal au plus vite.
/** INC-24 : tonalité de l'état SLA (dépassé, en risque, suspendu En attente…). */
export const SLA_TONE = { 'SLA breached': 't-bad', 'SLA at risk': 't-wait', 'SLA suspended': 't-closed', 'Within SLA': 't-done',
  'SLA met': 't-done', 'SLA missed': 't-bad' }
export const SlaBadge = ({ state }) => (state && state !== 'No SLA' ? <span className={'badge ' + (SLA_TONE[state] ?? '')}>{state}</span> : null)

/** Statuts qui exigent la résolution et son code. */
const RESOLVED = ['Resolved', 'Closed']

/** Mention d'échéance : texte simple tant qu'elle tient, mise en avant une fois dépassée. */
const late = (due, text) => (new Date(due) < new Date() ? { text, tone: 'bad' } : text)

export const incidentConfig = {
  title: 'Incidents',
  sub: 'Report an outage, follow its resolution and its SLA.',
  api: api.incidents, basePath: '/incidents', linkType: 'incident',
  createLabel: '+ Report an incident', createTitle: 'Report an incident',
  empty: 'No incident recorded.', ownerLabel: 'Assigned to me',
  statuses: [
    { value: 'New', tone: 'new' }, { value: 'In progress', tone: 'progress' },
    { value: 'On hold', tone: 'wait' }, { value: 'Resolved', tone: 'done' }, { value: 'Closed', tone: 'closed' },
  ],
  fields: [
    titleField('Title', 'E.g.: Mail unreachable from the Tana site'),
    descriptionField('Description', 'Symptoms, affected users, since when…'),
    { key: 'impact', label: 'Impact', type: 'select', options: ['Low', 'Medium', 'High'], required: true, default: 'Medium' },
    { key: 'urgency', label: 'Urgency', type: 'select', options: ['Low', 'Medium', 'High'], required: true, default: 'Medium' },
    { key: 'category', label: 'Category', placeholder: 'Network, Workstation, Application…' },
    { key: 'affectedService', label: 'Affected service', placeholder: 'E.g.: Mail' },
    // INC-04, INC-05 : canal de signalement et utilisateur affecté (déclarant métier).
    { key: 'channel', label: 'Channel', type: 'select', options: ['Portal', 'Phone', 'Email', 'Monitoring', 'On site'] },
    { key: 'callerId', nameKey: 'callerDisplayName', label: 'Affected user', type: 'person' },
    // INC-06 : la prise en charge (En cours) exige un responsable.
    { ...ownerField('Assigned to'), requiredIn: ['In progress'] },
    // INC-17 : changer de groupe responsable (escalade fonctionnelle) se motive.
    { key: 'escalationReason', label: 'Escalation reason', type: 'textarea', rows: 2, create: false,
      placeholder: 'Required to assign the incident to another group.',
      // F15, constat 47 : seulement quand on change de responsable (ou qu'un motif existe).
      when: (f, r) => !!f.escalationReason || (!!r?.ownerId && f.ownerId !== r.ownerId) },
    { key: 'isMajor', label: 'Severity', type: 'checkbox', checkboxLabel: 'Major incident', managerOnly: true },
    // INC-40 : tout rôle marque un incident de sécurité (cyber), qui peut appeler des déclarations réglementaires.
    { key: 'isSecurity', label: 'Security', type: 'checkbox', checkboxLabel: 'Security (cyber) incident' },
    { key: 'resolution', label: 'Resolution', type: 'textarea', create: false, rows: 3,
      placeholder: 'What restored the service.', requiredIn: RESOLVED,
      when: f => RESOLVED.includes(f.status) || !!f.resolution },
    { key: 'resolutionCode', label: 'Resolution code', type: 'select', create: false, requiredIn: RESOLVED,
      options: ['Fix applied', 'Workaround', 'Resolved without action', 'Not reproducible', 'Duplicate'],
      when: f => RESOLVED.includes(f.status) || !!f.resolutionCode },
    // INC-07 : motif obligatoire pour passer En attente ; l'horloge SLA s'arrête pendant l'attente (INC-22).
    { key: 'onHoldReason', label: 'Hold reason', type: 'select', create: false, requiredIn: ['On hold'],
      options: ['Awaiting user', 'Awaiting supplier', 'Awaiting change'],
      when: f => f.status === 'On hold' || !!f.onHoldReason },
    // INC-11 : rouvrir un incident résolu se motive ; le motif reste affiché ensuite.
    { key: 'reopenReason', label: 'Reopening reason', type: 'textarea', create: false, rows: 2,
      placeholder: 'Why the incident is not resolved.', requiredIn: ['In progress'],
      when: (f, r) => !!f.reopenReason || (RESOLVED.includes(r?.status) && !RESOLVED.includes(f.status)) },
  ],
  // F15, étape 6 : fiche cible — en-tête d'action, informations en lecture par blocs.
  blocks: [
    { title: 'Description', fields: ['title', 'description'] },
    { title: 'Classification', fields: ['impact', 'urgency', 'category', 'affectedService', 'serviceId', 'channel'] },
    { title: 'People', fields: ['callerId', 'ownerId', 'escalationReason'] },
    { title: 'Severity and security', fields: ['isMajor', 'isSecurity'] },
    { title: 'Resolution', fields: ['resolution', 'resolutionCode', 'onHoldReason', 'reopenReason'] },
  ],
  // Constat 38 : une étape porte le nom de ce qu'elle fait, selon d'où l'on part.
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => (to === 'On hold' ? 'stop' : to === 'New' || (to === 'In progress' && RESOLVED.includes(from)) ? 'back' : undefined),
  stepLabel: (from, to) => (to === 'In progress' ? (from === 'On hold' ? 'Take back' : RESOLVED.includes(from) ? 'Reopen' : 'Take on')
    : { 'On hold': 'Put on hold', Resolved: 'Resolve', Closed: 'Close', New: 'Move back to New' }[to]),
  // INC-17 : confier l'incident à un autre groupe, motif compris, sans changer de statut.
  actions: [{ label: 'Escalate…', fields: ['ownerId', 'escalationReason'], when: r => !RESOLVED.includes(r.status),
    intro: 'Assign the incident to another group or another person; the reason is traced.' }],
  // INC-27 : début constaté, saisi par l'API (supervision) et absent du formulaire ; renvoyé
  // tel quel, sans quoi l'enregistrement de la fiche l'efface et l'incident sort du MTTD.
  keep: r => ({ occurredAt: r.occurredAt }),
  columns: [
    { h: 'Priority', sort: 'priority', v: r => <span className={'badge ' + r.priority}>{r.priority}</span> },
    { h: 'Service', fold: true, v: r => r.affectedService || '—' },
    { h: 'SLA', v: r => <SlaBadge state={r.slaState} /> },
    { h: 'Assigned to', fold: true, v: r => r.ownerDisplayName || '—' },
  ],
  badges: r => <>
    <span className={'badge ' + r.priority}>{r.priority}</span>{' '}
    {r.isMajor && <span className="badge t-bad">Major</span>}{' '}
    {r.isSecurity && <span className="badge t-bad">Security</span>}{' '}
    <SlaBadge state={r.slaState} />
  </>,
  // SLM-13, INC-21 : échéances tirées du SLA en vigueur du service.
  // Une échéance dépassée sort du gris de l'en-tête (ton `bad`).
  meta: r => [!r.firstResponseAt && r.responseDueAt && late(r.responseDueAt, `Response expected before ${dateTimeFr(r.responseDueAt)}`),
    r.firstResponseAt && `Taken on on ${dateTimeFr(r.firstResponseAt)}`,
    !r.resolvedAt && r.resolutionDueAt && late(r.resolutionDueAt, `Resolution expected before ${dateTimeFr(r.resolutionDueAt)}`),
    r.resolvedAt && `Resolved on ${dateTimeFr(r.resolvedAt)}`,
    r.reopenCount > 0 && `Reopened ${r.reopenCount} time(s)`,
    r.status === 'On hold' && r.onHoldSince && `On hold since ${dateTimeFr(r.onHoldSince)} (SLA clock suspended)`,
    r.holdFollowUp && 'On hold for more than 5 working days: chase',
    r.heldMinutes > 0 && `Total hold: ${Math.round(r.heldMinutes / 6) / 10} service hours`],
  help: 'Taking on (In progress): an owner. On hold: a reason; the SLA clock stops and resumes on return to In progress. Resolution: description and code; a duplicate is linked to the incident kept (Links tab). Reopening: a reason, within 10 working days. Same outage: attach the incident to a parent; resolving the parent resolves its children. A hold of more than 5 working days goes up to the owner. Major incident: declared by a manager; it is resolved linked to a problem. Assigning the incident to another group is justified.',
  suggestOnTyping: true,
  // TRI-02 : suggestions du tri assisté à la saisie, s'il est activé.
  createExtras: ({ form, merge }) => <TriageSuggestions form={form} merge={merge} />,
  // F15, constat 51 : « c'est la même panne » choisi à la saisie : l'incident créé est rattaché au parent (INC-16).
  afterCreate: (r, form) => (form._parent ? api.incidents.setParent(r.id, form._parent) : null),
  // TRI-09 : les suggestions appliquées à la saisie partent avec la création, pour l'origine et la mesure.
  createOptions: form => (form._triage?.length
    ? { headers: { 'X-S-Aloha-Suggestions': encodeURIComponent(JSON.stringify(form._triage)) } } : undefined),
  linkHint: 'Underlying problem, affected CIs, knowledge article applied…',
}
