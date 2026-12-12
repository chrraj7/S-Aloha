import React from 'react'
import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateFr } from '../../core/fields'

// Gestion des problèmes (ITIL) : réduire la probabilité et l'impact des incidents en
// identifiant leurs causes et en gérant les contournements et les erreurs connues.

/** Codes de clôture (PRB-13) selon le statut d'origine ; une transition forcée les admet tous. */
export const CLOSURE_CODES = ['Fixed', 'Known error accepted', 'Duplicate', 'Not pursued']
const CLOSURE_FROM = { Resolved: ['Fixed'], 'Known error': ['Known error accepted'], New: ['Duplicate', 'Not pursued'] }
const DONE = ['Resolved', 'Closed']

/** Nombre d'actions correctives d'un problème, et combien sont en retard, en toutes lettres. */
export function ActionsCount({ total, overdue }) {
  if (!total) return '—'
  return <>{total}{overdue > 0 && <span className="badge t-bad trailing">of which {overdue} late</span>}</>
}

/**
 * F15, constat 53 : la fiche d'un problème rejoint la fiche commune (onglets communs, pièces
 * jointes comprises) et sa forme cible : en-tête d'action, blocs en lecture.
 */
export const problemConfig = {
  title: 'Problems', sub: 'Look for the cause of recurring incidents; follow known errors and their corrective actions.',
  api: api.problems, basePath: '/problems', linkType: 'problem',
  // F15, constat 18 : le registre commun (filtres et page dans l'adresse, lignes en liens).
  createLabel: '+ Report a problem', createTitle: 'Report a problem',
  empty: 'No problem to display.', ownerLabel: 'That I manage',
  searchPlaceholder: 'Title or reference',
  // PER-06 : qualifier le problème revient au gestionnaire de son périmètre.
  managerOnly: true,
  statuses: [
    { value: 'New', tone: 'new' }, { value: 'Under analysis', tone: 'progress' }, { value: 'Known error', tone: 'wait' },
    { value: 'Resolved', tone: 'done' }, { value: 'Closed', tone: 'closed' },
  ],
  fields: [
    titleField('Title', 'E.g.: Recurring latency on the ERP at month end'),
    descriptionField('Description', 'Observed symptoms, linked incidents, affected scope…'),
    { key: 'impact', label: 'Impact', type: 'select', options: ['Low', 'Medium', 'High'], required: true, default: 'Medium' },
    { key: 'urgency', label: 'Urgency', type: 'select', options: ['Low', 'Medium', 'High'], required: true, default: 'Medium' },
    { key: 'category', label: 'Category', placeholder: 'Network, Server, Application…' },
    { key: 'source', label: 'Source', type: 'select', required: true, default: 'Reactive',
      options: [{ value: 'Reactive', label: 'Reactive — from incidents' }, { value: 'Proactive', label: 'Proactive — trend, risk analysis' }] },
    { key: 'affectedService', label: 'Affected service' },
    // PRB-21 : le gestionnaire du problème ; vide, l'API désigne le gestionnaire qui enregistre.
    ownerField('Problem manager'),
    { key: 'knownErrorWorkaround', create: false, label: 'Workaround (known error)', type: 'textarea', rows: 2, requiredIn: ['Known error'],
      placeholder: 'Documented workaround if the problem becomes a known error.' },
    { key: 'rootCause', create: false, label: 'Validated root cause', type: 'textarea', rows: 2, requiredIn: ['Resolved'],
      placeholder: 'Filled in at the end of the analysis. Required to resolve.' },
    // PRB-10 : rouvrir un problème résolu ou clos exige un motif ; il reste affiché jusqu'à la résolution suivante.
    { key: 'reopenReason', create: false, label: 'Reopening reason', type: 'textarea', rows: 2, requiredIn: ['Under analysis'],
      when: (f, r) => !!f.reopenReason || (DONE.includes(r?.status) && f.status === 'Under analysis'),
      placeholder: 'Recurrence observed, ineffective fix…' },
    { key: 'closureCode', create: false, label: 'Closure code', type: 'select', requiredIn: ['Closed'], when: f => f.status === 'Closed' || !!f.closureCode,
      options: (f, r) => (!r || r.status === 'Closed' ? CLOSURE_CODES : CLOSURE_FROM[r.status] ?? CLOSURE_CODES) },
  ],
  // Sans lui, l'API efface l'ancien service saisi en texte (avant le catalogue).
  keep: r => ({ affectedService: r.affectedService }),
  columns: [
    { h: 'Priority', sort: 'priority', v: r => <span className={'badge ' + r.priority}>{r.priority}</span> },
    { h: 'Category', fold: true, v: r => r.category || '—' },
    { h: 'Manager', fold: true, v: r => r.ownerDisplayName || '—' },
    // Constat 19 : le nombre d'actions dit combien sont en retard.
    { h: 'Actions', v: r => <ActionsCount total={r.actionsCount} overdue={r.overdueActionsCount} /> },
  ],
  badges: r => <span className={'badge ' + r.priority}>{r.priority}</span>,
  meta: r => [r.resolvedAt && `Resolved on ${dateFr(r.resolvedAt)}`, r.closureCode && `Closure: ${r.closureCode}`,
    r.ownerDisplayName && `Manager: ${r.ownerDisplayName}`],
  blocks: [
    { title: 'Description', fields: ['title', 'description'] },
    { title: 'Classification', fields: ['impact', 'urgency', 'category', 'source', 'affectedService', 'serviceId'] },
    { title: 'Management', fields: ['ownerId'] },
    { title: 'Cause and workaround', fields: ['rootCause', 'knownErrorWorkaround'] },
    { title: 'Closure', fields: ['reopenReason', 'closureCode'] },
  ],
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => (to === 'Closed' && from === 'New' ? 'stop' : to === 'Under analysis' && DONE.includes(from) ? 'back' : undefined),
  stepLabel: (from, to) => (to === 'Under analysis' ? (DONE.includes(from) ? 'Reopen' : 'Analyser')
    : { 'Known error': 'Declare known error', Resolved: 'Resolve', Closed: 'Close' }[to]),
  help: 'Reactive: linked to at least one incident before the analysis. Known error: a documented workaround. Resolved: the root cause validated, and the corrective actions completed or cancelled (for a known error, at least one completed). Closed: a closure code depending on the origin; a duplicate is linked to the problem kept. Reopening is justified.',
  linkHint: 'Originating incidents, fixing change, known error article…',
}
