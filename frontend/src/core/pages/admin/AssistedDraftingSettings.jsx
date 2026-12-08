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

const seconds = s => (s >= 60 ? `${Math.floor(s / 60)} min ${String(s % 60).padStart(2, '0')} s` : `${s} s`)

/**
 * Administration › Fonctionnalités optionnelles › Rédaction assistée : réglages (RED-13), tracés au journal d'audit, et
 * mesure (RED-11). Visible la rédaction assistée activée seulement (OPT-04). Une tâche retirée ne se demande plus ; une
 * tâche dont les brouillons sont surtout rejetés est signalée.
 */
export default function AssistedDraftingSettings() {
  const [settings, setSettings] = useState(null)
  const [msg, setMsg] = useState(null)
  const [metrics, setMetrics] = useState(null)
  const [days, setDays] = useState(30)
  useEffect(() => {
    Promise.resolve().then(() => api.admin.featureSettings(KEY)).then(setSettings).catch(e => setMsg({ ok: false, text: e.message }))
    Promise.resolve().then(() => api.admin.assistedDraftingMetrics()).then(setMetrics).catch(() => setMetrics(null))
  }, [])
  if (!settings) return msg ? <div className="error" role="alert">{msg.text}</div> : null
  const set = patch => setSettings(s => ({ ...s, ...patch }))
  const toggle = t => set({ tasks: settings.tasks.includes(t) ? settings.tasks.filter(x => x !== t) : [...settings.tasks, t] })
  const save = () => api.admin.saveFeatureSettings(KEY, settings)
    .then(saved => { setSettings(saved); setMsg({ ok: true, text: 'Réglages enregistrés.' }) })
    .catch(e => setMsg({ ok: false, text: e.message }))
  return (
    <section style={{ marginTop: 14 }} aria-label="Rédaction assistée : réglages et mesure">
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

      <h3 className="card-title" style={{ marginTop: 18 }}>Mesure</h3>
      <Measure metrics={metrics} days={days} setDays={setDays} tasks={settings.tasks} />
    </section>
  )
}

/** RED-11 : par tâche, les décisions des brouillons, la part modifiée, les brouillons écartés, la durée des demandes, les articles publiés. */
function Measure({ metrics, days, setDays, tasks }) {
  const shown = metrics?.windows?.find(w => w.days === days)
  if (!shown) return <p className="muted small">Mesure indisponible.</p>
  return <>
    <div className="toolbar" role="group" aria-label="Période de la mesure">
      {[30, 90].map(d => <button key={d} type="button" aria-pressed={days === d} className={days === d ? 'btn small' : 'btn ghost small'}
        onClick={() => setDays(d)}>{d} jours</button>)}
    </div>
    <div className="table-scroll">
      <table className="compact">
        <thead><tr><th>Tâche</th><th>Décidés</th><th>Acceptés</th><th>Corrigés (part modifiée)</th><th>Rejetés</th><th>Expirés</th><th>En attente</th>
          <th>Écartés (forme, faits)</th><th>Demandes</th><th>Durée moyenne</th><th>Articles publiés sous 30 jours</th></tr></thead>
        <tbody>{shown.tasks.map(t => {
          const mostlyRejected = t.decided > 0 && t.rejectedShare >= 50 && tasks.includes(t.task)
          return (
            <tr key={t.task}>
              <td>{t.label}{mostlyRejected && <div className="small" role="note">Surtout rejetée : envisager de retirer cette tâche.</div>}</td>
              <td>{t.decided}</td><td>{t.decided ? `${t.acceptedShare} %` : '—'}</td>
              <td>{t.decided ? `${t.correctedShare} %` : '—'}{t.corrected > 0 && ` (${t.modifiedShare} % du texte)`}</td>
              <td>{t.decided ? `${t.rejectedShare} %` : '—'}</td><td>{t.decided ? `${t.expiredShare} %` : '—'}</td><td>{t.pending}</td>
              <td>{t.discardedSchema}, {t.discardedFacts}</td>
              <td>{t.requests}{t.failed > 0 && <div className="small muted">{t.failed} en échec</div>}</td>
              <td>{t.done === 0 ? '—' : seconds(t.averageSeconds)}{t.done > 0 && <div className="small muted">la plus longue {seconds(t.longestSeconds)}</div>}</td>
              <td>{t.published === null ? '—' : `${t.published} (${t.publishedShare} %)`}</td>
            </tr>)
        })}</tbody>
      </table>
    </div>
    <p className="muted small">Corrigé : le texte retouché à la relecture ; la part modifiée est la moyenne des brouillons corrigés. Expiré : laissé
      sans décision 30 jours. Écartés : brouillons refusés par la validation (forme, fait absent des sources), réessayés une fois.</p>
  </>
}
