import React from 'react'
import { api } from '../../../api'
import { dateTimeFr, calendarFr, todayIso } from '../../../core/fields'
import PartTable from './PartTable'
import useIsLead from '../rights'

const badge = (text, tone) => <span className={'badge t-' + tone}>{text}</span>
const PHASE_TONE = { 'Upcoming': 'new', 'In progress': 'progress', 'Done': 'done' }

/** Phases (cycle en V) ou étapes de gestion (PRINCE2) — PRJ-10, PRJ-20, PRJ-21. */
export function Phases({ project, stages, onChanged }) {
  const lead = useIsLead(project)
  // PRJ-21 : seule l'étape courante (la première non terminée) se valide ; PRJ-07 : plus rien
  // ne se valide sur un projet clôturé ou abandonné.
  const frozen = ['Closed', 'Abandoned'].includes(project.status)
  const approve = (row, reload, rows) => stages && lead && !frozen && row.id === rows.find(x => x.status !== 'Done')?.id && (
    <button className="btn small" onClick={() => api.projects.approveStage(project.id, row.id).then(() => { reload(); onChanged?.() })}
      title="End-of-stage approval: the stage ends and the next one starts">Approve the end of stage</button>)
  return (
    <PartTable project={project} segment="phases" onChanged={onChanged}
      title={stages ? 'Management stages' : 'Phases'}
      hint={stages
        ? 'PRINCE2: only one stage is committed at a time; it ends with the end-of-stage approval of the project manager or a manager.'
        : 'V-model: sequential phases, from specification to go-live.'}
      canWrite={lead} canDelete={lead} actions={approve} empty="No phase."
      fields={[
        { key: 'name', label: 'Name', required: true },
        { key: 'order', label: 'Order', type: 'number' },
        { key: 'plannedStart', label: 'Planned start', type: 'date' },
        { key: 'plannedEnd', label: 'Planned end', type: 'date' },
        { key: 'status', label: 'Status', type: 'select', options: ['Upcoming', 'In progress', ...(stages ? [] : ['Done'])], default: 'Upcoming' },
      ]}
      columns={[
        { h: '#', v: r => r.order },
        { h: stages ? 'Step' : 'Phase', v: r => <b>{r.name}</b> },
        { h: 'Planned', v: r => `${calendarFr(r.plannedStart)} → ${calendarFr(r.plannedEnd)}` },
        { h: 'Status', v: r => <>{badge(r.status, PHASE_TONE[r.status])}{r.approvedAt && <div className="muted small">Validated by {r.approvedBy}, {dateTimeFr(r.approvedAt)}</div>}</> },
      ]} />
  )
}

export function Milestones({ project, onChanged }) {
  const lead = useIsLead(project)
  const today = todayIso()   // ORG-12 : le jour de l'organisation
  return (
    <PartTable project={project} segment="milestones" title="Milestones" onChanged={onChanged}
      hint="Key dates of the project; a milestone passed without being reached is flagged as late."
      canWrite={lead} canDelete={lead} empty="No milestone."
      toForm={r => ({ ...r, achieved: !!r.achievedAt })}
      fields={[
        { key: 'name', label: 'Milestone', required: true },
        { key: 'dueDate', label: 'Due date', type: 'date' },
        { key: 'achieved', label: 'Reached', type: 'checkbox' },
      ]}
      columns={[
        { h: 'Milestone', v: r => <b>{r.name}</b> },
        { h: 'Due date', v: r => calendarFr(r.dueDate) },
        { h: 'State', v: r => r.achievedAt ? badge('Reached', 'done')
          : r.dueDate && r.dueDate.slice(0, 10) < today ? badge('Late', 'bad') : badge('Upcoming', 'new') },
      ]} />
  )
}

const DELIVERABLE_TONE = { 'To produce': 'new', 'In progress': 'progress', 'Delivered': 'wait', 'Validated': 'done' }

