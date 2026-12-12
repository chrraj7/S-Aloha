import React, { useEffect, useState, useId } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../api'
import { useFeatures } from '../features'
import AccessTokens from './AccessTokens'
import Notice from '../components/Notice'
import Loading from '../components/Loading'

const MODES = [
  { value: 'None', label: 'No email', hint: 'Notifications stay in the application (bell).' },
  { value: 'Immediate', label: 'Immediate', hint: 'An email at the next scan (a few minutes) as soon as a notification concerns you.' },
  { value: 'Daily digest', label: 'Daily digest', hint: 'One email a day, with the notifications of the last 24 hours.' },
]

/**
 * SOC-22 : mes préférences — les notifications par courriel (aucun, immédiat, résumé quotidien) ;
 * l'accès de l'assistant (MCP-03), la fonctionnalité activée (constat 74 de l'audit du 2026-11-30).
 */
export default function Preferences() {
  const uid = useId() // identifiants uniques : le composant peut être rendu deux fois
  const [p, setP] = useState(null)
  const [msg, setMsg] = useState(null)
  const mcp = useFeatures().has('mcp-server')
  useEffect(() => { api.preferences.mail().then(setP).catch(e => setMsg({ ok: false, text: e.message })) }, [])
  if (!p) return msg ? <div className="error" role="alert">{msg.text}</div> : <Loading />
  const save = () => api.preferences.saveMail({ mode: p.mode, address: p.address || null })
    .then(r => { setP(r); setMsg({ ok: true, text: 'Preferences saved.' }) }).catch(e => setMsg({ ok: false, text: e.message }))
  return (
    <>
      <h1 className="page-title">My preferences</h1>
      <p className="page-sub">{mcp ? 'Your email notifications and your assistant\'s access to S-Aloha.' : 'Your email notifications.'}</p>
      {!p.mailEnabled && <div className="notice warn" role="status">Sending emails is not switched on by the administrator yet: your choice will apply as soon as it is.</div>}
      <Notice msg={msg} />
      <div className="card">
        <fieldset className="bare-fieldset">
          <legend className="card-title">Email notifications</legend>
          <p className="muted small">The same as the bell, never beyond what you can see.</p>
          {MODES.map(m => (
            <label key={m.value} className="choice-option">
              <input type="radio" name="mail-mode" checked={p.mode === m.value} onChange={() => setP({ ...p, mode: m.value })} />
              <span><b>{m.label}</b><br /><span className="muted small">{m.hint}</span></span>
            </label>))}
        </fieldset>
        {p.mode !== 'None' && <div className="field"><label htmlFor={uid + '-address'}>Receiving address</label>
          <input id={uid + '-address'} type="email" autoComplete="email" value={p.address ?? ''} onChange={e => setP({ ...p, address: e.target.value })} placeholder="first.last@example.org" /></div>}
        <button className="btn" onClick={save} disabled={p.mode !== 'None' && !p.address?.trim()}>Save</button>
      </div>
      {/* MCP-03 : les jetons ont leur page (Réglages › Mon compte), la fonctionnalité activée seulement (OPT-04). */}
      {mcp && <div className="card gap-above">
        <h2 className="card-title">Query S-Aloha from your assistant</h2>
        <p className="muted small">An MCP-compatible assistant reads your tickets, the knowledge base or the impact of a CI, with your permissions, without writing anything. Setting up takes three steps: a token, the configuration, a check.</p>
        <Link className="btn ghost small" to="/preferences/tokens">Set up or manage my tokens</Link>
      </div>}
    </>
  )
}

/** MCP-03 : Réglages › Mon compte › Jetons d’accès — la fonctionnalité activée seulement (OPT-04). */
export function AccessTokensPage() {
  const mcp = useFeatures().has('mcp-server')
  return (
    <>
      <h1 className="page-title">Access tokens</h1>
      <p className="page-sub">An MCP-compatible assistant reads S-Aloha with your permissions, without writing anything. Three steps to get it going; each token is revoked here.</p>
      {mcp ? <AccessTokens /> : <div className="notice info" role="status">The MCP server is not switched on by the administrator.</div>}
    </>
  )
}
