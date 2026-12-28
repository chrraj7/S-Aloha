// Fiche d'un exercice, onglet « Réalisation » (SCM-05, SCM-06) : enregistrer la réalisation d'un exercice préparé, sans
// conduite — date, durée, résultat, présences ; à un format mesuré, la mesure de chaque service visé et l'issue de chaque
// étape du plan. Réalisé, l'onglet en donne le compte rendu.
import React, { useEffect, useState } from 'react'
import { api } from '../../../api'
import { calendarFr, numberFr, todayIso } from '../../../core/fields'
import DataTable from '../../../core/components/DataTable'
import Notice from '../../../core/components/Notice'
import { measured } from '../config'
import useLeads from './useLeads'
import { hours } from './ExercisePlan'

export const RESULTS = ['Atteint', 'Partiellement atteint', 'Non atteint']
const OUTCOMES = ['Faite', 'En échec', 'Sans objet']
const keyOf = p => `${p.principalType}:${p.principalId}`

function Report({ exercise }) {
  const e = exercise
  return (
    <>
      <dl className="record-fields">
        <div><dt>Réalisé le</dt><dd>{calendarFr(e.performedOn)}</dd></div>
        <div><dt>Durée</dt><dd>{hours(e.durationHours)}</dd></div>
        <div><dt>Résultat</dt><dd>{e.result}</dd></div>
      </dl>
      {measured(e) && <DataTable compact label="Mesures par service" rows={e.services} columns={[
        { h: 'Service', rowHeader: true, v: s => s.title },
        { h: 'RTO cible', v: s => hours(s.rtoHours) },
        { h: 'Temps de reprise mesuré', v: s => hours(s.recoveryHours) },
        { h: 'Perte de données constatée', v: s => hours(s.dataLossHours) },
        { h: 'Écarts', cell: 'wide', v: s => s.gaps?.length > 0 && <ul className="issue-list">{s.gaps.map(g => <li key={g}>{g}</li>)}</ul> },
      ]} />}
    </>
  )
}

