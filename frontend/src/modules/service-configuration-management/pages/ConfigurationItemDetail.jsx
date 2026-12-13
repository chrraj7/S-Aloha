import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, getUser } from '../../../api'
import { dateFr, dateTimeFr } from '../../../core/fields'
import RecordDetail from '../../../core/components/RecordDetail'
import useManagerOn from '../../../core/useManagerOn'
import useManagesPerimeter from '../../../core/useManagesPerimeter'
import { ciConfig, RELATION_TYPES } from '../config'
import { Sources, StagingBadge } from '../components/Discovery'
import { useFeatures } from '../../../core/features'
import Proposals from '../../../core/components/Proposals'
import Notice from '../../../core/components/Notice'
import Reconstruction from '../components/Reconstruction'
import DataTable from '../../../core/components/DataTable'

/** CI dependencies: outgoing relationships (this CI → other) and incoming ones (other → this CI). */
function Relations({ ci, onChanged }) {
  const [type, setType] = useState(RELATION_TYPES[0])
  const [reference, setReference] = useState('')
  const [error, setError] = useState('')
  const add = () => api.configurationItems.addRelation(ci.id, { targetReference: reference, type })
    .then(() => { setReference(''); setError(''); onChanged() }).catch(e => setError(e.message))
  const remove = id => api.configurationItems.removeRelation(id).then(onChanged).catch(e => setError(e.message))

  const rows = [
    ...ci.outgoing.map(r => ({ id: r.id, text: `${ci.title} ${r.type.toLowerCase()}`, other: r.target })),
    ...ci.incoming.map(r => ({ id: r.id, text: `${r.type.toLowerCase()} ${ci.title}`, other: r.source, before: true })),
  ]
  return (
    <div className="card">
      <h3 className="card-title">Relations ({rows.length})</h3>
      {error && <Notice tone="error">{error}</Notice>}
      {rows.length > 0 && (
        <DataTable wrap={false} cards={false} headless className="ci-relations" rows={rows} columns={[
          { h: 'Relation', v: r => {
            const other = <Link to={'/configuration/' + r.other.id}><b>{r.other.reference}</b> {r.other.title}</Link>
            return r.before ? <>{other} {r.text}</> : <>{r.text} {other}</>
          } },
          { h: 'Remove', style: { textAlign: 'right' }, v: r => (
            <button className="btn ghost small danger" onClick={() => remove(r.id)} title="Remove the relationship"
              aria-label={`Remove the relationship with ${r.other.reference}`}>×</button>) },
        ]} />
      )}
      <div className="ci-relation-add">
        <select className="ci-relation-type" value={type} onChange={e => setType(e.target.value)}>
          {RELATION_TYPES.map(t => <option key={t}>{t}</option>)}
        </select>
        <input className="ci-relation-target" value={reference} onChange={e => setReference(e.target.value)}
          placeholder="Target CI, e.g. CI-2026-0002" />
        <button className="btn ghost" onClick={add} disabled={!reference}>Add</button>
      </div>
    </div>
  )
}

/** A column of the impact view: CIs reached, indented according to their distance. */
function ImpactList({ title, hint, nodes }) {
  return (
    <div>
      <h4 className="subsection-title">{title} ({nodes.length})</h4>
      <p className="impact-hint">{hint}</p>
      {nodes.length === 0 && <p className="secondary small">None.</p>}
      {nodes.map(n => (
        <div key={n.id} className="impact-node" style={{ paddingLeft: (n.depth - 1) * 18 }}>
          <Link to={'/configuration/' + n.id}><b>{n.reference}</b> {n.title}</Link>
          <span className="impact-meta"> — {n.ciType}, {n.status} · {n.relation.toLowerCase()} {n.via.reference}</span>
        </div>
      ))}
    </div>
  )
}

/** Transitive impact view: what fails if this CI fails (downstream), what it depends on (upstream). */
function Impact({ ci }) {
  const [impact, setImpact] = useState(null)
  const [error, setError] = useState('')
  useEffect(() => { api.configurationItems.impact(ci.id).then(setImpact).catch(e => setError(e.message)) }, [ci])
  return (
    <div className="card gap-above">
      <h3 className="card-title">Impact</h3>
      {/* CAR-06: the same view, drawn in three tiers. */}
      <p className="impact-map-link"><Link to={`/configuration/map?ci=${ci.id}`}>See on the map</Link></p>
      {error && <Notice tone="error">{error}</Notice>}
      {impact && (
        <>
          <div className="row2">
            <ImpactList title="Downstream" hint="Affected if this CI fails." nodes={impact.downstream} />
            <ImpactList title="Upstream" hint="What this CI depends on." nodes={impact.upstream} />
          </div>
          <ServicesTouched services={impact.services} />
        </>
      )}
    </div>
  )
}

/** CFG-21: catalogue services affected (supported by this CI or by a downstream CI). */
export function ServicesTouched({ services }) {
  return (
    <div className="services-touched">
      <h4 className="subsection-title">Affected services ({services.length})</h4>
      <p className="impact-hint">
        Services supported by this CI or by a downstream CI (CI ↔ service links, Links tab).</p>
      {services.length === 0 && <p className="secondary small">None.</p>}
      {services.map(s => (
        <div key={s.id} className="impact-node">
          <Link to={'/services/' + s.id}><b>{s.reference}</b> {s.title}</Link>
          <span className="impact-meta"> — {s.status}{s.ownerDisplayName && ` · ${s.ownerDisplayName}`}</span>
        </div>
      ))}
    </div>
  )
}

