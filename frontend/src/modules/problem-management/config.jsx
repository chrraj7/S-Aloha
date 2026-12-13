import React from 'react'
import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateFr } from '../../core/fields'

// Problem management (ITIL): reduce the likelihood and impact of incidents by
// identifying their causes and managing workarounds and known errors.

/** Closure codes (PRB-13) according to the original status; a forced transition accepts them all. */
export const CLOSURE_CODES = ['Fixed', 'Known error accepted', 'Duplicate', 'Not pursued']
const CLOSURE_FROM = { Resolved: ['Fixed'], 'Known error': ['Known error accepted'], New: ['Duplicate', 'Not pursued'] }
const DONE = ['Resolved', 'Closed']

/** Number of corrective actions of a problem, and how many are overdue, spelled out. */
export function ActionsCount({ total, overdue }) {
  if (!total) return '—'
  return <>{total}{overdue > 0 && <span className="badge t-bad trailing">of which {overdue} late</span>}</>
}

/**
 * F15, finding 53: the problem record joins the shared record page (shared tabs, attachments
 * included) and its target form: action header, blocks in reading mode.
 */
export const problemConfig = {
  title: 'Problems', sub: 'Look for the cause of recurring incidents; follow known errors and their corrective actions.',
  api: api.problems, basePath: '/problems', linkType: 'problem',
  // F15, finding 18: the shared register (filters and page in the address, rows as links).
  createLabel: '+ Report a problem', createTitle: 'Report a problem',
  empty: 'No problem to display.', ownerLabel: 'That I manage',
  searchPlaceholder: 'Title or reference',
  // PER-06: qualifying the problem falls to the manager of its perimeter.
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
    // PRB-21: the problem manager; empty, the API designates the manager who saves.
    ownerField('Problem manager'),
    { key: 'knownErrorWorkaround', create: false, label: 'Workaround (known error)', type: 'textarea', rows: 2, requiredIn: ['Known error'],
      placeholder: 'Documented workaround if the problem becomes a known error.' },
    { key: 'rootCause', create: false, label: 'Validated root cause', type: 'textarea', rows: 2, requiredIn: ['Resolved'],
      placeholder: 'Filled in at the end of the analysis. Required to resolve.' },
    // PRB-10: reopening a resolved or closed problem requires a reason; it stays displayed until the next resolution.
    { key: 'reopenReason', create: false, label: 'Reopening reason', type: 'textarea', rows: 2, requiredIn: ['Under analysis'],
      when: (f, r) => !!f.reopenReason || (DONE.includes(r?.status) && f.status === 'Under analysis'),
      placeholder: 'Recurrence observed, ineffective fix…' },
    { key: 'closureCode', create: false, label: 'Closure code', type: 'select', requiredIn: ['Closed'], when: f => f.status === 'Closed' || !!f.closureCode,
      options: (f, r) => (!r || r.status === 'Closed' ? CLOSURE_CODES : CLOSURE_FROM[r.status] ?? CLOSURE_CODES) },
  ],
  // Without it, the API clears the old service entered as text (before the catalogue).
  keep: r => ({ affectedService: r.affectedService }),
  columns: [
    { h: 'Priority', sort: 'priority', v: r => <span className={'badge ' + r.priority}>{r.priority}</span> },
    { h: 'Category', fold: true, v: r => r.category || '—' },
    { h: 'Manager', fold: true, v: r => r.ownerDisplayName || '—' },
    // Finding 19: the number of actions says how many are overdue.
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
  // Intent of the step (main button of the record): a step that stops or goes back is never the filled button.
  stepIntent: (from, to) => (to === 'Closed' && from === 'New' ? 'stop' : to === 'Under analysis' && DONE.includes(from) ? 'back' : undefined),
  stepLabel: (from, to) => (to === 'Under analysis' ? (DONE.includes(from) ? 'Reopen' : 'Analyse')
    : { 'Known error': 'Declare known error', Resolved: 'Resolve', Closed: 'Close' }[to]),
  help: 'Reactive: linked to at least one incident before the analysis. Known error: a documented workaround. Resolved: the root cause validated, and the corrective actions completed or cancelled (for a known error, at least one completed). Closed: a closure code depending on the origin; a duplicate is linked to the problem kept. Reopening is justified.',
  linkHint: 'Originating incidents, fixing change, known error article…',
}
