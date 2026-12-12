import React, { useEffect, useState } from 'react'
import { api } from '../../../api'
import Notice from '../../components/Notice'
import DataTable from '../../components/DataTable'
import { numberFr } from '../../fields'

const KEY = 'assisted-cmdb'

/** CMA-02 : les tâches, dans l'ordre de la liste. */
const TASKS = [
  { key: 'rename', label: 'Rename' }, { key: 'normalize', label: 'Normalise' }, { key: 'reclassify', label: 'Reclassify' },
  { key: 'merge', label: 'Merge' }, { key: 'relate', label: 'Link' }, { key: 'criticality', label: 'Criticality' },
]
/** CMA-12 : réglages numériques et leurs bornes. */
const NUMBERS = [
  { key: 'maxItems', label: 'CIs at most per analysis', min: 20, max: 500 },
  { key: 'pairsPerRequest', label: 'Pairs at most per request (Merge)', min: 10, max: 50 },
]
const seconds = s => (s >= 60 ? `${Math.floor(s / 60)} min ${String(s % 60).padStart(2, '0')} s` : `${s} s`)

/**
 * Administration › Fonctionnalités optionnelles › CMDB assistée : réglages (CMA-12) et mesure (CMA-10). Visible la CMDB
 * assistée activée seulement (OPT-04). Une tâche dont les propositions sont surtout rejetées est signalée : la retirer
 * se décide ici.
 */
export default function AssistedCmdbSettings() {
  const [settings, setSettings] = useState(null)
  const [metrics, setMetrics] = useState(null)
  const [days, setDays] = useState(30)
  const [msg, setMsg] = useState(null)
  useEffect(() => {
    // Une erreur, même à l'appel, se lit comme un refus : la page des fonctionnalités reste affichée.
    Promise.resolve().then(() => api.admin.featureSettings(KEY)).then(setSettings).catch(e => setMsg({ ok: false, text: e.message }))
    Promise.resolve().then(() => api.admin.assistedCmdbMetrics()).then(setMetrics).catch(() => setMetrics(null))
  }, [])
  if (!settings) return msg ? <div className="error" role="alert">{msg.text}</div> : null
  const set = patch => setSettings(s => ({ ...s, ...patch }))
  const toggle = t => set({ tasks: settings.tasks.includes(t) ? settings.tasks.filter(x => x !== t) : [...settings.tasks, t] })
  const save = () => api.admin.saveFeatureSettings(KEY, settings)
    .then(saved => { setSettings(saved); setMsg({ ok: true, text: 'Settings saved.' }) })
    .catch(e => setMsg({ ok: false, text: e.message }))
  const shown = metrics?.windows?.find(w => w.days === days)
  return (
    <section className="feature-tuning" aria-label="Assisted CMDB: settings and measurement">
      <h3 className="card-title">Settings</h3>
      <Notice msg={msg} />
      <fieldset className="field"><legend>Tasks proposed to managers</legend>
        {TASKS.map(t => (
          <label key={t.key} className="check">
            <input type="checkbox" checked={settings.tasks.includes(t.key)} onChange={() => toggle(t.key)} /> {t.label}
          </label>))}
      </fieldset>
      <div className="form-grid">
        {NUMBERS.map(n => (
          <div className="field" key={n.key}><label htmlFor={`cmdb-${n.key}`}>{n.label}</label>
            <input id={`cmdb-${n.key}`} type="number" min={n.min} max={n.max} value={settings[n.key]}
              onChange={e => set({ [n.key]: e.target.value === '' ? '' : Number(e.target.value) })} />
            <small className="field-hint">From {n.min} to {n.max}.</small></div>))}
      </div>
      <div className="field">
        <label className="check"><input type="checkbox" checked={!!settings.stagingHelp} onChange={e => set({ stagingHelp: e.target.checked })} /> Staging area help: propose a candidate CI or a type for assets left in the staging area by a discovery</label>
      </div>
      <button className="btn" onClick={save}>Save the settings</button>

      <h3 className="card-title measure-title">Measurement</h3>
      {!shown ? <p className="muted small">Measurement unavailable.</p> : <>
        {/* Constat 90 : un choix de période, pas des onglets. */}
        <div className="toolbar" role="group" aria-label="Measurement period">
          {[30, 90].map(d => <button key={d} type="button" aria-pressed={days === d} className={days === d ? 'btn small' : 'btn ghost small'}
            onClick={() => setDays(d)}>{d} days</button>)}
        </div>
        <DataTable compact rows={shown.tasks} rowKey={t => t.task} columns={[
          { h: 'Task', v: t => {
            const offered = t.task === 'staging' ? settings.stagingHelp : settings.tasks.includes(t.task)
            return <>{t.label}{t.decided > 0 && t.rejectedShare >= 50 && offered && <div className="small" role="note">Mostly rejected: consider removing this task.</div>}</>
          } },
          { h: 'Decided', v: t => t.decided },
          { h: 'Accepted', v: t => `${t.acceptedShare} %` },
          { h: 'Corrected', v: t => `${t.correctedShare} %` },
          { h: 'Rejected', v: t => `${t.rejectedShare} %` },
          { h: 'Expired', v: t => `${t.expiredShare} %` },
          { h: 'On hold', v: t => t.pending },
          { h: 'Non-conforming responses', v: t => <>{t.responses === 0 ? '—' : `${t.nonConformingShare} % (${t.nonConforming}/${t.responses})`}
            {t.failedCalls > 0 && <div className="small muted">{t.failedCalls} failed call(s)</div>}</> },
          { h: 'Average call', v: t => t.calls === 0 ? null : `${numberFr(t.averageCallMs / 1000, 1)} s` },
        ]} />
        <p className="small">Analyses completed: <b>{shown.analyses.done}</b>
          {shown.analyses.done > 0 && <> — average duration {seconds(shown.analyses.averageSeconds)}, longest {seconds(shown.analyses.longestSeconds)}</>}
          {shown.analyses.failed > 0 && <>; failed: {shown.analyses.failed}</>}.</p>
        <p className="muted small">Expired: left without a decision for 30 days. Pending: still open. Non-conforming responses: rejected by schema validation, retried once.</p>
      </>}
    </section>
  )
}