/** Livrables — PRJ-11 : seul le chef de projet ou un gestionnaire valide. */
export function Deliverables({ project, onChanged }) {
  const lead = useIsLead(project)
  return (
    <PartTable project={project} segment="deliverables" title="Deliverables" onChanged={onChanged}
      hint="To produce → In progress → Delivered → Validated. Validation falls to the project manager or a manager."
      canWrite canDelete={lead} empty="No deliverable."
      fields={[
        { key: 'name', label: 'Deliverable', required: true },
        { key: 'dueDate', label: 'Due date', type: 'date' },
        { key: 'status', label: 'Status', type: 'select', default: 'To produce',
          options: lead ? ['To produce', 'In progress', 'Delivered', 'Validated'] : ['To produce', 'In progress', 'Delivered'] },
        { key: 'description', label: 'Description', type: 'textarea', rows: 2, full: true },
      ]}
      columns={[
        { h: 'Deliverable', v: r => <b>{r.name}</b> },
        { h: 'Due date', v: r => calendarFr(r.dueDate) },
        { h: 'Status', v: r => <>{badge(r.status, DELIVERABLE_TONE[r.status])}{r.validatedBy && <div className="muted small">by {r.validatedBy}</div>}</> },
      ]} />
  )
}

/** Registre des risques — PRJ-15 : score = probabilité × impact, critique à partir de 15. */
export function Risks({ project, onChanged }) {
  const lead = useIsLead(project)
  const scale = [1, 2, 3, 4, 5].map(n => ({ value: n, label: String(n) }))
  return (
    <PartTable project={project} segment="risks" title="Risk register" onChanged={onChanged}
      hint="Score = probability × impact (1 to 5 each); critical from 15." canWrite canDelete={lead}
      empty="No risk recorded."
      fields={[
        { key: 'title', label: 'Risk', required: true },
        { key: 'probability', label: 'Probability', type: 'select', options: scale, numeric: true, default: 3 },
        { key: 'impact', label: 'Impact', type: 'select', options: scale, numeric: true, default: 3 },
        { key: 'response', label: 'Response', type: 'select', options: ['Avoid', 'Reduce', 'Transfer', 'Share', 'Accept'], default: 'Reduce' },
        { key: 'ownerDisplayName', label: 'Owner' },
        { key: 'status', label: 'Status', type: 'select', options: ['Open', 'Closed'], default: 'Open' },
        { key: 'description', label: 'Description and response plan', type: 'textarea', rows: 2, full: true },
      ]}
      columns={[
        { h: 'Risk', v: r => <b>{r.title}</b> },
        { h: 'Score', v: r => <span title={`Probability ${r.probability} × impact ${r.impact}`}>
          {r.score >= 15 && r.status === 'Open' ? badge(`${r.score} critique`, 'bad') : r.score}</span> },
        { h: 'Response', v: r => r.response },
        { h: 'Owner', v: r => r.ownerDisplayName || '—' },
        { h: 'Status', v: r => badge(r.status, r.status === 'Open' ? 'progress' : 'closed') },
      ]} />
  )
}

/** Registre des incidents projet (PRINCE2 « issues ») — distincts des incidents ITIL. */
export function Issues({ project, onChanged }) {
  const lead = useIsLead(project)
  return (
    <PartTable project={project} segment="issues" title="Project issue register" onChanged={onChanged}
      hint="Requests for change, off-specifications, problems or concerns of the project — not to be confused with service incidents. Closing requires a resolution."
      canWrite canDelete={lead} empty="No project issue."
      fields={[
        { key: 'title', label: 'Title', required: true },
        { key: 'type', label: 'Type', type: 'select', options: ['Request for change', 'Off-specification', 'Problem or concern'], default: 'Problem or concern' },
        { key: 'severity', label: 'Severity', type: 'select', options: ['Low', 'Medium', 'High'], default: 'Medium' },
        { key: 'status', label: 'Status', type: 'select', options: ['Open', 'In progress', 'Closed'], default: 'Open' },
        { key: 'description', label: 'Description', type: 'textarea', rows: 2, full: true },
        { key: 'resolution', label: 'Resolution', type: 'textarea', rows: 2, full: true, create: false },
      ]}
      columns={[
        { h: 'Title', v: r => <b>{r.title}</b> },
        { h: 'Type', v: r => r.type },
        { h: 'Severity', v: r => r.severity },
        { h: 'Status', v: r => badge(r.status, r.status === 'Closed' ? 'closed' : 'progress') },
      ]} />
  )
}
