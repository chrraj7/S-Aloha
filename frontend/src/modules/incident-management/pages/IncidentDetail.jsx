import React, { useEffect, useId, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, getUser } from '../../../api'
import { dateTimeFr, timeFr, dayOf, todayIso, fromZonedInput, zoneLabel } from '../../../core/fields'
import { nextDue } from '../../regulatory-notifications/config'
import RecordDetail from '../../../core/components/RecordDetail'
import SimilarCases from '../../../core/components/SimilarCases'
import { incidentConfig } from '../config'
import { useServiceConfig } from '../../../core/useServices'
import { useCategoryConfig } from '../../../core/useCategories'
import usePerimeters from '../../../core/usePerimeters'
import { useFeatures } from '../../../core/features'
import Proposals from '../../../core/components/Proposals'
import { DRAFTING, IncidentKnowledge } from '../../../core/components/AssistedDraft'
import { toForm, toPayload } from '../../../core/components/RecordForm'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import DataTable from '../../../core/components/DataTable'
import StatusBadge from '../../../core/components/StatusBadge'
import { declarationConfig } from '../../regulatory-notifications/config'

const TRIAGE = 'assisted-ticket-triage'
/** TRI-01: triage suggests as long as the incident is New or In progress. */
const TRIAGED = ['New', 'In progress']
const BASIS = { ci: 'linked to the same CI', meaning: 'with close descriptions' }

/** "since 09:12" on the same day (organisation's day, ORG-12), the date and time otherwise. */
const since = d => (dayOf(d) === todayIso() ? timeFr(d) : dateTimeFr(d))

/**
 * TRI-07: "Probable outage" banner for linked incidents of the same perimeter. It offers to attach the incident
 * to the proposed parent (the oldest, or its parent, INC-16) and, to a manager, to declare that parent major
 * (INC-13). Both follow their own rules.
 */
export function OutageBanner({ incident, config, reload }) {
  const [outage, setOutage] = useState(null)
  const [error, setError] = useState('')
  const load = () => Promise.resolve().then(() => api.incidents.triage(incident.id)).then(t => setOutage(t?.outage ?? null)).catch(() => setOutage(null))
  useEffect(() => { load() }, [incident.id, incident.updatedAt])
  if (!outage) return null
  const parent = outage.parent
  const attach = () => api.incidents.setParent(incident.id, parent.reference).then(() => { setError(''); reload(); load() }).catch(e => setError(e.message))
  const declare = () => api.incidents.get(parent.id)
    .then(p => api.incidents.update(p.id, { ...(config.keep?.(p) ?? {}), ...toPayload(config.fields, { ...toForm(config.fields, p), isMajor: true }), status: p.status }))
    .then(() => { setError(''); reload(); load() }).catch(e => setError(e.message))
  return (
    <section className={'card notice gap-above ' + (parent?.isMajor ? 'warn' : 'bad')} role="status" aria-label="Probable outage">
      <h3 className="card-title">Probable outage</h3>
      <p><b>{outage.count} open incidents {outage.service ? `on ${outage.service.title}` : BASIS[outage.basis] ?? 'related'} since {since(outage.since)}</b></p>
      {error && <div className="error" role="alert">{error}</div>}
      <ul className="small">{outage.members.map(m => (
        <li key={m.id}>{m.id === incident.id ? <b>{m.reference}</b> : <Link to={`/incidents/${m.id}`}><b>{m.reference}</b></Link>} {m.title} <StatusBadge statuses={config.statuses} status={m.status} /></li>))}
      </ul>
      <div className="toolbar">
        {parent && parent.id !== incident.id && !incident.parentId && <button className="btn small" onClick={attach}>Attach to {parent.reference}</button>}
        {parent && outage.canDeclareMajor && <button className="btn ghost small" onClick={declare}>Declare {parent.reference} major incident</button>}
      </div>
    </section>
  )
}

/**
 * A recurring incident or one of unknown cause opens a problem, linked to the incident (INC-14),
 * in the incident's perimeter: without it, the API refuses for a user with several
 * perimeters and takes the default perimeter for an Admin (PER-04).
 */
export function OpenProblem({ incident }) {
  const [error, setError] = useState('')
  const nav = useNavigate()
  const open = async () => {
    try {
      const p = await api.problems.create({
        title: incident.title, description: incident.description, impact: incident.impact,
        urgency: incident.urgency, category: incident.category, affectedService: incident.affectedService,
        serviceId: incident.serviceId, perimeterId: incident.perimeterId
      })
      await api.links.create({ fromType: 'incident', fromId: incident.id, toReference: p.reference })
      nav('/problems/' + p.id)
    } catch (e) { setError(e.message) }
  }
  return (
    <div className="card gap-above">
      <h3 className="card-title tight">Underlying cause</h3>
      <p className="card-hint">
        Recurring incident or unknown cause: open a problem to look for the root cause.</p>
      {error && <Notice tone="error">{error}</Notice>}
      <button className="btn ghost" onClick={open}>Open a linked problem</button>
    </div>
  )
}

