// Fiche d'un exercice, onglet « Plan d'exécution » (SCM-12) : les étapes d'une Reprise mesurée, en vagues, dressées
// depuis les cartes des services visés ; intervenants, mise hors champ, actions libres, feuille de conduite.
import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { numberFr } from '../../../core/fields'
import DataTable from '../../../core/components/DataTable'
import DirectoryPicker from '../../../core/components/DirectoryPicker'
import { confirmAction } from '../../../core/components/ConfirmDialog'
import Loading from '../../../core/components/Loading'
import Notice from '../../../core/components/Notice'
import useLeads from './useLeads'

const TONE = { 'À faire': 't-new', 'En cours': 't-progress', Faite: 't-done', 'En échec': 't-bad', 'Sans objet': 't-closed', 'Non réalisée': 't-closed' }
export const hours = h => (h == null ? null : `${numberFr(h)} h`)

// #1078 : le retrait d'une action libre se confirme, l'action nommée : son intitulé et ce qui y est saisi partent avec elle.
const remove = (step, act) => confirmAction({ title: `Retirer l’action « ${step.title} » ?`,
  body: 'L’action libre quitte le plan, avec ce qui y est saisi.', confirmLabel: 'Retirer', danger: true })
  .then(ok => ok && act(() => api.exercises.removeStep(step.exerciseId, step.id)))

/** Ce que l'on fait d'une étape avant le démarrage : désigner son intervenant, l'écarter du champ, la retirer si elle est libre. */
function StepActions({ step, busy, act }) {
  const [reason, setReason] = useState(null)
  if (step.status === 'Sans objet') return <button type="button" className="btn ghost small" disabled={busy} onClick={() => act(() => api.exercises.updateStep(step.exerciseId, step.id, { excluded: false }))}>Remettre dans le champ</button>
  return (
    <div className="step-actions">
      <DirectoryPicker label={`Intervenant de ${step.title}`} placeholder={step.assigneeId ? 'Remplacer…' : 'Intervenant…'} disabled={busy}
        onPick={p => p.type === 'User' && act(() => api.exercises.updateStep(step.exerciseId, step.id, { assigneeId: p.id, assigneeDisplayName: p.displayName }))} />
      {reason === null
        ? <button type="button" className="btn ghost small" disabled={busy} onClick={() => setReason('')}>Écarter du champ</button>
        : (
          <form className="inline-form" onSubmit={e => { e.preventDefault(); act(() => api.exercises.updateStep(step.exerciseId, step.id, { excluded: true, exclusionReason: reason })) }}>
            <input aria-label={`Motif pour écarter ${step.title}`} required value={reason} onChange={e => setReason(e.target.value)} placeholder="Motif" />
            <button className="btn small" disabled={busy}>Écarter</button>
            <button type="button" className="btn ghost small" onClick={() => setReason(null)}>Annuler</button>
          </form>)}
      {step.free && <button type="button" className="btn ghost small danger" disabled={busy} onClick={() => remove(step, act)}>Retirer l’action</button>}
    </div>
  )
}

