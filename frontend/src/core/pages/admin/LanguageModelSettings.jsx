import React, { useEffect, useState } from 'react'
import { api } from '../../../api'
import { dateTimeFr, numberFr } from '../../fields'
import { Result, SecretField } from './PlatformSettings'
import Loading from '../../components/Loading'
import DataTable from '../../components/DataTable'

const IN_SI = 'On-premises'
const HOSTED = 'Hosted outside'
const FEATURE = { 'language-model': 'Trial', 'assisted-cmdb': 'Assisted CMDB' }

/** OPT-27 : compteurs des appels des 30 derniers jours, tirés des traces. */
function Usage({ version }) {
  const [usage, setUsage] = useState(null)
  useEffect(() => {
    Promise.resolve().then(() => api.admin.languageModelUsage(30)).then(setUsage).catch(() => setUsage({ days: 30, rows: [] }))
  }, [version])
  if (!usage) return null
  if (usage.rows.length === 0) return <p className="muted small">No call to the model in the last {usage.days} days.</p>
  return (
    <>
      <p className="muted small usage-caption">Calls of the last {usage.days} days (traces kept 90 days)</p>
      <DataTable compact wrap={false} caption={`Calls of the last ${usage.days} days`} rows={usage.rows} rowKey={r => r.feature + r.outcome} columns={[
        { h: 'Origin', v: r => FEATURE[r.feature] ?? r.feature },
        { h: 'Issue', cell: 'status', v: r => r.outcome },
        { h: 'Calls', v: r => r.count },
        { h: 'Average duration', v: r => `${numberFr(r.averageMs / 1000, 1)} s` },
        { h: 'Discarded responses', v: r => r.rejected },
        { h: 'Last', v: r => dateTimeFr(r.last) },
      ]} />
    </>
  )
}

/**
 * Administration → Fonctionnalités optionnelles → Modèle de langage (OPT-20, OPT-22, OPT-23, OPT-26, OPT-27) : réglages,
 * avertissement permanent d'un modèle hébergé, essai avec les réglages enregistrés et compteurs des appels.
 */
export default function LanguageModelSettings() {
  const [f, setF] = useState(null)
  const [saved, setSaved] = useState(null)
  const [key, setKey] = useState(null)
  const [confirm, setConfirm] = useState(false)
  const [result, setResult] = useState(null)
  const [error, setError] = useState('')
  const [testing, setTesting] = useState(false)
  const [version, setVersion] = useState(0)
  // Promise.resolve : une erreur de l'appel lui-même reste dans la promesse, affichée, jamais levée au rendu.
  useEffect(() => {
    Promise.resolve().then(() => api.admin.languageModel()).then(s => { setF(s); setSaved(s) }).catch(e => setError(e.message))
  }, [])
  if (!f) return error ? <div className="error" role="alert">{error}</div> : <Loading />
  const set = k => e => setF({ ...f, [k]: e.target.type === 'checkbox' ? e.target.checked : e.target.value })
  // OPT-22 : passer à « hébergé » demande une confirmation explicite, à chaque passage.
  const needsConfirm = f.location === HOSTED && saved.location !== HOSTED
  const save = () => {
    setResult(null)
    api.admin.saveLanguageModel({
      enabled: f.enabled, location: f.location, url: f.url, model: f.model, key: key === null ? undefined : key,
      timeoutSeconds: Number(f.timeoutSeconds), maxResponseKb: Number(f.maxResponseKb), confirmHosted: needsConfirm && confirm,
    })
      .then(s => { setF(s); setSaved(s); setKey(null); setConfirm(false); setError(''); setResult({ ok: true, message: 'Settings saved.' }) })
      .catch(e => setError(e.message))
  }
  const test = () => {
    setResult(null); setTesting(true)
    api.admin.testLanguageModel().then(setResult).catch(e => setError(e.message))
      .finally(() => { setTesting(false); setVersion(v => v + 1) })
  }
  return (
    <div className="card gap-below">
      <h2 className="card-title">Language model</h2>
      <p className="muted small">The model the Assisted CMDB uses, in the chat completion format (Ollama, vLLM, LocalAI, llama.cpp or a hosted offer). Before each request, addresses, host names, serial numbers, accounts and emails are replaced by tokens</p>
      {saved.dataLeavesSi && (
        <div className="notice warn" role="status"><b>The data sent to the model leaves the IT estate.</b> Record this processing in the register of processing activities.{saved.hostedConfirmedAt && <> Confirmed on {dateTimeFr(saved.hostedConfirmedAt)} by {saved.hostedConfirmedBy}.</>}</div>
      )}
      {error && <div className="error" role="alert">{error}</div>}
      <label className="inline-check">
        <input type="checkbox" checked={f.enabled} onChange={set('enabled')} /> Model switched on</label>
      <div className="row3">
        <div className="field"><label htmlFor="lm-location">Emplacement</label>
          <select id="lm-location" value={f.location} onChange={set('location')}>
            <option value={IN_SI}>{IN_SI}</option><option value={HOSTED}>{HOSTED}</option>
          </select></div>
        <div className="field"><label htmlFor="lm-url">Address of the model's API</label>
          <input id="lm-url" value={f.url} onChange={set('url')} placeholder="http://modele.interne:11434/v1" /></div>
        <div className="field"><label htmlFor="lm-model">Model</label>
          <input id="lm-model" value={f.model} onChange={set('model')} placeholder="qwen2.5:7b" /></div>
      </div>
      {needsConfirm && (
        <label className="inline-check small">
          <input type="checkbox" checked={confirm} onChange={e => setConfirm(e.target.checked)} />
          I confirm that the data sent to the model leaves the IT estate, and that this processing will be recorded in the register of processing activities.</label>
      )}
      <div className="row3">
        <SecretField id="lm-key" label="Key (optional)" stored={f.hasKey} value={key} onChange={setKey} />
        <div className="field"><label htmlFor="lm-timeout">Request time limit (s)</label>
          <input id="lm-timeout" type="number" min="10" max="300" value={f.timeoutSeconds} onChange={set('timeoutSeconds')} /></div>
        <div className="field"><label htmlFor="lm-max">Maximum size of a response (KB)</label>
          <input id="lm-max" type="number" min="1" max="1024" value={f.maxResponseKb} onChange={set('maxResponseKb')} /></div>
      </div>
      <button className="btn" onClick={save} disabled={needsConfirm && !confirm}>Save</button>{' '}
      <button className="btn ghost" onClick={test} disabled={testing || !saved.url || !saved.model}>
        {testing ? 'Trial in progress…' : 'Try the model'}</button>
      {saved.updatedAt && <p className="muted small">Changed on {dateTimeFr(saved.updatedAt)} by {saved.updatedBy}. The trial uses the saved settings, even when switched off.</p>}
      <Result r={result} />
      <Usage version={version} />
    </div>
  )
}
