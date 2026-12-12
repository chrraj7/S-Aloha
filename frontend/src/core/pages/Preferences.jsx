import React, { useEffect, useState, useId } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../api'
import { useFeatures } from '../features'
import AccessTokens from './AccessTokens'
import Notice from '../components/Notice'
import Loading from '../components/Loading'

const MODES = [
  { value: 'Aucun', label: 'Aucun courriel', hint: 'Les notifications restent dans l’application (cloche).' },
  { value: 'Immédiat', label: 'Immédiat', hint: 'Un courriel au relevé suivant (quelques minutes) dès qu’une notification vous concerne.' },
  { value: 'Résumé quotidien', label: 'Résumé quotidien', hint: 'Un seul courriel par jour, avec les notifications des dernières 24 heures.' },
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
    .then(r => { setP(r); setMsg({ ok: true, text: 'Préférences enregistrées.' }) }).catch(e => setMsg({ ok: false, text: e.message }))
  return (
    <>
      <h1 className="page-title">Mes préférences</h1>
      <p className="page-sub">{mcp ? 'Vos notifications par courriel et l’accès de votre assistant à S-Aloha.' : 'Vos notifications par courriel.'}</p>
      {!p.mailEnabled && <div className="notice warn" role="status">L’envoi de courriels n’est pas encore activé par l’administrateur : votre choix sera appliqué dès son activation.</div>}
      <Notice msg={msg} />
      <div className="card">
        <fieldset style={{ border: 0, padding: 0, margin: 0 }}>
          <legend className="card-title">Notifications par courriel</legend>
          <p className="muted small">Les mêmes que la cloche, jamais au-delà de ce que vous pouvez consulter.</p>
          {MODES.map(m => (
            <label key={m.value} style={{ display: 'flex', gap: 8, alignItems: 'flex-start', marginBottom: 8 }}>
              <input type="radio" name="mail-mode" style={{ width: 'auto', marginTop: 3 }} checked={p.mode === m.value} onChange={() => setP({ ...p, mode: m.value })} />
              <span><b>{m.label}</b><br /><span className="muted small">{m.hint}</span></span>
            </label>))}
        </fieldset>
        {p.mode !== 'Aucun' && <div className="field"><label htmlFor={uid + '-address'}>Adresse de réception</label>
          <input id={uid + '-address'} type="email" autoComplete="email" value={p.address ?? ''} onChange={e => setP({ ...p, address: e.target.value })} placeholder="prenom.nom@example.org" /></div>}
        <button className="btn" onClick={save} disabled={p.mode !== 'Aucun' && !p.address?.trim()}>Enregistrer</button>
      </div>
      {/* MCP-03 : les jetons ont leur page (Réglages › Mon compte), la fonctionnalité activée seulement (OPT-04). */}
      {mcp && <div className="card" style={{ marginTop: 16 }}>
        <h2 className="card-title">Interroger S-Aloha depuis votre assistant</h2>
        <p className="muted small">Un assistant compatible MCP lit vos tickets, la connaissance ou l’impact d’un CI, avec vos droits,
          sans rien écrire. La mise en route tient en trois étapes : un jeton, la configuration, une vérification.</p>
        <Link className="btn ghost small" to="/preferences/tokens">Mettre en route ou gérer mes jetons</Link>
      </div>}
    </>
  )
}

/** MCP-03 : Réglages › Mon compte › Jetons d’accès — la fonctionnalité activée seulement (OPT-04). */
export function AccessTokensPage() {
  const mcp = useFeatures().has('mcp-server')
  return (
    <>
      <h1 className="page-title">Jetons d’accès</h1>
      <p className="page-sub">Un assistant compatible MCP lit S-Aloha avec vos droits, sans rien y écrire. Trois étapes pour le mettre en route ; chaque jeton se révoque ici.</p>
      {mcp ? <AccessTokens /> : <div className="notice info" role="status">Le serveur MCP n’est pas activé par l’administrateur.</div>}
    </>
  )
}
