import React, { useEffect, useState } from 'react'
import { api } from '../../api'
import { dateTimeFr } from '../fields'
import CopyButton from '../components/CopyButton'
import Notice from '../components/Notice'
import { confirmAction } from '../components/ConfirmDialog'
import DataTable from '../components/DataTable'

const DURATIONS = [7, 30, 90]
const PLACEHOLDER = '<your token>'

/** Ce que l'assistant peut lire (MCP-05), en mots de l'utilisateur. */
const TOOLS = [
  ['Search', 'in records and knowledge, like the S-Aloha search.'],
  ['Open a record', 'by its reference (INC-2026-0042…), with its links and its comments.'],
  ['Find similar cases', 'to an incident, a problem or an article.'],
  ['Lister mon travail', 'like the “My work” part of the console.'],
  ['Measure the impact of a CI', 'services, dependencies, open incidents and changes.'],
  ['Read assisted triage', 'of an incident, when triage is switched on.'],
  // CAR-21
  ['Read the map', 'of a service or a CI, in three tiers; for a service, its continuity gaps and its rebuild order.'],
]

/** Exemple de configuration d'un client MCP qui lit une liste `mcpServers` en JSON. */
export const mcpConfig = (server, token) => JSON.stringify({
  mcpServers: { 's-aloha': { type: 'http', url: server, headers: { Authorization: `Bearer ${token}` } } },
}, null, 2)

/**
 * MCP-03, MCP-09 : jetons d'accès personnels du serveur MCP. `admin` : tous les jetons actifs
 * (Administration › Fonctionnalités optionnelles) ; sinon, la mise en route de l'utilisateur
 * en trois étapes (constat 72 de l'audit du 2026-11-30) : créer un jeton, configurer
 * l'assistant avec un exemple prérempli, vérifier par la dernière utilisation. Le jeton n'est
 * montré qu'une fois, juste après sa création.
 */