/**
 * INC-16: incidents of the same outage. A child is attached to a parent by its reference;
 * resolving the parent resolves its children with the same resolution.
 */
export function Family({ incident, reload }) {
  const [family, setFamily] = useState(null)
  const [reference, setReference] = useState('')
  const [error, setError] = useState('')
  useEffect(() => { api.incidents.family(incident.id).then(setFamily).catch(e => setError(e.message)) }, [incident.id, incident.parentId, incident.status])
  if (!family) return null
  const done = ['Resolved', 'Closed'].includes(incident.status)
  const attach = ref => api.incidents.setParent(incident.id, ref).then(() => { setReference(''); setError(''); reload() }).catch(e => setError(e.message))
  const row = i => <li key={i.id}><Link to={`/incidents/${i.id}`}><b>{i.reference}</b></Link> {i.title} <span className="badge">{i.status}</span></li>
  if (!family.parent && family.children.length === 0 && done) return null
  return (
    <section className="card gap-above" aria-label="Same outage">
      <h3 className="card-title">Same outage</h3>
      {error && <Notice tone="error">{error}</Notice>}
      {family.parent && <p className="small">Attached to the parent incident: <Link to={`/incidents/${family.parent.id}`}><b>{family.parent.reference}</b></Link> {family.parent.title}
        {!done && <> <button className="btn ghost small" onClick={() => attach('')}>Detach</button></>}</p>}
      {family.children.length > 0 && <>
        <p className="small">Child incidents, resolved with this one:</p>
        <ul className="small">{family.children.map(row)}</ul>
      </>}
      {!family.parent && family.children.length === 0 && !done && (
        <div className="toolbar">
          {/* Visible label, and an example that does not look like a value already entered. */}
          <label className="inline-field">Reference of the parent incident
            <input value={reference} onChange={e => setReference(e.target.value)} placeholder="E.g.: INC-2026-0042" /></label>
          <button className="btn ghost" onClick={() => attach(reference.trim())} disabled={!reference.trim()}>Attach to this parent incident</button>
        </div>)}
    </section>
  )
}

/**
 * INC-41, INC-42: regulatory qualification of a security incident by a manager,
 * and its notifications (DRG-01). INC-44: significant in the NIS 2 sense → proposed as a major incident.
 */
