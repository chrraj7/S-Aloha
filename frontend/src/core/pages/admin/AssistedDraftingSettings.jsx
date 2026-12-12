import React, { useEffect, useState } from 'react'
import { api } from '../../../api'
import Notice from '../../components/Notice'
import DataTable from '../../components/DataTable'

const KEY = 'assisted-drafting'

/** RED-01 : les tâches, dans l'ordre de la règle. */
const TASKS = [{ key: 'article', label: 'Article (resolved incident)' }, { key: 'review', label: 'Major incident review (linked problem)' }]
/** RED-13 : réglages numériques et leurs bornes (celles de l'API). */
const NUMBERS = [
  { key: 'comments', label: 'Comments sent at most', min: 1, max: 50 },
  { key: 'commentChars', label: 'Characters per comment', min: 200, max: 4000 },
  { key: 'commentsChars', label: 'Characters of comments in all', min: 1000, max: 32000 },
  { key: 'requestsPerHour', label: 'Requests per user per hour', min: 1, max: 200 },
  { key: 'timeoutMinutes', label: 'Request time limit (minutes)', min: 2, max: 60 },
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
    .then(saved => { setSettings(saved); setMsg({ ok: true, text: 'Settings saved.' }) })
    .catch(e => setMsg({ ok: false, text: e.message }))
  return (
    <section className="feature-tuning" aria-label="Assisted drafting: settings and measurement">
      <h3 className="card-title">Settings</h3>
      <Notice msg={msg} />
      <fieldset className="field"><legend>Proposed tasks</legend>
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
            <small className="field-hint">From {n.min.toLocaleString('en-GB')} to {n.max.toLocaleString('en-GB')}.</small></div>))}
      </div>
      <button className="btn" onClick={save}>Save the settings</button>
      <p className="muted small">A draft is only prepared at a user's request, and is visible only to them until their decision. The comments sent are the most recent, public ones and work notes.</p>

      <h3 className="card-title measure-title">Measurement</h3>
      <Measure metrics={metrics} days={days} setDays={setDays} tasks={settings.tasks} />
    </section>
  )
}

/** RED-11 : par tâche, les décisions des brouillons, la part modifiée, les brouillons écartés, la durée des demandes, les articles publiés. */
function Measure({ metrics, days, setDays, tasks }) {
  const shown = metrics?.windows?.find(w => w.days === days)
  if (!shown) return <p className="muted small">Measurement unavailable.</p>
  return <>
    <div className="toolbar" role="group" aria-label="Measurement period">
      {[30, 90].map(d => <button key={d} type="button" aria-pressed={days === d} className={days === d ? 'btn small' : 'btn ghost small'}
        onClick={() => setDays(d)}>{d} days</button>)}
    </div>
    <DataTable compact rows={shown.tasks} rowKey={t => t.task} columns={[
      { h: 'Task', v: t => <>{t.label}{t.decided > 0 && t.rejectedShare >= 50 && tasks.includes(t.task) &&
        <div className="small" role="note">Mostly rejected: consider removing this task.</div>}</> },
      { h: 'Decided', v: t => t.decided },
      { h: 'Accepted', v: t => t.decided ? `${t.acceptedShare} %` : null },
      { h: 'Corrected (changed share)', v: t => <>{t.decided ? `${t.correctedShare} %` : '—'}{t.corrected > 0 && ` (${t.modifiedShare} % of the text)`}</> },
      { h: 'Rejected', v: t => t.decided ? `${t.rejectedShare} %` : null },
      { h: 'Expired', v: t => t.decided ? `${t.expiredShare} %` : null },
      { h: 'On hold', v: t => t.pending },
      { h: 'Discarded (form, facts)', v: t => `${t.discardedSchema}, ${t.discardedFacts}` },
      { h: 'Requests', v: t => <>{t.requests}{t.failed > 0 && <div className="small muted">{t.failed} failed</div>}</> },
      { h: 'Average duration', v: t => <>{t.done === 0 ? '—' : seconds(t.averageSeconds)}{t.done > 0 && <div className="small muted">longest {seconds(t.longestSeconds)}</div>}</> },
      { h: 'Articles published within 30 days', v: t => t.published === null ? null : `${t.published} (${t.publishedShare} %)` },
    ]} />
    <p className="muted small">Corrected: the text edited during review; the changed share is the average of corrected drafts. Expired: left without a decision for 30 days. Discarded: drafts refused by validation (form, fact missing from the sources), retried once.</p>
  </>
}