export default function AccessTokens({ admin = false }) {
  const [list, setList] = useState(null)
  const [name, setName] = useState('')
  const [days, setDays] = useState(30)
  const [secret, setSecret] = useState(null)
  const [msg, setMsg] = useState(null)
  const [check, setCheck] = useState(null)
  const load = () => (admin ? api.tokens.all() : api.tokens.mine()).then(r => { setList(r); return r })
    .catch(e => { setMsg({ ok: false, text: e.message }); return null })
  useEffect(() => { load() }, [admin])   // eslint-disable-line react-hooks/exhaustive-deps
  const server = `${window.location.origin}/mcp`

  const create = () => api.tokens.create({ name: name.trim(), days })
    .then(r => { setSecret(r.secret); setName(''); setMsg(null); setCheck(null); load() })
    .catch(e => setMsg({ ok: false, text: e.message }))
  const revoke = t => confirmAction({ title: `Revoke the token “${t.name}”?`, body: 'The client that uses it loses access at the next call.', confirmLabel: 'Revoke', danger: true })
    .then(ok => ok && (admin ? api.tokens.revokeAny(t.id) : api.tokens.revoke(t.id))
      .then(() => { setMsg({ ok: true, text: `Token “${t.name}” revoked.` }); load() })
      .catch(e => setMsg({ ok: false, text: e.message })))
  // Étape 3 : relit la liste ; un jeton dont la dernière utilisation est renseignée a servi.
  const verify = () => load().then(r => {
    if (!r) return
    const used = r.filter(t => t.lastUsedAt).sort((a, b) => b.lastUsedAt.localeCompare(a.lastUsedAt))[0]
    setCheck(!r.length ? { ok: false, text: 'No active token: create one in step 1.' }
      : used ? { ok: true, text: `It works: the server received a call with the token “${used.name}”, on ${dateTimeFr(used.lastUsedAt)}.` }
        : { ok: false, text: 'No call received yet. Check the server address and the Authorization header, ask the assistant a question, then check again.' })
  })

  const message = <Notice msg={msg} />
  const table = list && (list.length === 0 ? <p className="muted small">No active token.</p> : (
    <DataTable rows={list} columns={[
      admin && { h: 'Account', v: t => t.displayName || t.username },
      { h: 'Name', cell: 'title', v: t => t.name },
      { h: 'Created on', v: t => dateTimeFr(t.createdAt) },
      { h: 'Expires on', v: t => dateTimeFr(t.expiresAt) },
      { h: 'Last used', v: t => t.lastUsedAt ? dateTimeFr(t.lastUsedAt) : 'never' },
      { h: 'Actions', hidden: true, cell: 'actions',
        v: t => <button className="btn ghost small" onClick={() => revoke(t)} aria-label={`Revoke the token “${t.name}”`}>Revoke</button> },
    ]} />))

  if (admin) return (
    <div className="card gap-above">
      <h2 className="card-title">Active access tokens</h2>
      {message}
      {table}
    </div>
  )

  const config = mcpConfig(server, secret ?? PLACEHOLDER)
  return (
    <>
      {message}
      <ol className="setup-steps">
        <li className="card">
          <h2 className="card-title"><span className="setup-step-n" aria-hidden="true">1</span> Create your token</h2>
          <p className="muted small">One token per assistant or per workstation: it is revoked on its own, without affecting the others.</p>
          <div className="setup-form">
            <div className="field"><label htmlFor="token-name">Token name</label>
              <input id="token-name" value={name} maxLength={100} onChange={e => setName(e.target.value)} placeholder="E.g.: my editor's assistant" /></div>
            <div className="field"><label htmlFor="token-days">Duration</label>
              <select id="token-days" value={days} onChange={e => setDays(Number(e.target.value))}>
                {DURATIONS.map(d => <option key={d} value={d}>{d} days</option>)}
              </select></div>
            <button className="btn" onClick={create} disabled={!name.trim()}>Create a token</button>
          </div>
          {secret && <div className="notice warn" role="alert">
            <b>Copy this token now: it will not be shown again.</b><br />
            <code data-testid="token-secret">{secret}</code> <CopyButton text={secret} label="Copy the token" />{' '}
            <button className="btn ghost small" onClick={() => setSecret(null)}>I have copied the token</button>
          </div>}
        </li>
        <li className="card">
          <h2 className="card-title"><span className="setup-step-n" aria-hidden="true">2</span> Configure your assistant</h2>
          <p className="small">Server address: <code>{server}</code> <CopyButton text={server} label="Copy the address" /></p>
          <p className="small">In the MCP server settings of your assistant (often a JSON file, section <code>mcpServers</code>), add:</p>
          <pre className="code-block" data-testid="mcp-config">{config}</pre>
          <p className="small"><CopyButton text={config} label="Copy the configuration" />{' '}
            <span className="muted">{secret ? 'The token created is already in it.' : `Replace ${PLACEHOLDER} with the token created in step 1.`}</span></p>
          <details className="setup-details">
            <summary>What the assistant will be able to read</summary>
            <ul>{TOOLS.map(([what, hint]) => <li key={what}><b>{what}</b>: {hint}</li>)}</ul>
            <p className="muted small">Nothing is written into S-Aloha. The assistant sees what you see, with your permissions and your perimeters; 60 calls per minute at most, 20 results per call.</p>
          </details>
        </li>
        <li className="card">
          <h2 className="card-title"><span className="setup-step-n" aria-hidden="true">3</span> Check</h2>
          <p className="small">Ask your assistant a question, for example “What are my open cases in S-Aloha?”. Its first call shows in “Last used”.</p>
          <p><button className="btn subtle" onClick={verify}>Check</button></p>
          {check && <div className={check.ok ? 'notice ok' : 'notice warn'} role="status">{check.text}</div>}
          {table}
        </li>
      </ol>
    </>
  )
}
