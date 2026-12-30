import React, { useState } from 'react'
import { api, getUser } from '../../../api'
import { Link } from 'react-router-dom'
import RecordDetail from '../../../core/components/RecordDetail'
import DirectoryPicker from '../../../core/components/DirectoryPicker'
import Loading from '../../../core/components/Loading'
import Notice from '../../../core/components/Notice'
import { AssigneeIcon } from '../../../core/components/icons'
import useLeads from './useLeads'
import { exercisePayload, frozen } from '../config'
import useExerciseConfig from './useExerciseConfig'
import { measured } from '../config'
import ExercisePlan from './ExercisePlan'
import ExerciseRealization from './ExerciseRealization'
import ExerciseFindings from './ExerciseFindings'
import ExerciseConduct from './ExerciseConduct'
import ExerciseDraft from '../components/ExerciseDraft'

/**
 * Participants d'un exercice (SCM-04) : des utilisateurs ou des groupes de l'annuaire. L'organisateur ou un gestionnaire
 * du périmètre les désigne, tant que l'exercice n'est ni clos ni annulé ; chaque ajout ou retrait s'enregistre aussitôt.
 */
export function Participants({ config, exercise, onChanged }) {
  const leads = useLeads(exercise)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const list = exercise.participants ?? []
  const editable = leads && !frozen(exercise)
  const save = participants => {
    setBusy(true); setError('')
    config.api.update(exercise.id, { ...exercisePayload(config, exercise), participants })
      .then(onChanged).catch(e => setError(e.message)).finally(() => setBusy(false))
  }
  const same = (a, b) => a.principalType === b.principalType && a.principalId.toLowerCase() === b.principalId.toLowerCase()
  const add = entry => {
    const p = { principalType: entry.type, principalId: entry.id, principalDisplayName: entry.displayName }
    if (!list.some(x => same(x, p))) save([...list, p])
  }
  return (
    <section className="card gap-above" aria-label="Participants">
      <h3 className="card-title">Participants</h3>
      <Notice tone="error">{error}</Notice>
      {list.length === 0 && <p className="muted">Aucun participant désigné. Il en faut au moins un pour préparer l’exercice.</p>}
      <div className="chips">
        {list.map(p => (
          <span className="chip" key={p.principalType + p.principalId}>
            <AssigneeIcon type={p.principalType} /> {p.principalDisplayName}
            {p.present === true && <span className="muted small"> · présent</span>}
            {p.present === false && <span className="muted small"> · absent</span>}
            {/* SCM-04 : sa présence notée, un participant ne se retire plus. */}
            {editable && p.present == null && <button type="button" disabled={busy} onClick={() => save(list.filter(x => !same(x, p)))}
              title="Retirer" aria-label={`Retirer ${p.principalDisplayName}`}>×</button>}
          </span>))}
      </div>
      {editable && <DirectoryPicker onPick={add} disabled={busy} label="Ajouter un participant" placeholder="Ajouter un utilisateur ou un groupe…" />}
      <PresenceCorrection exercise={exercise} onChanged={onChanged} />
    </section>
  )
}

/**
 * SCM-04 : notée à la réalisation, une présence ne se corrige plus, sauf par l'Admin : sur un exercice Réalisé, avant sa
 * clôture, avec un motif gardé au journal d'audit.
 */
function PresenceCorrection({ exercise, onChanged }) {
  const list = exercise.participants ?? []
  const [who, setWho] = useState('')
  const [present, setPresent] = useState('true')
  const [reason, setReason] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  if (getUser()?.role !== 'Admin' || exercise.status !== 'Réalisé' || list.length === 0) return null
  const keyOf = p => `${p.principalType}:${p.principalId}`
  const submit = e => {
    e.preventDefault()
    const p = list.find(x => keyOf(x) === who)
    if (!p) return
    setBusy(true); setError('')
    api.exercises.correctPresences(exercise.id, [{ principalType: p.principalType, principalId: p.principalId, present: present === 'true' }], reason)
      .then(() => { setReason(''); return onChanged() }).catch(x => setError(x.message)).finally(() => setBusy(false))
  }
  return (
    <form className="inline-form gap-above" onSubmit={submit} aria-label="Corriger une présence">
      <Notice tone="error">{error}</Notice>
      <select required aria-label="Participant" value={who} onChange={e => setWho(e.target.value)}>
        <option value="">— Participant —</option>{list.map(p => <option key={keyOf(p)} value={keyOf(p)}>{p.principalDisplayName}</option>)}
      </select>
      <select aria-label="Présence corrigée" value={present} onChange={e => setPresent(e.target.value)}>
        <option value="true">Présent</option><option value="false">Absent</option>
      </select>
      <input required maxLength={500} aria-label="Motif de la correction" value={reason} onChange={e => setReason(e.target.value)} placeholder="Motif de la correction" />
      <button className="btn ghost small" disabled={busy}>Corriger la présence</button>
    </form>)
}

/**
 * Pratiques › Continuité : fiche d'un exercice (SCM-01 à SCM-09, SCM-12). Ses onglets propres : le plan d'exécution d'une
 * Reprise mesurée, la réalisation, les constats et la clôture.
 */
export default function ExerciseDetail() {
  const config = useExerciseConfig()
  if (!config) return <Loading />
  const tabs = r => [
    ...(measured(r) ? [{ label: 'Plan d’exécution', render: (e, reload) => <ExercisePlan exercise={e} onChanged={reload} /> }] : []),
    // SCM-13 : la conduite s'ouvre quand l'exercice est préparé, et reste lisible ensuite si l'opération a été conduite.
    ...(r.status === 'Préparé' || r.startedAt ? [{ label: 'Conduite', render: (e, reload) => <ExerciseConduct exercise={e} config={config} onChanged={reload} /> }] : []),
    { label: 'Réalisation', render: (e, reload) => <ExerciseRealization exercise={e} onChanged={reload} /> },
    { label: 'Constats et clôture', render: (e, reload) => <ExerciseFindings exercise={e} config={config} onChanged={reload} /> },
  ]
  return (
    <RecordDetail config={config} tab={tabs}>{(r, reload) => <>
      <Participants config={config} exercise={r} onChanged={reload} />
      <ExerciseDraft task="exercise-scenario" exercise={r} config={config} onChanged={reload} />
      <p className="gap-above"><Link to={`/continuity/exercises/${r.id}/report`}>Rapport d’exercice, à imprimer</Link></p>
    </>}</RecordDetail>)
}
