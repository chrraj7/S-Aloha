import React, { useEffect, useState } from 'react'
import { api } from '../../../api'
import Notice from '../../components/Notice'

const KEY = 'assisted-drafting'

/** RED-01 : les tâches, dans l'ordre de la règle. */
const TASKS = [{ key: 'article', label: 'Article (incident résolu)' }, { key: 'review', label: 'Revue d’incident majeur (problème relié)' }]
/** RED-13 : réglages numériques et leurs bornes (celles de l'API). */
const NUMBERS = [
  { key: 'comments', label: 'Commentaires envoyés au plus', min: 1, max: 50 },
  { key: 'commentChars', label: 'Caractères par commentaire', min: 200, max: 4000 },
  { key: 'commentsChars', label: 'Caractères des commentaires en tout', min: 1000, max: 32000 },
  { key: 'requestsPerHour', label: 'Demandes par utilisateur et par heure', min: 1, max: 200 },
  { key: 'timeoutMinutes', label: 'Délai d’une demande (minutes)', min: 2, max: 60 },
]

/**
 * Administration › Fonctionnalités optionnelles › Rédaction assistée : réglages (RED-13), tracés au journal d'audit.
 * Visible la rédaction assistée activée seulement (OPT-04). Une tâche retirée ne se demande plus.
 */
export default function AssistedDraftingSettings() {
  const [settings, setSettings] = useState(null)
  const [msg, setMsg] = useState(null)
  useEffect(() => {
    Promise.resolve().then(() => api.admin.featureSettings(KEY)).then(setSettings).catch(e => setMsg({ ok: false, text: e.message }))
  }, [])
  if (!settings) return msg ? <div className="error" role="alert">{msg.text}</div> : null
  const set = patch => setSettings(s => ({ ...s, ...patch }))
  const toggle = t => set({ tasks: settings.tasks.includes(t) ? settings.tasks.filter(x => x !== t) : [...settings.tasks, t] })
  const save = () => api.admin.saveFeatureSettings(KEY, settings)
    .then(saved => { setSettings(saved); setMsg({ ok: true, text: 'Réglages enregistrés.' }) })
    .catch(e => setMsg({ ok: false, text: e.message }))
  return (
    <section style={{ marginTop: 14 }} aria-label="Rédaction assistée : réglages">
      <h3 className="card-title">Réglages</h3>
      <Notice msg={msg} />
      <fieldset className="field"><legend>Tâches proposées</legend>
        {TASKS.map(t => (
          <label key={t.key} className="check">
            <input type="checkbox" checked={settings.tasks.includes(t.key)} onChange={() => toggle(t.key)} /> {t.label}
          </label>))}
      </fieldset>
      <div className="form-grid">
        {NUMBERS.map(n => (
          <div className="field" key={n.key}><label htmlFor={`drafting-${n.key}`}>{n.label}</label>
            <input id={`drafting-${n.key}`} type="number" min={n.min} max={n.max} value={settings[n.key]}
              onChange={e => set({ [n.key]: e.target.value === '' ? '' : Number(e.target.value) })} />
            <small className="field-hint">De {n.min.toLocaleString('fr-FR')} à {n.max.toLocaleString('fr-FR')}.</small></div>))}
      </div>
      <button className="btn" onClick={save}>Enregistrer les réglages</button>
      <p className="muted small">Un brouillon n’est préparé qu’à la demande d’un utilisateur, et n’est visible que de lui jusqu’à sa décision.
        Les commentaires envoyés sont les plus récents, publics et notes de travail.</p>
    </section>
  )
}
