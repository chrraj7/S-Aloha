import React, { useEffect, useState, useId } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import useManagesPerimeter from '../../../core/useManagesPerimeter'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import DataTable from '../../../core/components/DataTable'
import StatusBadge from '../../../core/components/StatusBadge'
import EmptyState from '../../../core/components/EmptyState'

/** CHG-27 : revue d'un modèle suspendu — conclusion, puis remise en service ou désactivation. */
export function Review({ model, onDone }) {
  const uid = useId() // identifiants uniques : le composant peut être rendu deux fois
  const [note, setNote] = useState('')
  const [error, setError] = useState('')
  const send = keep => api.standardChanges.review(model.id, { note, keep }).then(onDone).catch(e => setError(e.message))
  return (
    <div className="card gap-below" aria-label={`Review of the model ${model.name}`}>
      <h3 className="card-title">Review of the model “{model.name}”</h3>
      <p className="small">Suspended since the failure of <Link to={`/changes/${model.suspendedByChangeId}`}>{model.suspendedByChange}</Link>.</p>
      {error && <Notice tone="error">{error}</Notice>}
      <div className="field"><label htmlFor={uid + '-review'}>Review conclusion *</label>
        <textarea id={uid + '-review'} rows={2} value={note} onChange={e => setNote(e.target.value)} placeholder="Cause of the failure, plans reviewed or not…" /></div>
      <button className="btn" onClick={() => send(true)} disabled={!note.trim()}>Put back into service</button>{' '}
      <button className="btn ghost" onClick={() => send(false)} disabled={!note.trim()}>Switch off the model</button>
    </div>
  )
}

const EMPTY = { name: '', description: '', implementationPlan: '', backoutPlan: '', risk: 'Low', active: true }

/** Adresse de la déclaration d'un changement Standard préremplie depuis un modèle (F15, constat 36). */
export const createFrom = m => '/changes?' + new URLSearchParams({ new: '1', changeType: 'Standard', standardModelId: String(m.id) })

/**
 * CHG-26 : modèles de changement standard — plans types et risque, évalués une fois pour
 * toutes ; un changement Standard se crée depuis l'un d'eux et en est pré-autorisé.
 * Tenus par les gestionnaires ; désactivés plutôt que supprimés. F15, constats 36 et 37 : chaque
 * modèle proposé crée son changement ; un modèle suspendu est signalé en tête de page.
 */
export default function StandardChanges() {
  const uid = useId() // identifiants uniques : le composant peut être rendu deux fois
  const [items, setItems] = useState(null)
  const [f, setF] = useState(null)
  const [review, setReview] = useState(null)
  const [error, setError] = useState('')
  const manager = useManagesPerimeter()
  const load = () => api.standardChanges.list(true).then(setItems).catch(e => setError(e.message))
  useEffect(() => { load() }, [])
  const set = k => e => setF({ ...f, [k]: e.target.type === 'checkbox' ? e.target.checked : e.target.value })
  const save = () => (f.id ? api.standardChanges.update(f.id, f) : api.standardChanges.create(f))
    .then(() => { setF(null); setError(''); load() }).catch(e => setError(e.message))
  const suspended = items?.filter(m => m.suspendedAt) ?? []

  return (
    <>
      <h1 className="page-title">Standard change models</h1>
      <p className="page-sub">Common, low-risk changes, assessed once: a Standard change is created from a model and is pre-authorised. A failure suspends the model until a manager reviews it.</p>
      {error && <Notice tone="error">{error}</Notice>}
      {suspended.length > 0 && !review && (
        <Notice tone="warn">
          {suspended.length === 1 ? 'A model is suspended' : `${suspended.length} models are suspended`} after the failure of a change ({suspended.map(m => `“${m.name}”`).join(', ')}): no Standard change is created from {suspended.length === 1 ? 'it' : 'them'} pending a manager's review.
          {manager && suspended.map(m => <React.Fragment key={m.id}>{' '}
            <button className="btn small" onClick={() => setReview(m)}>Review “{m.name}”</button></React.Fragment>)}
        </Notice>)}
      {manager && !f && items?.length !== 0 && <button className="btn gap-below" onClick={() => setF(EMPTY)}>+ New model</button>}
      {f && (
        <div className="card gap-below">
          <div className="row2">
            <div className="field"><label htmlFor={uid + '-name'}>Name *</label>
              <input id={uid + '-name'} value={f.name} onChange={set('name')} placeholder="Scheduled restart of a server…" /></div>
            <div className="field"><label htmlFor={uid + '-risk'}>Risk</label>
              <select id={uid + '-risk'} value={f.risk} onChange={set('risk')}><option>Low</option><option>Medium</option><option>High</option></select></div>
          </div>
          <div className="field"><label htmlFor={uid + '-desc'}>Description</label>
            <textarea id={uid + '-desc'} rows={2} value={f.description} onChange={set('description')} /></div>
          <div className="row2">
            <div className="field"><label htmlFor={uid + '-impl'}>Implementation plan *</label>
              <textarea id={uid + '-impl'} rows={3} value={f.implementationPlan} onChange={set('implementationPlan')} /></div>
            <div className="field"><label htmlFor={uid + '-back'}>Backout plan *</label>
              <textarea id={uid + '-back'} rows={3} value={f.backoutPlan} onChange={set('backoutPlan')} /></div>
          </div>
          <label className="inline-check para-gap">
            <input type="checkbox" checked={f.active} onChange={set('active')} /> Proposed (active)</label>
          <button className="btn" onClick={save} disabled={!f.name.trim() || !f.implementationPlan.trim() || !f.backoutPlan.trim()}>Save</button>{' '}
          <button className="btn ghost" onClick={() => setF(null)}>Cancel</button>
        </div>)}
      {review && <Review model={review} onDone={() => { setReview(null); load() }} />}
      {!items ? <Loading /> : items.length === 0 ? (!f && (
        <EmptyState title="No standard change model"
          action={manager && <button className="btn" onClick={() => setF(EMPTY)}>+ New model</button>}>
          Without a model, no Standard change: a model describes a common, low-risk change, already assessed.</EmptyState>
      )) : (
        <DataTable wrap={false} rows={items} rowStyle={m => (m.active ? {} : { color: 'var(--text-secondary)' })} columns={[
            { h: 'Model', v: m => <><b>{m.name}</b>{m.description && <div className="muted small">{m.description}</div>}</> },
            { h: 'Risk', v: m => m.risk },
            { h: 'Status', v: m => <>{m.suspendedAt ? <span className="badge t-bad">Suspended ({m.suspendedByChange})</span> : <StatusBadge status={m.active ? 'Proposed' : 'Switched off'} />}
              {m.reviewedAt && !m.suspendedAt && <div className="muted small">Reviewed by {m.reviewedBy}: {m.reviewNote}</div>}</> },
            { h: 'Actions', hidden: true, cell: 'actions', className: 'row-actions', v: m => (m.active && !m.suspendedAt || manager) && <>
              {m.active && !m.suspendedAt && <Link className="btn small" to={createFrom(m)}
                aria-label={`Create a change from “${m.name}”`}>Create a change</Link>}
              {manager && <> <button className="btn ghost small" onClick={() => setF({ ...EMPTY, ...m })}>Edit</button></>}
              {manager && m.suspendedAt && <> <button className="btn small" onClick={() => setReview(m)}>Review</button></>}</> },
          ]} />)}
    </>
  )
}
