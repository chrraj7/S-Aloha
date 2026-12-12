import React, { useEffect, useState } from 'react'
import { api } from '../../../api'
import { toForm, toPayload } from '../../../core/components/RecordForm'
import RecordForm from '../../../core/components/RecordForm'
import { COMPONENTS, componentsOf, projectConfig } from '../config'
import useIsLead from '../rights'
import Notice from '../../../core/components/Notice'
import { calendarFr } from '../../../core/fields'

/** Corps complet du projet, avec des changements : l'API remplace l'enregistrement. */
export const projectDto = (r, patch = {}) => ({
  ...projectConfig.keep(r), ...toPayload(projectConfig.fields, toForm(projectConfig.fields, r)), status: r.status, ...patch,
})

const TOLERANCE_TONE = { 'On target': 'done', 'To watch': 'wait', 'Out of tolerance': 'bad', 'Not applicable': 'closed' }

/**
 * Synthèse du projet (PRJ-30 à PRJ-33), sous ses informations, et choix des
 * composants d'un projet hybride (PRJ-03), par le chef de projet.
 */
export default function Overview({ project, onChanged }) {
  const [s, setS] = useState(null)
  const [msg, setMsg] = useState('')
  const comps = componentsOf(project)
  useEffect(() => { api.projects.summary(project.id).then(setS).catch(() => setS(null)) }, [project])
  const lead = useIsLead(project)
  const frozen = ['Closed', 'Abandoned'].includes(project.status)
  const toggle = (id) => {
    const next = comps.includes(id) ? comps.filter(c => c !== id) : [...comps, id]
    if (next.length === 0) { setMsg('A hybrid project keeps at least one component.'); return }
    api.projects.update(project.id, projectDto(project, { components: next })).then(() => { setMsg(''); onChanged() }).catch(e => setMsg(e.message))
  }
  return (
    <>
      {s && (
        <div className="card gap-above">
          <h3 className="heading-spaced">Summary</h3>
          <div className="kpi-row">
            <div className="kpi"><div className="l">Schedule</div><span className={'badge t-' + TOLERANCE_TONE[s.tolerances.time]}>{s.tolerances.time}</span></div>
            <div className="kpi"><div className="l">Cost</div><span className={'badge t-' + TOLERANCE_TONE[s.tolerances.cost]}>{s.tolerances.cost}</span></div>
            {/* PRJ-22 : date de fin prévue et sa position par rapport à la tolérance de délai. */}
            {s.forecast && <div className="kpi" title={s.forecast.basis}>
              <div className="n">{calendarFr(s.forecast.date)}</div>
              <div className="l">Forecast end ({s.forecast.method.toLowerCase()}){' '}
                {s.forecast.date && <span className={'badge t-' + TOLERANCE_TONE[s.forecast.tolerance]}>{s.forecast.tolerance}</span>}</div></div>}
            {(comps.includes('phases') || comps.includes('stages')) &&
              <div className="kpi"><div className="n">{s.phases.done}/{s.phases.total}</div><div className="l">{comps.includes('stages') ? 'Steps' : 'Phases'} done{s.phases.current && ` · in progress: ${s.phases.current}`}</div></div>}
            {comps.includes('backlog') &&
              <div className="kpi"><div className="n">{s.workItems.pointsDone}/{s.workItems.points}</div><div className="l">Points done ({s.workItems.done}/{s.workItems.total} items)</div></div>}
            {comps.includes('deliverables') &&
              <div className="kpi"><div className="n">{s.deliverables.validated}/{s.deliverables.total}</div><div className="l">Approved deliverables</div></div>}
            {comps.includes('milestones') &&
              <div className="kpi"><div className="n">{s.milestones.achieved}/{s.milestones.total}</div><div className="l">Milestones reached{s.milestones.late > 0 && ` · ${s.milestones.late} late`}</div></div>}
            {comps.includes('risks') &&
              <div className="kpi"><div className="n">{s.risks.open}</div><div className="l">Open risks{s.risks.critical > 0 && ` · ${s.risks.critical} critique(s)`}</div></div>}
            {comps.includes('issues') &&
              <div className="kpi"><div className="n">{s.openIssues}</div><div className="l">Open project issues</div></div>}
          </div>
        </div>
      )}
      {project.method === 'Hybrid' && (
        <div className="card gap-above">
          <h3 className="heading-tight">Components of the hybrid project</h3>
          <p className="muted small para-gap">Each component adds its tab. Switching a component off hides its data without deleting it.</p>
          {msg && <Notice tone="error">{msg}</Notice>}
          <div className="component-grid">
            {COMPONENTS.map(c => (
              <label key={c.id} className="component-choice">
                <input type="checkbox" checked={comps.includes(c.id)} disabled={!lead || frozen} onChange={() => toggle(c.id)} />
                <span><b>{c.label}</b><small className="muted">{c.hint}</small></span>
              </label>))}
          </div>
        </div>
      )}
    </>
  )
}

const CASE_FIELDS = [
  { key: 'justification', label: 'Business justification', type: 'textarea', rows: 3, full: true,
    placeholder: 'Why this project? Required to start a PRINCE2 project.' },
  { key: 'expectedBenefits', label: 'Expected benefits', type: 'textarea', rows: 2, full: true },
  { key: 'expectedCosts', label: 'Costs and timescales', type: 'textarea', rows: 2, full: true },
  { key: 'majorRisks', label: 'Major risks', type: 'textarea', rows: 2, full: true },
]
const TOLERANCE_FIELDS = [
  { key: 'toleranceDays', label: 'Schedule tolerance (days)', type: 'number' },
  { key: 'toleranceCostPercent', label: 'Cost tolerance (%)', type: 'number' },
  { key: 'toleranceScope', label: 'Scope tolerance', full: true },
  { key: 'toleranceQuality', label: 'Quality tolerance', full: true },
]

/** Business case (PRJ-06) et tolérances (PRJ-31, PRJ-32), modifiés par le chef de projet. */
export function BusinessCase({ project, onChanged }) {
  const comps = componentsOf(project)
  const fields = [...(comps.includes('business-case') ? CASE_FIELDS : []), ...(comps.includes('tolerances') ? TOLERANCE_FIELDS : [])]
  const [f, setF] = useState(() => toForm(fields, project))
  const [msg, setMsg] = useState(null)
  const lead = useIsLead(project)
  const readOnly = !lead || ['Closed', 'Abandoned'].includes(project.status)
  const save = () => api.projects.update(project.id, projectDto(project, toPayload(fields, f)))
    .then(() => { setMsg({ ok: true, text: 'Saved.' }); onChanged() }).catch(e => setMsg({ ok: false, text: e.message }))
  return (
    <div className="card">
      <h3 className="heading-tight">{comps.includes('business-case') ? 'Business case' : 'Tolerances'}</h3>
      <p className="muted small tab-intro">
        {comps.includes('tolerances') && 'Beyond the schedule and cost tolerances, the summary flags the project “Out of tolerance”: the project manager raises an exception. '}
        {readOnly && 'Read-only: reserved for the project manager and managers.'}</p>
      <Notice msg={msg} />
      <RecordForm fields={fields} form={f} onChange={patch => setF(prev => ({ ...prev, ...patch }))} disabled={readOnly} />
      {!readOnly && <button className="btn" onClick={save}>Save</button>}
    </div>
  )
}