export default function ExercisePlan({ exercise, onChanged }) {
  const leads = useLeads(exercise)
  const [plan, setPlan] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const [free, setFree] = useState({ title: '', wave: '1', plannedHours: '' })
  const load = () => api.exercises.plan(exercise.id).then(setPlan).catch(e => setMsg({ ok: false, text: e.message }))
  useEffect(() => { load() }, [exercise.id, exercise.updatedAt])   // eslint-disable-line react-hooks/exhaustive-deps

  const act = (call, done) => {
    setBusy(true); setMsg(null)
    return call().then(() => { if (done) setMsg({ ok: true, text: done }); return onChanged ? onChanged() : load() }).then(load)
      .catch(e => setMsg({ ok: false, text: e.message })).finally(() => setBusy(false))
  }
  if (!plan) return msg ? <Notice msg={msg} /> : <Loading />
  const editable = plan.editable && leads
  const steps = plan.steps.map(s => ({ ...s, exerciseId: exercise.id }))
  const addFree = e => {
    e.preventDefault()
    act(() => api.exercises.addStep(exercise.id, { title: free.title, wave: Number(free.wave) || 1, plannedHours: free.plannedHours === '' ? null : Number(free.plannedHours) }),
      'Action ajoutée.').then(() => setFree({ title: '', wave: '1', plannedHours: '' }))
  }

  return (
    <section aria-label="Plan d’exécution">
      <div className="card-head">
        <p className="muted small card-help">
          Une étape par CI des cartes des services visés, en vagues : une vague se reconstruit quand la précédente l’est.
          {plan.editable ? ' Le plan se retouche jusqu’au démarrage.' : ' Le plan est figé.'}
        </p>
        <div className="toolbar">
          {editable && <button type="button" className={steps.length ? 'btn ghost small' : 'btn small'} disabled={busy}
            onClick={() => act(() => api.exercises.dressPlan(exercise.id), 'Plan dressé depuis la cartographie.')}>{steps.length ? 'Redresser le plan' : 'Dresser le plan'}</button>}
          {steps.length > 0 && <button type="button" className="btn ghost small" onClick={() => { setMsg(null); api.exercises.planCsv(exercise.id).catch(e => setMsg({ ok: false, text: e?.message || 'Export impossible.' })) }}>Feuille de conduite (CSV)</button>}
        </div>
      </div>
      <Notice msg={msg} />
      <DataTable label="Plan d’exécution" rows={steps} empty="Le plan n’est pas encore dressé." columns={[
        { h: 'Vague', v: s => <>{s.wave}{s.inCycle && <span className="badge t-wait trailing" title="Ces CI dépendent les uns des autres : aucun ordre entre eux.">cycle</span>}</> },
        { h: 'Étape', cell: 'title', v: s => s.hidden ? <span className="muted">{s.title}</span>
          : s.configurationItemId ? <Link to={'/configuration/' + s.configurationItemId}>{s.title}</Link> : <>{s.title}{s.free && <span className="muted small"> · action libre</span>}</> },
        { h: 'Durée prévue', fold: true, v: s => <>{hours(s.plannedHours)}{s.measuredHours != null && <span className="muted small"> · mesurée : {hours(s.measuredHours)}</span>}
          {s.durationReview === 'À revoir' && <span className="badge t-wait trailing">à revoir</span>}</> },
        { h: 'Procédure', fold: true, v: s => s.procedureArticleId ? <Link to={'/knowledge/' + s.procedureArticleId}>{s.procedureTitle}</Link> : s.procedureTitle },
        { h: 'Site de secours', fold: true, v: s => s.recoverySite },
        { h: 'Intervenant', v: s => s.assigneeDisplayName },
        { h: 'Statut', cell: 'status', v: s => <>
          <span className={'badge ' + (TONE[s.status] ?? 't-closed')}>{s.status}</span>
          {s.exclusionReason && <span className="muted small"> {s.exclusionReason}</span>}
          {s.testRecorded === false && <span className="badge t-wait trailing">test non enregistré</span>}
        </> },
        // #828 (option A) : imprimé, le plan est la feuille de conduite (SCM-18) ; on y note à la main début, fin et issue.
        ...['Début', 'Fin', 'Issue'].map(h => ({ h, className: 'print-only hand-fill', v: () => <span /> })),
        editable && { h: 'Actions', hidden: true, cell: 'actions', className: 'no-print', v: s => <StepActions step={s} busy={busy} act={act} /> },
      ]} />
      {editable && (
        <form className="inline-form gap-above no-print" onSubmit={addFree} aria-label="Ajouter une action libre">
          <input aria-label="Action libre" required value={free.title} onChange={e => setFree({ ...free, title: e.target.value })} placeholder="Action libre : prévenir les métiers, ouvrir la salle…" />
          <label>Vague <input type="number" min="1" max="999" value={free.wave} onChange={e => setFree({ ...free, wave: e.target.value })} /></label>
          <label>Durée (h) <input type="number" min="0" step="0.1" value={free.plannedHours} onChange={e => setFree({ ...free, plannedHours: e.target.value })} /></label>
          <button className="btn ghost small" disabled={busy}>Ajouter l’action</button>
        </form>)}
    </section>
  )
}