export function Regulatory({ incident, config, reload }) {
  const fid = useId() // labels tied to their fields (accessibility)
  // PER-06: manager of the incident's perimeter, like the API (ADR-0014 D4: the per-perimeter
  // role takes precedence over the AD role); as long as the list is not loaded, the AD role.
  const here = usePerimeters().find(p => p.id === incident.perimeterId)?.role
  const isManager = ['Admin', 'Manager'].includes(here ?? getUser()?.role)
  const [declarations, setDeclarations] = useState(null)
  const [f, setF] = useState({ nis2Important: '', nis2Reason: '', personalDataBreach: '', personalDataBreachReason: '', awareAt: '' })
  const [msg, setMsg] = useState(null)
  const load = () => api.regulatoryNotifications.list({ incident: incident.id }).then(setDeclarations).catch(e => setMsg({ ok: false, text: e.message }))
  useEffect(() => { load() }, [incident.id, incident.qualifiedAt])
  const set = patch => setF(prev => ({ ...prev, ...patch }))
  const qualify = () => api.incidents.qualify(incident.id, {
    nis2Important: f.nis2Important === 'true', nis2Reason: f.nis2Reason || null,
    personalDataBreach: f.personalDataBreach === 'true', personalDataBreachReason: f.personalDataBreachReason || null,
    awareAt: f.awareAt ? fromZonedInput(f.awareAt) : null,   // ORG-14
  }).then(res => {
    setMsg({ ok: true, text: (res.created.length ? `Notification(s) created: ${res.created.join(', ')}.` : 'Qualification saved, no notification required.')
      + (res.proposeMajor ? ' Significant incident within the meaning of NIS 2: to declare as a major incident.' : '') })
    reload()
  }).catch(e => setMsg({ ok: false, text: e.message }))
  // F15, finding 52: the action, rather than a pointer to the form's checkbox (INC-13, INC-44).
  const declareMajor = () => api.incidents.get(incident.id)
    .then(p => api.incidents.update(p.id, { ...(config.keep?.(p) ?? {}), ...toPayload(config.fields, { ...toForm(config.fields, p), isMajor: true }), status: p.status }))
    .then(() => { setMsg({ ok: true, text: 'Incident declared major.' }); reload() }).catch(e => setMsg({ ok: false, text: e.message }))
  if (!incident.isSecurity) return null
  const ready = f.nis2Important !== '' && f.personalDataBreach !== ''
  return (
    <section className="card gap-above" aria-label="Regulatory notifications">
      <h3 className="card-title">Security incident: regulatory notifications</h3>
      <Notice msg={msg} />
      {incident.qualifiedAt
        ? <p className="small gap-below-sm">
            Qualified by {incident.qualifiedBy} on {dateTimeFr(incident.qualifiedAt)} — NIS 2: {incident.nis2Important ? 'significant incident' : `not significant (${incident.nis2Reason})`};
            RGPD: {incident.personalDataBreach ? 'personal data breach' : `no breach (${incident.personalDataBreachReason})`}.
          </p>
        : <p className="small gap-below-sm">
            To be qualified by a manager within 24 h of awareness: each regime kept creates its notification, with its legal deadlines.
          </p>}
      {isManager && !incident.qualifiedAt && (
        <div className="form-grid">
          <div className="field"><label htmlFor={fid + '-1'}>Significant incident within the meaning of NIS 2?</label>
            <select id={fid + '-1'} value={f.nis2Important} onChange={e => set({ nis2Important: e.target.value })} aria-label="NIS 2">
              <option value="">—</option><option value="true">Yes: notify the ANSSI</option><option value="false">No</option>
            </select></div>
          <div className="field"><label htmlFor={fid + '-2'}>Reason (NIS 2){f.nis2Important === 'false' && ' *'}</label>
            <input id={fid + '-2'} value={f.nis2Reason} onChange={e => set({ nis2Reason: e.target.value })} placeholder="E.g.: no significant impact on the service" /></div>
          <div className="field"><label htmlFor={fid + '-3'}>Personal data breach?</label>
            <select id={fid + '-3'} value={f.personalDataBreach} onChange={e => set({ personalDataBreach: e.target.value })} aria-label="GDPR">
              <option value="">—</option><option value="true">Yes: notify the CNIL</option><option value="false">No</option>
            </select></div>
          <div className="field"><label htmlFor={fid + '-4'}>Reason (GDPR){f.personalDataBreach === 'false' && ' *'}</label>
            <input id={fid + '-4'} value={f.personalDataBreachReason} onChange={e => set({ personalDataBreachReason: e.target.value })} placeholder="E.g.: no personal data concerned" /></div>
          <div className="field"><label htmlFor={fid + '-5'}>Awareness</label>
            <input id={fid + '-5'} type="datetime-local" value={f.awareAt} onChange={e => set({ awareAt: e.target.value })} aria-label="Awareness" />
            <small className="field-hint">{zoneLabel().replace(/^h/, 'H')}. Starting point of the deadlines; by default, the incident's report.</small></div>
        </div>)}
      {isManager && !incident.qualifiedAt && <button className="btn" onClick={qualify} disabled={!ready}>Qualify</button>}
      {isManager && config && incident.nis2Important && !incident.isMajor && (
        <p className="small"><button className="btn small" onClick={declareMajor}>Declare a major incident</button>{' '}
          <span className="muted">Significant within the meaning of NIS 2.</span></p>)}
      {declarations?.length > 0 && (
        <DataTable compact wrap="table-wrap declarations-table" rows={declarations} columns={[
          { h: 'Notification', v: d => <Link to={'/regulatory-notifications/' + d.id}><b>{d.reference}</b></Link> },
          { h: 'Regime', v: d => <>{d.regime} · {d.authority}</> },
          { h: 'Status', v: d => <StatusBadge statuses={declarationConfig.statuses} status={d.status} /> },
          { h: 'Next deadline', v: d => nextDue(d) },
        ]} />)}
    </section>
  )
}

export default function IncidentDetail() {
  const config = useCategoryConfig(useServiceConfig(incidentConfig), 'incident')
  // OPT-04: triage switched off, neither banner nor panel.
  const features = useFeatures()
  const triage = features.has(TRIAGE)
  // RED-02: the "Knowledge" panel, with assisted drafting enabled.
  const drafting = features.has(DRAFTING)
  if (!config) return <Loading page />
  // F15, target record: the probable outage below the header (findings 40, 49); triage, the same outage, the
  // underlying cause and the similar cases in the context column (finding 50); the
  // security and its notifications below the information.
  return <RecordDetail config={config}
    urgent={(r, reload) => triage && <OutageBanner incident={r} config={config} reload={reload} />}
    aside={(r, reload) => <>
      {triage && TRIAGED.includes(r.status) &&
        <Proposals config={config} record={r} reload={reload} title="Assisted triage suggestions" reasonPrefix="Assisted triage: " />}
      <Family incident={r} reload={reload} /><OpenProblem incident={r} /><SimilarCases type="incident" id={r.id} />
    </>}>
    {(r, reload) => <>
      <Regulatory incident={r} config={config} reload={reload} />
      {drafting && <IncidentKnowledge incident={r} config={config} reload={reload} />}
    </>}
  </RecordDetail>
}
