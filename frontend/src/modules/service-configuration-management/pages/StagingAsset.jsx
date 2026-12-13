import React, { useEffect, useId, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { api } from '../../../api'
import { dateTimeFr } from '../../../core/fields'
import RecordForm, { toForm, toPayload } from '../../../core/components/RecordForm'
import { ciConfig, HARDWARE_TYPES, RULE_LABELS } from '../config'
import { KeyValues, ScoreMeter, Sources, StagingBadge } from '../components/Discovery'
import { useFeatures } from '../../../core/features'
import Notice from '../../../core/components/Notice'
import { confirmAction } from '../../../core/components/ConfirmDialog'
import Loading from '../../../core/components/Loading'
import DataTable from '../../../core/components/DataTable'

const OPEN = ['To reconcile', 'In conflict']
const COMPARED = [
  ['IP address', 'ipAddress', 'ipAddress'], ['MAC address', 'macAddress', 'macAddress'],
  ['Operating system', 'detectedOs', 'operatingSystem'], ['Vendor', 'vendor', 'vendor'], ['Model', 'model', 'model'],
  ['Serial number', 'serialNumber', 'serialNumber'], ['Location', 'location', 'location'],
]

/** Ce que la découverte a vu de l'équipement. */
function Seen({ asset }) {
  return (
    <section className="card">
      <h3 className="card-title">What discovery saw</h3>
      <KeyValues rows={[
        ['Host name', asset.hostname], ['IP address', asset.ipAddress], ['MAC address', asset.macAddress],
        ['Inferred type', asset.detectedType], ['Operating system', asset.detectedOs], ['Vendor', asset.vendor],
        ['Model', asset.model], ['Serial number', asset.serialNumber], ['Location', asset.location],
        ['Open ports', asset.openPorts],
        ['Banners', asset.banners && <pre className="banners">{asset.banners}</pre>],
        ['Interfaces', asset.interfaces && <pre className="banners">{asset.interfaces}</pre>],
        ['Listening ports', asset.listeningPorts],
        ['Active services', asset.services && <pre className="banners">{asset.services}</pre>],
        ['Sources', <Sources value={asset.sources} />],
        ['Directory', asset.inDirectory ? 'Computer account present' : 'Absent from the directory'],
        ['First detection', dateTimeFr(asset.firstSeenAt)], ['Last detection', dateTimeFr(asset.lastSeenAt)],
      ]} />
    </section>
  )
}

/** CFG-52 : logiciels installés relevés par SSH, filtrables. */
function Software({ items }) {
  const [q, setQ] = useState('')
  if (!items?.length) return null
  const shown = items.filter(s => s.name.toLowerCase().includes(q.trim().toLowerCase()))
  return (
    <section className="card gap-above">
      <h3 className="card-title">Installed software ({items.length})</h3>
      <input value={q} onChange={e => setQ(e.target.value)} placeholder="Filter, e.g. openssl" aria-label="Filter the software" className="software-filter" />
      <DataTable compact cards={false} wrap="table-wrap software-list" rows={shown.slice(0, 500)} rowKey={s => s.name} columns={[
        { h: 'Software', v: s => s.name },
        { h: 'Version', className: 'small', v: s => s.version },
      ]} />
      {shown.length > 500 && <p className="muted small">First 500 shown: refine the filter.</p>}
    </section>
  )
}

/** Rapprochement suggéré (CFG-41) : score, critère, et comparaison avec le CI de la CMDB. */
function Match({ data }) {
  const { asset, suggestion, targetCi } = data
  const score = suggestion?.score ?? asset.confidenceScore
  const rule = suggestion?.rule ?? asset.matchRule
  const conflict = suggestion?.conflict ?? asset.conflictReason
  return (
    <section className="card">
      <h3 className="card-title">Reconciliation</h3>
      <p className="para-gap"><ScoreMeter score={score} rule={rule} /></p>
      {conflict && <div className="notice warn small" role="alert">{conflict}</div>}
      {!targetCi ? (
        <p className="muted small">No CI matches (serial number, MAC address, host name or IP address): create the CI, or reconcile it with an existing CI.</p>
      ) : (
        <>
          <p className="small gap-below-sm">
            {asset.status === 'Reconciled' ? 'Reconciled CI' : `Proposed CI (${RULE_LABELS[rule] ?? rule})`}:{' '}
            <Link to={'/configuration/' + targetCi.id}><b>{targetCi.reference}</b> {targetCi.title}</Link>
            <span className="muted"> — {targetCi.ciType}, {targetCi.status}</span>
          </p>
          <DataTable compact wrap={false} cards={false} className="compare" rows={COMPARED.map(([label, a, c]) => {
            const seen = asset[a] || null, known = targetCi[c] || null
            return { label, seen, known, differs: seen && known && String(seen).toLowerCase() !== String(known).toLowerCase() }
          })} rowKey={r => r.label} rowClass={r => (r.differs ? 'diff' : undefined)} columns={[
            { h: 'Field', hidden: true, rowHeader: true, v: r => r.label },
            { h: 'Discovered', v: r => r.seen },
            { h: 'In the CMDB', v: r => r.known == null ? null : <>{r.known}{r.differs && <span className="sr-only"> (different)</span>}</> },
          ]} />
          <p className="muted small match-note">
            Reconciling updates the CI's IP, MAC and operating system; vendor, model and serial number are only filled in if missing.
          </p>
        </>
      )}
    </section>
  )
}

/** Création du CI depuis l'actif : formulaire du registre pré-rempli, mêmes règles (CFG-40). */
function CreateCi({ data, onDone, onCancel }) {
  const fid = useId() // libellés associés à leurs champs (accessibilité)
  const [f, setF] = useState(() => ({ ...toForm(ciConfig.fields, data.proposal), status: 'Scheduled' }))
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const merge = patch => setF(prev => ({ ...prev, ...patch }))
  const submit = () => {
    setBusy(true)
    api.discovery.staging.reconcile(data.asset.id, { action: 'create', ci: { ...toPayload(ciConfig.fields, f), status: f.status } })
      .then(onDone).catch(e => { setError(e.message); setBusy(false) })
  }
  return (
    <div className="part-form">
      <h4 className="form-heading flush-top">New CI</h4>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="field field-status">
        <label htmlFor={fid + '-1'}>Status</label>
        <select id={fid + '-1'} value={f.status} onChange={e => merge({ status: e.target.value })}>
          {['Scheduled', 'In service', 'Out of service'].map(s => <option key={s}>{s}</option>)}
        </select>
        <small className="field-hint">In service: owner required, and for a device, vendor, serial no. and location.</small>
      </div>
      <RecordForm fields={ciConfig.fields} form={f} onChange={merge} creating />
      <div className="actions">
        <button className="btn" onClick={submit} disabled={busy || !f.title}>Create the CI and reconcile</button>
        <button className="btn ghost" onClick={onCancel}>Cancel</button>
      </div>
    </div>
  )
}

/** Rapprochement vers un CI choisi : serveurs et équipements non retirés du même périmètre. */
function PickCi({ asset, onPick, onCancel }) {
  const [q, setQ] = useState(asset.hostname?.split('.')[0] ?? asset.ipAddress ?? '')
  const [found, setFound] = useState(null)
  const search = () => api.configurationItems.list({ q, perimeter: asset.perimeterId })
    .then(l => setFound(l.filter(c => HARDWARE_TYPES.includes(c.ciType) && c.status !== 'Retired'))).catch(() => setFound([]))
  useEffect(() => { if (q) search() }, [])
  return (
    <div className="part-form">
      <h4 className="form-heading flush-top">Reconcile with another CI</h4>
      <div className="toolbar">
        <input value={q} onChange={e => setQ(e.target.value)} onKeyDown={e => e.key === 'Enter' && search()}
          placeholder="Name, reference, serial no., IP…" aria-label="Search for a CI" className="ci-search-input" />
        <button className="btn ghost" onClick={search}>Search</button>
        <button className="btn ghost" onClick={onCancel}>Cancel</button>
      </div>
      {found?.length === 0 && <p className="muted small">No server or device matches in this perimeter.</p>}
      <ul className="pick-list">
        {found?.map(c => (
          <li key={c.id}>
            <span><b>{c.reference}</b> {c.title} <span className="muted small">— {c.ciType}, {c.status}{c.ipAddress && `, ${c.ipAddress}`}</span></span>
            <button className="btn small" onClick={() => onPick(c)}>Reconcile</button>
          </li>))}
      </ul>
    </div>
  )
}

/**
 * CMA-08 : propositions de la CMDB assistée sur l'actif, un CI candidat ou un type pour la création, avec leur motif. La
 * décision reste celle du rapprochement (CFG-40) : la suivre, en décider autrement, ou la rejeter.
 */
function AssistedHelp({ asset, onUpdate, onCreate, onError }) {
  const enabled = useFeatures().has('assisted-cmdb')
  const [list, setList] = useState([])
  const load = () => Promise.resolve().then(() => api.discovery.staging.proposals(asset.id)).then(setList).catch(() => setList([]))
  useEffect(() => { if (enabled) load() }, [enabled, asset.id, asset.lastSeenAt])
  if (!enabled || list.length === 0) return null
  const reject = p => api.discovery.staging.rejectProposal(asset.id, p.id).then(load).catch(e => onError(e.message))
  return (
    <div className="suggestions assisted-help" aria-label="Assisted CMDB">
      <h4 className="form-heading flush-top">Proposed by the Assisted CMDB</h4>
      {list.map(p => (
        <div key={p.id} className="suggestion">
          {p.field === 'matchedCiId'
            ? <b>Reconcile with {p.candidate ? <Link to={'/configuration/' + p.candidate.id}>{p.candidate.reference} {p.candidate.title}</Link> : 'a CI'}</b>
            : <b>Create a CI of type {p.after}</b>}
          <div className="small">{p.reasons}</div>
          <div className="toolbar">
            {p.field === 'matchedCiId' && p.candidate && <button className="btn small" onClick={() => onUpdate(p.candidate)}>Reconcile with {p.candidate.reference}</button>}
            {p.field === 'ciType' && <button className="btn small" onClick={() => onCreate(p.after)}>Create as {p.after}</button>}
            <button className="btn ghost small" onClick={() => reject(p)}>Reject</button>
          </div>
        </div>))}
    </div>
  )
}

/** Décision du gestionnaire : l'action principale suit la suggestion ; les autres restent à portée. */
function Decision({ data, onChanged, onError }) {
  const [mode, setMode] = useState(null)
  const [type, setType] = useState(null)
  const { asset, suggestion, targetCi } = data
  const nav = useNavigate()
  const act = (p, then) => p.then(then ?? onChanged).catch(e => onError(e.message))
  const update = ci => confirmAction({ title: `Reconcile this asset with ${ci.reference} ?`, body: ci.title, confirmLabel: 'Reconcile' })
    .then(ok => ok && act(api.discovery.staging.reconcile(asset.id, { action: 'update', targetCiId: ci.id })))
  const proposeUpdate = targetCi && suggestion?.action !== 'CreateNew'

  if (asset.status === 'Ignored') return (
    <section className="card decision">
      <h3 className="card-title">Asset ignored</h3>
      <p className="muted small">It stays in memory so as not to come back at every scan. Restoring it puts it back to reconcile.</p>
      <div className="actions">
        <button className="btn" onClick={() => act(api.discovery.staging.restore(asset.id))}>Restore</button>
      </div>
    </section>
  )
  if (!OPEN.includes(asset.status)) return null
  return (
    <section className="card decision" aria-label="Decision">
      <h3 className="card-title">Your decision</h3>
      {!mode && <AssistedHelp asset={asset} onUpdate={update} onError={onError} onCreate={t => { setType(t); setMode('create') }} />}
      {!mode && (
        <div className="actions">
          {proposeUpdate && <button className="btn" onClick={() => update(targetCi)}>Reconcile with {targetCi.reference}</button>}
          <button className={proposeUpdate ? 'btn ghost' : 'btn'} onClick={() => setMode('create')}>Create the CI</button>
          <button className="btn ghost" onClick={() => setMode('pick')}>Reconcile with another CI</button>
          <button className="btn ghost push-right"
            onClick={() => confirmAction({ title: 'Ignore this asset?', body: 'It will no longer be proposed for reconciliation; it is restored from the Ignored view.', confirmLabel: 'Ignore' })
              .then(ok => ok && act(api.discovery.staging.ignore(asset.id)))}>Ignore</button>
        </div>
      )}
      {mode === 'create' && <CreateCi data={type ? { ...data, proposal: { ...data.proposal, ciType: type } } : data}
        onCancel={() => { setMode(null); setType(null) }}
        onDone={r => nav('/configuration/' + r.configurationItem.id)} />}
      {mode === 'pick' && <PickCi asset={asset} onCancel={() => setMode(null)} onPick={update} />}
    </section>
  )
}

export default function StagingAsset() {
  const { id } = useParams()
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const nav = useNavigate()
  const load = () => api.discovery.staging.get(id).then(d => { setData(d); setError('') }).catch(e => setError(e.message))
  useEffect(() => { load() }, [id])
  if (!data) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  const { asset, targetCi } = data
  const remove = () => confirmAction({ title: 'Delete this asset from the staging area?', body: 'It will come back at the next scan if it is still present.', confirmLabel: 'Delete', danger: true })
    .then(ok => ok && api.discovery.staging.remove(asset.id).then(() => nav('/configuration/staging')).catch(e => setError(e.message)))
  // F15, constat 67 : enchaîner les décisions sans revenir à la liste — l'actif suivant de la file « À traiter ».
  // Compared with the asset of the address, not the one displayed: while the next one loads, the page still shows the
  // previous one, and a second click went back to it.
  const next = () => api.discovery.staging.page({ open: true, page: 1, size: 2 })
    .then(({ items }) => { const n = items.find(a => String(a.id) !== String(id)); nav(n ? '/configuration/staging/' + n.id : '/configuration/staging') })
    .catch(e => setError(e.message))

  return (
    <>
      <p className="page-nav">
        <Link to="/configuration/staging">← Staging area</Link>
        <button type="button" className="btn ghost small" onClick={next}>Next asset →</button>
      </p>
      <h1 className="page-title">{asset.hostname ?? asset.ipAddress}</h1>
      <p className="page-sub">
        <StagingBadge status={asset.status} />{' '}
        {asset.unknown && <span className="badge t-wait">Unknown asset (Shadow IT)</span>}{' '}
        {asset.detectedType}{asset.ipAddress && asset.hostname && ` · ${asset.ipAddress}`}
      </p>
      {error && <div className="error" role="alert">{error}</div>}
      {asset.status === 'Reconciled' && targetCi && (
        <div className="notice ok" role="status">
          Reconciled with <Link to={'/configuration/' + targetCi.id}><b>{targetCi.reference}</b> {targetCi.title}</Link>
          {asset.reconciledBy && <> by {asset.reconciledBy}</>} on {dateTimeFr(asset.reconciledAt)}. The next scans will keep its technical identification up to date.{' '}
          <button type="button" className="btn small" onClick={next}>Next asset →</button>
        </div>
      )}

      {/* F15, constat 68 : la décision à côté de ses preuves (rapprochement, ce que la découverte a vu). */}
      <div className="decision-layout">
        <Decision data={data} onChanged={load} onError={setError} />
        <div className="decision-evidence">
          <Match data={data} />
          <Seen asset={asset} />
        </div>
      </div>
      <Software items={data.software} />
      <p className="gap-above"><button className="btn danger small" onClick={remove}>Delete from the staging area</button></p>
    </>
  )
}
