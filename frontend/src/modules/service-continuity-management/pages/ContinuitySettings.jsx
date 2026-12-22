// Réglages › Paramétrage › Continuité (SCM-27) : les seuils et les règles de la pratique, réglés par l'Admin, chacun
// à sa valeur proposée par défaut. Un réglage modifié vaut pour la suite : ce qui est déjà signalé le reste.
import React, { useEffect, useState } from 'react'
import { api, getUser } from '../../../api'
import { dateTimeFr } from '../../../core/fields'
import Loading from '../../../core/components/Loading'
import Notice from '../../../core/components/Notice'
import usePerimeters from '../../../core/usePerimeters'
import PreparationPointsSettings from '../components/PreparationPointsSettings'

const CRITICALITIES = [
  ['Aucune', 'Aucune : un exercice sur table suffit à tout service'], ['Élevée', 'Élevée (proposé)'],
  ['Moyenne et Élevée', 'Moyenne et Élevée'], ['Toutes', 'Toutes : chaque service exige une épreuve'],
]
const NUMBERS = [
  ['durationGapPercent', 'Écart au-delà duquel une durée mesurée est à revoir', '%', 5, 100, 25,
    'Une étape faite en plus, ou en moins, que sa durée prévue à cet écart près : la fiche de reconstruction du CI propose la durée mesurée.'],
  ['feedbackDays', 'Délai du retour d’expérience', 'jours', 7, 90, 30, 'Au-delà, un exercice réalisé et non clos est relancé.'],
  ['offlineKitDays', 'Âge du dossier hors ligne avant relance', 'jours', 30, 365, 90, 'Au-delà, le dossier de reconstruction hors ligne est à produire de nouveau.'],
]

export default function ContinuitySettings() {
  const [s, setS] = useState(null)
  const [f, setF] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  // SCM-41 : les périmètres autres que l'organisation, qui tient toujours son état.
  const perimeters = usePerimeters().filter(p => p.id !== 1)
  useEffect(() => { api.exercises.settings().then(v => { setS(v); setF(v) }).catch(e => setMsg({ ok: false, text: e.message })) }, [])
  // SCM-27 : seul l'Admin règle ; un autre rôle qui ouvre la page par son adresse lit les réglages, sans pouvoir les changer.
  const admin = getUser()?.role === 'Admin'
  if (!f) return msg ? <Notice msg={msg} /> : <Loading lines={5} />
  const save = e => {
    e.preventDefault()
    setBusy(true); setMsg(null)
    api.exercises.saveSettings({
      durationGapPercent: Number(f.durationGapPercent), feedbackDays: Number(f.feedbackDays), offlineKitDays: Number(f.offlineKitDays),
      proofCriticality: f.proofCriticality, fourEyes: f.fourEyes,
      ...(perimeters.length > 0 ? { ownPreparationPerimeters: f.ownPreparationPerimeters ?? [] } : {}),
    }).then(v => { setS(v); setF(v); setMsg({ ok: true, text: 'Réglages enregistrés.' }) }).catch(x => setMsg({ ok: false, text: x.message })).finally(() => setBusy(false))
  }
  return (
    <>
      <h1 className="page-title">Continuité</h1>
      <p className="page-sub">Les seuils et les règles de la gestion de la continuité des services. Un réglage modifié vaut pour la suite : ce qui est déjà signalé le reste.</p>
      <Notice msg={msg} />
      <form className="card" onSubmit={admin ? save : e => e.preventDefault()} inert={!admin}>
        <div className="form-grid">
          {NUMBERS.map(([key, label, unit, min, max, proposed, hint]) => (
            <div className="field" key={key}>
              <label htmlFor={'scm-' + key}>{label} ({unit})</label>
              <input id={'scm-' + key} type="number" required min={min} max={max} step="1" value={f[key]} onChange={e => setF({ ...f, [key]: e.target.value })}
                aria-describedby={'scm-' + key + '-aide'} />
              <small className="field-hint" id={'scm-' + key + '-aide'}>{hint} De {min} à {max} ; proposé : {proposed}.</small>
            </div>))}
          <div className="field">
            <label htmlFor="scm-criticite">Criticité à partir de laquelle un service exige une épreuve</label>
            <select id="scm-criticite" value={f.proofCriticality} onChange={e => setF({ ...f, proofCriticality: e.target.value })} aria-describedby="scm-criticite-aide">
              {CRITICALITIES.map(([value, label]) => <option key={value} value={value}>{label}</option>)}
            </select>
            <small className="field-hint" id="scm-criticite-aide">Une épreuve est une reprise réalisée à un format mesuré. En dessous de cette criticité, un exercice sur table couvre l’année.</small>
          </div>
          <div className="field full">
            <label className="check">
              <input type="checkbox" checked={f.fourEyes} onChange={e => setF({ ...f, fourEyes: e.target.checked })} /> Reprise d’un service à quatre yeux
            </label>
            <small className="field-hint">L’organisateur d’un exercice ne prononce alors jamais lui-même la reprise d’un service, même s’il en a l’autorité.</small>
          </div>
          {perimeters.length > 0 && <fieldset className="field full">
            <legend>Périmètres qui tiennent leur propre état de préparation</legend>
            {perimeters.map(p => {
              const own = f.ownPreparationPerimeters ?? []
              return (
                <label className="check" key={p.id}>
                  <input type="checkbox" checked={own.includes(p.id)}
                    onChange={e => setF({ ...f, ownPreparationPerimeters: e.target.checked ? [...own, p.id] : own.filter(x => x !== p.id) })} /> {p.name}
                </label>)
            })}
            <small className="field-hint">Les autres suivent l’état de préparation de l’organisation, tenu sur le périmètre « Organisation ».</small>
          </fieldset>}
        </div>
        {admin && <div className="actions"><button className="btn" disabled={busy}>Enregistrer les réglages</button></div>}
        {s.updatedAt && <p className="muted small">Réglés par {s.updatedBy} le {dateTimeFr(s.updatedAt)}. Chaque changement est au journal d’audit.</p>}
      </form>
      {!admin && <p className="muted small">Ces réglages se lisent ici ; seul un administrateur les modifie.</p>}
      {admin && <PreparationPointsSettings />}
    </>
  )
}
