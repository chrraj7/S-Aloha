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
    <div className="card" style={{ marginBottom: 16 }} aria-label={`Revue du modèle ${model.name}`}>
      <h3 className="card-title">Revue du modèle « {model.name} »</h3>
      <p className="small">Suspendu depuis l’échec de <Link to={`/changes/${model.suspendedByChangeId}`}>{model.suspendedByChange}</Link>.</p>
      {error && <Notice tone="error">{error}</Notice>}
      <div className="field"><label htmlFor={uid + '-review'}>Conclusion de la revue *</label>
        <textarea id={uid + '-review'} rows={2} value={note} onChange={e => setNote(e.target.value)} placeholder="Cause de l’échec, plans revus ou non…" /></div>
      <button className="btn" onClick={() => send(true)} disabled={!note.trim()}>Remettre en service</button>{' '}
      <button className="btn ghost" onClick={() => send(false)} disabled={!note.trim()}>Désactiver le modèle</button>
    </div>
  )
}

const EMPTY = { name: '', description: '', implementationPlan: '', backoutPlan: '', risk: 'Faible', active: true }

/** Adresse de la déclaration d'un changement Standard préremplie depuis un modèle (F15, constat 36). */
export const createFrom = m => '/changes?' + new URLSearchParams({ nouveau: '1', changeType: 'Standard', standardModelId: String(m.id) })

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
      <h1 className="page-title">Modèles de changement standard</h1>
      <p className="page-sub">Changements courants, à faible risque, évalués une fois : un changement Standard se crée depuis un modèle et est pré-autorisé. Un échec suspend le modèle jusqu’à la revue d’un gestionnaire.</p>
      {error && <Notice tone="error">{error}</Notice>}
      {suspended.length > 0 && !review && (
        <Notice tone="warn">
          {suspended.length === 1 ? 'Un modèle est suspendu' : `${suspended.length} modèles sont suspendus`} après l’échec
          d’un changement ({suspended.map(m => `« ${m.name} »`).join(', ')}) : aucun changement Standard ne se crée
          depuis {suspended.length === 1 ? 'lui' : 'eux'} avant la revue d’un gestionnaire.
          {manager && suspended.map(m => <React.Fragment key={m.id}>{' '}
            <button className="btn small" onClick={() => setReview(m)}>Revoir « {m.name} »</button></React.Fragment>)}
        </Notice>)}
      {manager && !f && items?.length !== 0 && <button className="btn" style={{ marginBottom: 16 }} onClick={() => setF(EMPTY)}>+ Nouveau modèle</button>}
      {f && (
        <div className="card" style={{ marginBottom: 16 }}>
          <div className="row2">
            <div className="field"><label htmlFor={uid + '-name'}>Nom *</label>
              <input id={uid + '-name'} value={f.name} onChange={set('name')} placeholder="Redémarrage planifié d'un serveur…" /></div>
            <div className="field"><label htmlFor={uid + '-risk'}>Risque</label>
              <select id={uid + '-risk'} value={f.risk} onChange={set('risk')}><option>Faible</option><option>Moyen</option><option>Élevé</option></select></div>
          </div>
          <div className="field"><label htmlFor={uid + '-desc'}>Description</label>
            <textarea id={uid + '-desc'} rows={2} value={f.description} onChange={set('description')} /></div>
          <div className="row2">
            <div className="field"><label htmlFor={uid + '-impl'}>Plan de mise en œuvre *</label>
              <textarea id={uid + '-impl'} rows={3} value={f.implementationPlan} onChange={set('implementationPlan')} /></div>
            <div className="field"><label htmlFor={uid + '-back'}>Plan de retour arrière *</label>
              <textarea id={uid + '-back'} rows={3} value={f.backoutPlan} onChange={set('backoutPlan')} /></div>
          </div>
          <label style={{ display: 'flex', gap: 6, alignItems: 'center', marginBottom: 10 }}>
            <input type="checkbox" style={{ width: 'auto' }} checked={f.active} onChange={set('active')} /> Proposé (actif)</label>
          <button className="btn" onClick={save} disabled={!f.name.trim() || !f.implementationPlan.trim() || !f.backoutPlan.trim()}>Enregistrer</button>{' '}
          <button className="btn ghost" onClick={() => setF(null)}>Annuler</button>
        </div>)}
      {review && <Review model={review} onDone={() => { setReview(null); load() }} />}
      {!items ? <Loading /> : items.length === 0 ? (!f && (
        <EmptyState title="Aucun modèle de changement standard"
          action={manager && <button className="btn" onClick={() => setF(EMPTY)}>+ Nouveau modèle</button>}>
          Sans modèle, pas de changement Standard : un modèle décrit un changement courant, à faible risque, déjà évalué.</EmptyState>
      )) : (
        <DataTable wrap={false} rows={items} rowStyle={m => (m.active ? {} : { color: 'var(--text-secondary)' })} columns={[
            { h: 'Modèle', v: m => <><b>{m.name}</b>{m.description && <div className="muted small">{m.description}</div>}</> },
            { h: 'Risque', v: m => m.risk },
            { h: 'Statut', v: m => <>{m.suspendedAt ? <span className="badge t-bad">Suspendu ({m.suspendedByChange})</span> : <StatusBadge status={m.active ? 'Proposé' : 'Désactivé'} />}
              {m.reviewedAt && !m.suspendedAt && <div className="muted small">Revu par {m.reviewedBy} : {m.reviewNote}</div>}</> },
            { h: 'Actions', hidden: true, cell: 'actions', className: 'row-actions', v: m => (m.active && !m.suspendedAt || manager) && <>
              {m.active && !m.suspendedAt && <Link className="btn small" to={createFrom(m)}
                aria-label={`Créer un changement depuis « ${m.name} »`}>Créer un changement</Link>}
              {manager && <> <button className="btn ghost small" onClick={() => setF({ ...EMPTY, ...m })}>Modifier</button></>}
              {manager && m.suspendedAt && <> <button className="btn small" onClick={() => setReview(m)}>Revoir</button></>}</> },
          ]} />)}
    </>
  )
}
