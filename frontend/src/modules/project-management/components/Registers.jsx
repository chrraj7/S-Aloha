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
      title="Validation de fin d'étape : l'étape se termine et la suivante démarre">Valider la fin d'étape</button>)
  return (
    <PartTable project={project} segment="phases" onChanged={onChanged}
      title={stages ? 'Étapes de gestion' : 'Phases'}
      hint={stages
        ? 'PRINCE2 : on n\'engage qu\'une étape à la fois ; elle se termine par la validation de fin d\'étape du chef de projet ou d\'un gestionnaire.'
        : 'V-model : phases séquentielles, de la spécification à la mise en production.'}
      canWrite={lead} canDelete={lead} actions={approve} empty="Aucune phase."
      fields={[
        { key: 'name', label: 'Nom', required: true },
        { key: 'order', label: 'Ordre', type: 'number' },
        { key: 'plannedStart', label: 'Début prévu', type: 'date' },
        { key: 'plannedEnd', label: 'Fin prévue', type: 'date' },
        { key: 'status', label: 'Statut', type: 'select', options: ['Upcoming', 'In progress', ...(stages ? [] : ['Done'])], default: 'Upcoming' },
      ]}
      columns={[
        { h: '#', v: r => r.order },
        { h: stages ? 'Step' : 'Phase', v: r => <b>{r.name}</b> },
        { h: 'Prévu', v: r => `${calendarFr(r.plannedStart)} → ${calendarFr(r.plannedEnd)}` },
        { h: 'Statut', v: r => <>{badge(r.status, PHASE_TONE[r.status])}{r.approvedAt && <div className="muted small">Validée par {r.approvedBy}, {dateTimeFr(r.approvedAt)}</div>}</> },
      ]} />
  )
}

export function Milestones({ project, onChanged }) {
  const lead = useIsLead(project)
  const today = todayIso()   // ORG-12 : le jour de l'organisation
  return (
    <PartTable project={project} segment="milestones" title="Jalons" onChanged={onChanged}
      hint="Échéances clés du projet ; un jalon dépassé sans être atteint est signalé en retard."
      canWrite={lead} canDelete={lead} empty="Aucun jalon."
      toForm={r => ({ ...r, achieved: !!r.achievedAt })}
      fields={[
        { key: 'name', label: 'Jalon', required: true },
        { key: 'dueDate', label: 'Échéance', type: 'date' },
        { key: 'achieved', label: 'Atteint', type: 'checkbox' },
      ]}
      columns={[
        { h: 'Jalon', v: r => <b>{r.name}</b> },
        { h: 'Échéance', v: r => calendarFr(r.dueDate) },
        { h: 'État', v: r => r.achievedAt ? badge('Atteint', 'done')
          : r.dueDate && r.dueDate.slice(0, 10) < today ? badge('En retard', 'bad') : badge('Upcoming', 'new') },
      ]} />
  )
}

const DELIVERABLE_TONE = { 'To produce': 'new', 'In progress': 'progress', 'Delivered': 'wait', 'Validated': 'done' }

/** Livrables — PRJ-11 : seul le chef de projet ou un gestionnaire valide. */
export function Deliverables({ project, onChanged }) {
  const lead = useIsLead(project)
  return (
    <PartTable project={project} segment="deliverables" title="Livrables" onChanged={onChanged}
      hint="À produire → En cours → Livré → Validé. La validation revient au chef de projet ou à un gestionnaire."
      canWrite canDelete={lead} empty="Aucun livrable."
      fields={[
        { key: 'name', label: 'Livrable', required: true },
        { key: 'dueDate', label: 'Échéance', type: 'date' },
        { key: 'status', label: 'Statut', type: 'select', default: 'To produce',
          options: lead ? ['To produce', 'In progress', 'Delivered', 'Validated'] : ['To produce', 'In progress', 'Delivered'] },
        { key: 'description', label: 'Description', type: 'textarea', rows: 2, full: true },
      ]}
      columns={[
        { h: 'Livrable', v: r => <b>{r.name}</b> },
        { h: 'Échéance', v: r => calendarFr(r.dueDate) },
        { h: 'Statut', v: r => <>{badge(r.status, DELIVERABLE_TONE[r.status])}{r.validatedBy && <div className="muted small">par {r.validatedBy}</div>}</> },
      ]} />
  )
}