/**
 * CFG-16: attributes specific to the CI type (CPU, memory, version, vendor…). Saving
 * sends back the whole record with its attributes; the API checks the keys, the numbers and the addresses.
 */
export function Attributes({ ci, onSaved }) {
  const [types, setTypes] = useState(null)
  const [f, setF] = useState(null)
  const [error, setError] = useState('')
  useEffect(() => { api.configurationItems.attributeTypes().then(setTypes).catch(() => setTypes({})) }, [])
  const defined = types?.[ci.ciType] ?? []
  if (!types || defined.length === 0) return null
  const save = () => api.configurationItems.update(ci.id, { ...ci, attributes: f })
    .then(() => { setF(null); setError(''); onSaved() }).catch(e => setError(e.message))
  return (
    <div className="card gap-above" aria-label="Attributes">
      <h3 className="card-title">Attributes ({ci.ciType})</h3>
      {error && <Notice tone="error">{error}</Notice>}
      {f ? <>
        <div className="row3">{defined.map(a => (
          <div className="field" key={a.key}><label htmlFor={'attr-' + a.key}>{a.label}</label>
            <input id={'attr-' + a.key} value={f[a.key] ?? ''} inputMode={a.kind === 'number' ? 'decimal' : undefined}
              type={a.kind === 'url' ? 'url' : 'text'} onChange={e => setF({ ...f, [a.key]: e.target.value })} /></div>))}
        </div>
        <button className="btn" onClick={save}>Save</button>{' '}
        <button className="btn ghost" onClick={() => setF(null)}>Cancel</button>
      </> : <>
        <dl className="small inline-pairs">{defined.filter(a => ci.attributes?.[a.key]).map(a => (
          <div key={a.key}><dt className="muted">{a.label}: </dt><dd>{ci.attributes[a.key]}</dd></div>))}
        </dl>
        {!defined.some(a => ci.attributes?.[a.key]) && <p className="muted small">No attribute filled in.</p>}
        <button className="btn ghost small" onClick={() => setF({ ...(ci.attributes ?? {}) })}>Edit the attributes</button>
      </>}
    </div>
  )
}

/** CFG-15: the owner (or a manager) attests that the record is accurate. */
export function Verification({ ci, onSaved }) {
  const [msg, setMsg] = useState(null)
  const user = getUser()
  // PER-06: manager of the CI's perimeter, like the API's `IsManager`.
  const isManager = useManagerOn(ci.perimeterId)
  const can = isManager || ci.ownerType === 'Group'
    || (ci.ownerId ?? '').toLowerCase() === (user?.username ?? '').toLowerCase()
  const verify = () => api.configurationItems.verify(ci.id)
    .then(() => { setMsg({ ok: true, text: 'Record attested accurate.' }); onSaved() }).catch(e => setMsg({ ok: false, text: e.message }))
  return (
    <div className="card gap-above">
      <h3 className="card-title tight">Verification</h3>
      <Notice msg={msg} />
      <p className="small para-gap">
        {ci.lastVerifiedAt ? `Verified on ${dateFr(ci.lastVerifiedAt)} by ${ci.lastVerifiedBy}.` : 'Never verified.'}
        {' '}A CI in service not verified for 12 months is flagged to its owner.</p>
      {can && <button className="btn ghost" onClick={verify}>Attest that the record is accurate</button>}
    </div>
  )
}

/**
 * CFG-40: discovery assets reconciled with this CI (managers) — where its
 * technical identification comes from, and when it was last seen.
 */
export function DiscoveryTrace({ ci }) {
  const [assets, setAssets] = useState([])
  // The staging area is filtered on the managed perimeters: manager of at least one, like the API.
  const isManager = useManagesPerimeter()
  useEffect(() => {
    if (isManager) api.discovery.staging.list({ ci: ci.id }).then(setAssets).catch(() => setAssets([]))
  }, [ci.id, isManager])
  if (assets.length === 0) return null
  return (
    <div className="card gap-above">
      <h3 className="card-title">Discovery</h3>
      <ul className="plain-list">
        {assets.map(a => (
          <li key={a.id}>
            <Link to={'/configuration/staging/' + a.id}><b>{a.hostname ?? a.ipAddress}</b></Link>{' '}
            <StagingBadge status={a.status} />
            <span className="muted"> — <Sources value={a.sources} />, seen on {dateTimeFr(a.lastSeenAt)}</span>
          </li>))}
      </ul>
    </div>
  )
}

export default function ConfigurationItemDetail() {
  // CMA-03: the proposals panel, with the Assisted CMDB enabled only (OPT-04).
  const assisted = useFeatures().has('assisted-cmdb')
  return (
    // F15, finding 57: the Assisted CMDB proposals above the form.
    <RecordDetail config={ciConfig} urgent={(r, reload) => assisted && <Proposals config={ciConfig} record={r} reload={reload} title="Assisted CMDB proposals" />} tab={[{
      label: 'Relationships and impact',
      render: (r, reload) => <><Relations ci={r} onChanged={reload} /><Impact ci={r} /></>
    }, {
      // CAR-15, CAR-17: rebuild sheet and restoration tests.
      label: 'Rebuild',
      render: r => <Reconstruction ci={r} />
    }]}
    // F15, finding 56: verification and discovery go with the record, in its context column.
    aside={(r, reload) => <><Verification ci={r} onSaved={reload} /><DiscoveryTrace ci={r} /></>}>
      {(r, reload) => <Attributes ci={r} onSaved={reload} />}
    </RecordDetail>
  )
}
