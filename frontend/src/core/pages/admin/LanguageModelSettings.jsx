import React, { useEffect, useState } from 'react'
import { api } from '../../../api'
import { dateTimeFr, numberFr } from '../../fields'
import { Result, SecretField } from './PlatformSettings'
import Loading from '../../components/Loading'
import DataTable from '../../components/DataTable'

const IN_SI = 'Dans le SI'
const HOSTED = 'Hébergé hors du SI'
const FEATURE = { 'language-model': 'Essai', 'assisted-cmdb': 'CMDB assistée', 'assisted-drafting': 'Rédaction assistée' }

/** OPT-27 : compteurs des appels des 30 derniers jours, tirés des traces. */
function Usage({ version }) {
  const [usage, setUsage] = useState(null)
  useEffect(() => {
    Promise.resolve().then(() => api.admin.languageModelUsage(30)).then(setUsage).catch(() => setUsage({ days: 30, rows: [] }))
  }, [version])
  if (!usage) return null
  if (usage.rows.length === 0) return <p className="muted small">Aucun appel au modèle ces {usage.days} derniers jours.</p>
  return (
    <>
      <p className="muted small usage-caption">Appels des {usage.days} derniers jours (traces gardées 90 jours)</p>
      <DataTable compact wrap={false} caption={`Appels des ${usage.days} derniers jours`} rows={usage.rows} rowKey={r => r.feature + r.outcome} columns={[
        { h: 'Origine', v: r => FEATURE[r.feature] ?? r.feature },
        { h: 'Issue', cell: 'status', v: r => r.outcome },
        { h: 'Appels', v: r => r.count },
        { h: 'Durée moyenne', v: r => `${numberFr(r.averageMs / 1000, 1)} s` },
        { h: 'Réponses écartées', v: r => r.rejected },
        { h: 'Dernier', v: r => dateTimeFr(r.last) },
      ]} />
    </>
  )
}

/**
 * Administration → Fonctionnalités optionnelles → Modèle de langage (OPT-20, OPT-22, OPT-23, OPT-26, OPT-27) : réglages,
 * avertissement permanent d'un modèle hébergé, essai avec les réglages enregistrés et compteurs des appels.
 * `onSaved` prévient la page des fonctionnalités, qui relit leur état.
 */
export default function LanguageModelSettings({ onSaved }) {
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
      .then(s => { setF(s); setSaved(s); setKey(null); setConfirm(false); setError(''); setResult({ ok: true, message: 'Réglages enregistrés.' }); onSaved?.() })
      .catch(e => setError(e.message))
  }
  const test = () => {
    setResult(null); setTesting(true)
    api.admin.testLanguageModel().then(setResult).catch(e => setError(e.message))
      .finally(() => { setTesting(false); setVersion(v => v + 1) })
  }
  const state = !saved.url || !saved.model ? ['t-closed', 'Non réglé'] : saved.enabled ? ['t-done', 'Activé'] : ['t-closed', 'Désactivé']
  return (
    <div className={'card gap-below feature-card ' + state[0]}>
      <h2 className="card-title" tabIndex={-1}>Modèle de langage <span className={'badge ' + state[0]}>{state[1]}</span></h2>
      <p className="feature-what">Le modèle dont se servent la CMDB assistée et la rédaction assistée, au format de complétion de conversation
        (Ollama, vLLM, LocalAI, llama.cpp ou une offre hébergée). Avant chaque envoi, les adresses, noms d’hôte, numéros de série, comptes et
        courriels sont remplacés par des jetons ; aucun secret du coffre n’est envoyé.</p>
      {saved.dataLeavesSi && (
        <div className="notice warn" role="status"><b>Les données envoyées au modèle quittent le SI.</b> Inscrire ce traitement au registre des
          traitements.{saved.hostedConfirmedAt && <> Confirmé le {dateTimeFr(saved.hostedConfirmedAt)} par {saved.hostedConfirmedBy}.</>}</div>
      )}
      {error && <div className="error" role="alert">{error}</div>}
      <label className="inline-check">
        <input type="checkbox" checked={f.enabled} onChange={set('enabled')} /> Modèle activé</label>
      <div className="row3">
        <div className="field"><label htmlFor="lm-location">Emplacement</label>
          <select id="lm-location" value={f.location} onChange={set('location')}>
            <option value={IN_SI}>{IN_SI}</option><option value={HOSTED}>{HOSTED}</option>
          </select></div>
        <div className="field"><label htmlFor="lm-url">Adresse de l’API du modèle</label>
          <input id="lm-url" value={f.url} onChange={set('url')} placeholder="http://modele.interne:11434/v1" /></div>
        <div className="field"><label htmlFor="lm-model">Modèle</label>
          <input id="lm-model" value={f.model} onChange={set('model')} placeholder="qwen2.5:7b" /></div>
      </div>
      {needsConfirm && (
        <label className="inline-check small">
          <input type="checkbox" checked={confirm} onChange={e => setConfirm(e.target.checked)} />
          Je confirme que les données envoyées au modèle quittent le SI, et que ce traitement sera inscrit au registre des traitements.</label>
      )}
      <div className="row3">
        <SecretField id="lm-key" label="Clé (facultative)" stored={f.hasKey} value={key} onChange={setKey} />
        <div className="field"><label htmlFor="lm-timeout">Délai d’une requête (s)</label>
          <input id="lm-timeout" type="number" min="10" max="300" value={f.timeoutSeconds} onChange={set('timeoutSeconds')} /></div>
        <div className="field"><label htmlFor="lm-max">Taille maximale d’une réponse (Ko)</label>
          <input id="lm-max" type="number" min="1" max="1024" value={f.maxResponseKb} onChange={set('maxResponseKb')} /></div>
      </div>
      <button className="btn" onClick={save} disabled={needsConfirm && !confirm}>Enregistrer</button>{' '}
      <button className="btn ghost" onClick={test} disabled={testing || !saved.url || !saved.model}>
        {testing ? 'Essai en cours…' : 'Essayer le modèle'}</button>
      {saved.updatedAt && <p className="muted small">Modifié le {dateTimeFr(saved.updatedAt)} par {saved.updatedBy}. L’essai utilise les réglages enregistrés, même désactivés.</p>}
      {(!saved.url || !saved.model) && <p className="muted small">L’essai utilise les réglages enregistrés : enregistrez d’abord une adresse et un modèle.</p>}
      <Result r={result} />
      <Usage version={version} />
    </div>
  )
}