/** Registre des risques — PRJ-15 : score = probabilité × impact, critique à partir de 15. */
export function Risks({ project, onChanged }) {
  const lead = useIsLead(project)
  const scale = [1, 2, 3, 4, 5].map(n => ({ value: n, label: String(n) }))
  return (
    <PartTable project={project} segment="risks" title="Registre des risques" onChanged={onChanged}
      hint="Score = probabilité × impact (1 à 5 chacun) ; critique à partir de 15." canWrite canDelete={lead}
      empty="Aucun risque enregistré."
      fields={[
        { key: 'title', label: 'Risque', required: true },
        { key: 'probability', label: 'Probabilité', type: 'select', options: scale, numeric: true, default: 3 },
        { key: 'impact', label: 'Impact', type: 'select', options: scale, numeric: true, default: 3 },
        { key: 'response', label: 'Réponse', type: 'select', options: ['Avoid', 'Reduce', 'Transfer', 'Share', 'Accept'], default: 'Reduce' },
        { key: 'ownerDisplayName', label: 'Propriétaire' },
        { key: 'status', label: 'Statut', type: 'select', options: ['Open', 'Closed'], default: 'Open' },
        { key: 'description', label: 'Description et plan de réponse', type: 'textarea', rows: 2, full: true },
      ]}
      columns={[
        { h: 'Risque', v: r => <b>{r.title}</b> },
        { h: 'Score', v: r => <span title={`Probabilité ${r.probability} × impact ${r.impact}`}>
          {r.score >= 15 && r.status === 'Open' ? badge(`${r.score} critique`, 'bad') : r.score}</span> },
        { h: 'Réponse', v: r => r.response },
        { h: 'Propriétaire', v: r => r.ownerDisplayName || '—' },
        { h: 'Statut', v: r => badge(r.status, r.status === 'Open' ? 'progress' : 'closed') },
      ]} />
  )
}

/** Registre des incidents projet (PRINCE2 « issues ») — distincts des incidents ITIL. */
export function Issues({ project, onChanged }) {
  const lead = useIsLead(project)
  return (
    <PartTable project={project} segment="issues" title="Registre des incidents projet" onChanged={onChanged}
      hint="Demandes de changement, hors-spécification, problèmes ou préoccupations du projet — à ne pas confondre avec les incidents de service. Clore exige une résolution."
      canWrite canDelete={lead} empty="Aucun incident projet."
      fields={[
        { key: 'title', label: 'Intitulé', required: true },
        { key: 'type', label: 'Type', type: 'select', options: ['Request for change', 'Off-specification', 'Problem or concern'], default: 'Problem or concern' },
        { key: 'severity', label: 'Gravité', type: 'select', options: ['Low', 'Medium', 'High'], default: 'Medium' },
        { key: 'status', label: 'Statut', type: 'select', options: ['Open', 'In progress', 'Closed'], default: 'Open' },
        { key: 'description', label: 'Description', type: 'textarea', rows: 2, full: true },
        { key: 'resolution', label: 'Résolution', type: 'textarea', rows: 2, full: true, create: false },
      ]}
      columns={[
        { h: 'Intitulé', v: r => <b>{r.title}</b> },
        { h: 'Type', v: r => r.type },
        { h: 'Gravité', v: r => r.severity },
        { h: 'Statut', v: r => badge(r.status, r.status === 'Closed' ? 'closed' : 'progress') },
      ]} />
  )
}