export default function ExerciseRealization({ exercise, onChanged }) {
  const leads = useLeads(exercise)
  const isMeasured = measured(exercise)
  const [steps, setSteps] = useState([])
  const [f, setF] = useState({ performedOn: todayIso(), durationHours: '', result: '' })
  const [present, setPresent] = useState({})
  const [measures, setMeasures] = useState({})
  const [outcomes, setOutcomes] = useState({})
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const open = exercise.status === 'Préparé' && leads
  useEffect(() => {
    if (!open || !isMeasured) return
    api.exercises.plan(exercise.id).then(p => setSteps(p.steps.filter(s => s.status !== 'Sans objet'))).catch(e => setError(e.message))
  }, [exercise.id, open, isMeasured])

  if (['Réalisé', 'Clos'].includes(exercise.status)) return <section aria-label="Réalisation"><Report exercise={exercise} /></section>
  if (!open) return (
    <p className="muted">
      {exercise.status === 'Planifié' ? 'La réalisation s’enregistre sur un exercice préparé : déclarez-le préparé d’abord.'
        : exercise.status === 'Préparé' ? 'L’organisateur ou un gestionnaire du périmètre enregistre la réalisation.'
          : exercise.status === 'En cours' ? 'L’opération est conduite en direct : elle se termine dans l’onglet Conduite.'
          : `L’exercice est ${exercise.status.toLowerCase()} : il n’a pas de réalisation à enregistrer ici.`}
    </p>)

  const number = v => (v === '' || v == null ? null : Number(v))
  const send = e => {
    e.preventDefault()
    setBusy(true); setError('')
    api.exercises.realize(exercise.id, {
      performedOn: f.performedOn, durationHours: number(f.durationHours), result: f.result,
      presences: exercise.participants.map(p => ({ principalType: p.principalType, principalId: p.principalId, present: present[keyOf(p)] !== false })),
      ...(isMeasured ? {
        services: exercise.services.map(s => ({ serviceId: s.id, recoveryHours: number(measures[s.id]?.recoveryHours), dataLossHours: number(measures[s.id]?.dataLossHours) })),
        steps: steps.map(s => ({ stepId: s.id, outcome: outcomes[s.id] ?? '' })),
      } : {}),
    }).then(onChanged).catch(x => setError(x.message)).finally(() => setBusy(false))
  }
  const measure = (id, key, value) => setMeasures(m => ({ ...m, [id]: { ...m[id], [key]: value } }))

  return (
    <form onSubmit={send} aria-label="Réalisation">
      <p className="muted small card-help">
        Pour un exercice mené sans conduite dans Tafarina.{' '}
        {isMeasured ? 'Chaque étape Faite ou En échec enregistre un test de restauration du CI.' : 'Rien n’y est exécuté : il ne porte aucune mesure.'}
      </p>
      <Notice tone="error">{error}</Notice>
      <div className="form-grid">
        <div className="field"><label htmlFor="exe-date">Date de réalisation *</label>
          <input id="exe-date" type="date" required max={todayIso()} value={f.performedOn} onChange={e => setF({ ...f, performedOn: e.target.value })} /></div>
        <div className="field"><label htmlFor="exe-duree">Durée (heures) *</label>
          <input id="exe-duree" type="number" required min="0.1" step="0.1" value={f.durationHours} onChange={e => setF({ ...f, durationHours: e.target.value })} /></div>
        <div className="field"><label htmlFor="exe-resultat">Résultat, au regard des objectifs *</label>
          <select id="exe-resultat" required value={f.result} onChange={e => setF({ ...f, result: e.target.value })}>
            <option value="">— Choisir —</option>{RESULTS.map(r => <option key={r}>{r}</option>)}
          </select></div>
        <fieldset className="field full checklist">
          <legend>Participants présents</legend>
          {exercise.participants.map(p => (
            <label key={keyOf(p)} className="check">
              <input type="checkbox" checked={present[keyOf(p)] !== false} onChange={e => setPresent({ ...present, [keyOf(p)]: e.target.checked })} /> {p.principalDisplayName}
            </label>))}
        </fieldset>
      </div>
      {isMeasured && <>
        <h3 className="card-title gap-above">Mesures par service</h3>
        <DataTable compact cards={false} label="Mesures par service" rows={exercise.services} columns={[
          { h: 'Service', rowHeader: true, v: s => <>{s.title}{s.rtoHours != null && <span className="muted small"> · RTO cible {numberFr(s.rtoHours)} h</span>}</> },
          { h: 'Temps de reprise mesuré (h)', v: s => <input type="number" required min="0" step="0.1" aria-label={`Temps de reprise mesuré de ${s.title}`}
            value={measures[s.id]?.recoveryHours ?? ''} onChange={e => measure(s.id, 'recoveryHours', e.target.value)} /> },
          { h: 'Perte de données constatée (h)', v: s => <input type="number" required min="0" step="0.1" aria-label={`Perte de données constatée de ${s.title}`}
            value={measures[s.id]?.dataLossHours ?? ''} onChange={e => measure(s.id, 'dataLossHours', e.target.value)} /> },
        ]} />
        <h3 className="card-title gap-above">Issue de chaque étape</h3>
        <DataTable compact cards={false} label="Issue de chaque étape" rows={steps} empty="Le plan d’exécution n’a aucune étape dans le champ." columns={[
          { h: 'Vague', v: s => s.wave },
          { h: 'Étape', rowHeader: true, v: s => s.title },
          { h: 'Issue', v: s => (
            <select required aria-label={`Issue de ${s.title}`} value={outcomes[s.id] ?? ''} onChange={e => setOutcomes({ ...outcomes, [s.id]: e.target.value })}>
              <option value="">— Choisir —</option>{OUTCOMES.map(o => <option key={o}>{o}</option>)}
            </select>) },
        ]} />
      </>}
      <div className="actions gap-above"><button className="btn" disabled={busy}>{busy ? 'Enregistrement…' : 'Enregistrer la réalisation'}</button></div>
    </form>
  )
}
