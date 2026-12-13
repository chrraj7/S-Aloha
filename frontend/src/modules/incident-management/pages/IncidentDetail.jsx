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
/** TRI-01 : le tri suggère tant que l'incident est Nouveau ou En cours. */
const TRIAGED = ['New', 'In progress']
const BASIS = { ci: 'linked to the same CI', meaning: 'with close descriptions' }

/** « depuis 09:12 » le jour même (jour de l'organisation, ORG-12), la date et l'heure sinon. */
const since = d => (dayOf(d) === todayIso() ? timeFr(d) : dateTimeFr(d))

/**
 * TRI-07 : bandeau « Panne probable » des incidents liés d'un même périmètre. Il propose de rattacher l'incident
 * au parent proposé (le plus ancien, ou son parent, INC-16) et, à un gestionnaire, de déclarer ce parent majeur
 * (INC-13). Les deux suivent leurs propres règles.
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
 * Un incident récurrent ou de cause inconnue ouvre un problème, relié à l'incident (INC-14),
 * dans le périmètre de l'incident : sans lui, l'API refuse pour un utilisateur de plusieurs
 * périmètres et prend le périmètre par défaut pour un Admin (PER-04).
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
 * INC-16 : incidents d'une même panne. Un enfant se rattache à un parent par sa référence ;
 * résoudre le parent résout ses enfants avec la même résolution.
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
          {/* Libellé visible, et un exemple qui ne ressemble pas à une valeur déjà saisie. */}
          <label className="inline-field">Reference of the parent incident
            <input value={reference} onChange={e => setReference(e.target.value)} placeholder="E.g.: INC-2026-0042" /></label>
          <button className="btn ghost" onClick={() => attach(reference.trim())} disabled={!reference.trim()}>Attach to this parent incident</button>
        </div>)}
    </section>
  )
}

/**
 * INC-41, INC-42 : qualification réglementaire d'un incident de sécurité par un gestionnaire,
 * et ses déclarations (DRG-01). INC-44 : important au sens NIS 2 → proposé comme incident majeur.
 */
export function Regulatory({ incident, config, reload }) {
  const fid = useId() // libellés associés à leurs champs (accessibilité)
  // PER-06 : gestionnaire du périmètre de l'incident, comme l'API (ADR-0014 D4 : le rôle par
  // périmètre prime sur le rôle AD) ; tant que la liste n'est pas chargée, le rôle AD.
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
  // F15, constat 52 : l'action, plutôt qu'un renvoi à la case du formulaire (INC-13, INC-44).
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
  // OPT-04 : le tri coupé, ni bandeau ni encadré.
  const features = useFeatures()
  const triage = features.has(TRIAGE)
  // RED-02 : l'encadré « Connaissance », la rédaction assistée activée.
  const drafting = features.has(DRAFTING)
  if (!config) return <Loading page />
  // F15, fiche cible : la panne probable sous l'en-tête (constats 40, 49) ; le tri, la même panne, la
  // cause sous-jacente et les cas similaires dans la colonne de contexte (constat 50) ; la
  // sécurité et ses déclarations sous les informations.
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
