import React, { useState } from 'react'
import RecordDetail from '../../../core/components/RecordDetail'
import DirectoryPicker from '../../../core/components/DirectoryPicker'
import Loading from '../../../core/components/Loading'
import Notice from '../../../core/components/Notice'
import { AssigneeIcon } from '../../../core/components/icons'
import useManagerOn from '../../../core/useManagerOn'
import { getUser } from '../../../api'
import { exercisePayload, frozen } from '../config'
import useExerciseConfig from './useExerciseConfig'

/** Qui mène l'exercice : son organisateur, ou un gestionnaire de son périmètre. */
export function useLeads(exercise) {
  const manager = useManagerOn(exercise.perimeterId)
  const me = (getUser()?.username ?? '').toLowerCase()
  return manager || (exercise.ownerType === 'User' && (exercise.ownerId ?? '').toLowerCase() === me && me !== '')
}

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
            {editable && <button type="button" disabled={busy} onClick={() => save(list.filter(x => !same(x, p)))}
              title="Retirer" aria-label={`Retirer ${p.principalDisplayName}`}>×</button>}
          </span>))}
      </div>
      {editable && <DirectoryPicker onPick={add} disabled={busy} label="Ajouter un participant" placeholder="Ajouter un utilisateur ou un groupe…" />}
    </section>
  )
}

/** Pratiques › Continuité : fiche d'un exercice (SCM-01 à SCM-04, SCM-09). */
export default function ExerciseDetail() {
  const config = useExerciseConfig()
  if (!config) return <Loading />
  return <RecordDetail config={config}>{(r, reload) => <Participants config={config} exercise={r} onChanged={reload} />}</RecordDetail>
}
