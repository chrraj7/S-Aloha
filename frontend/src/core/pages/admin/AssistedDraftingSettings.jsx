import React, { useEffect, useState } from 'react'
import { api } from '../../../api'
import Notice from '../../components/Notice'
import DataTable from '../../components/DataTable'

const KEY = 'assisted-drafting'

/** RED-01 : les tâches, dans l'ordre de la règle. */
const TASKS = [
  { key: 'article', label: 'Article (incident résolu)' }, { key: 'review', label: 'Revue d’incident majeur (problème relié)' },
  // SCM-50, SCM-51 : les trois tâches de la continuité des services, à proposer une fois calibrées.
  { key: 'exercise-scenario', label: 'Scénario d’exercice (exercice planifié)' },
  { key: 'situation-report', label: 'Point de situation (opération en cours)' },
  { key: 'exercise-feedback', label: 'Retour d’expérience (exercice réalisé)' },
]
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
 * `panels` (page des fonctionnalités) : réglages et mesure deviennent deux panneaux d'onglets — `panels.settings` et
 * `panels.measure` donnent leurs attributs, `show` dit lequel est à l'écran. Les deux restent montés : passer d'un
 * onglet à l'autre ne perd pas une saisie en cours.
 */
export default function AssistedDraftingSettings({ panels, show } = {}) {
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
  // Dans la page : chaque partie est un panneau d'onglet, masqué quand l'autre est à l'écran.
  const part = id => (panels ? { ...panels[id], hidden: show !== id } : {})
  const body = <>
    <div {...part('settings')}>
      {!panels && <h3 className="card-title">Réglages</h3>}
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
    </div>
    <div {...part('measure')}>
      {!panels && <h3 className="card-title measure-title">Mesure</h3>}
      <Measure metrics={metrics} days={days} setDays={setDays} tasks={settings.tasks} />
    </div>
  </>
  return panels ? body : <section className="feature-tuning" aria-label="Rédaction assistée : réglages et mesure">{body}</section>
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
    <DataTable compact caption={`Mesure de la rédaction assistée sur ${days} jours`} rows={shown.tasks} rowKey={t => t.task} columns={[
      { h: 'Tâche', v: t => <>{t.label}{t.decided > 0 && t.rejectedShare >= 50 && tasks.includes(t.task) &&
        <div className="small" role="note">Surtout rejetée : envisager de retirer cette tâche.</div>}</> },
      { h: 'Décidés', v: t => t.decided },
      { h: 'Acceptés', v: t => t.decided ? `${t.acceptedShare} %` : null },
      { h: 'Corrigés (part modifiée)', v: t => <>{t.decided ? `${t.correctedShare} %` : '—'}{t.corrected > 0 && ` (${t.modifiedShare} % du texte)`}</> },
      { h: 'Rejetés', v: t => t.decided ? `${t.rejectedShare} %` : null },
      { h: 'Expirés', v: t => t.decided ? `${t.expiredShare} %` : null },
      { h: 'En attente', v: t => t.pending },
      { h: 'Écartés (forme, faits)', v: t => `${t.discardedSchema}, ${t.discardedFacts}` },
      { h: 'Demandes', v: t => <>{t.requests}{t.failed > 0 && <div className="small muted">{t.failed} en échec</div>}</> },
      { h: 'Durée moyenne', v: t => <>{t.done === 0 ? '—' : seconds(t.averageSeconds)}{t.done > 0 && <div className="small muted">la plus longue {seconds(t.longestSeconds)}</div>}</> },
      { h: 'Articles publiés sous 30 jours', v: t => t.published === null ? null : `${t.published} (${t.publishedShare} %)` },
    ]} />
    <p className="muted small">Corrigé : le texte retouché à la relecture ; la part modifiée est la moyenne des brouillons corrigés. Expiré : laissé
      sans décision 30 jours. Écartés : brouillons refusés par la validation (forme, fait absent des sources), réessayés une fois.</p>
  </>
}
