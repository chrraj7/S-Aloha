import React, { useEffect, useState } from 'react'
import { api } from '../../api'
import { dateTimeFr } from '../fields'
import CopyButton from '../components/CopyButton'
import Notice from '../components/Notice'
import { confirmAction } from '../components/ConfirmDialog'

const DURATIONS = [7, 30, 90]
const PLACEHOLDER = '<votre jeton>'

/** Ce que l'assistant peut lire (MCP-05), en mots de l'utilisateur. */
const TOOLS = [
  ['Chercher', 'dans les enregistrements et la connaissance, comme la recherche de S-Aloha.'],
  ['Ouvrir une fiche', 'par sa référence (INC-2026-0042…), avec ses liens et ses commentaires.'],
  ['Trouver des cas similaires', 'à un incident, un problème ou un article.'],
  ['Lister mon travail', 'comme la partie « Mon travail » de la console.'],
  ['Mesurer l’impact d’un CI', 'services, dépendances, incidents et changements ouverts.'],
  ['Lire le tri assisté', 'd’un incident, quand le tri est activé.'],
  // CAR-21
  ['Lire la carte', 'd’un service ou d’un CI, en trois tiers ; pour un service, ses écarts de continuité et son ordre de reconstruction.'],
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
  const revoke = t => confirmAction({ title: `Révoquer le jeton « ${t.name} » ?`, body: 'Le client qui s’en sert perd l’accès à l’appel suivant.', confirmLabel: 'Révoquer', danger: true })
    .then(ok => ok && (admin ? api.tokens.revokeAny(t.id) : api.tokens.revoke(t.id))
      .then(() => { setMsg({ ok: true, text: `Jeton « ${t.name} » révoqué.` }); load() })
      .catch(e => setMsg({ ok: false, text: e.message })))
  // Étape 3 : relit la liste ; un jeton dont la dernière utilisation est renseignée a servi.
  const verify = () => load().then(r => {
    if (!r) return
    const used = r.filter(t => t.lastUsedAt).sort((a, b) => b.lastUsedAt.localeCompare(a.lastUsedAt))[0]
    setCheck(!r.length ? { ok: false, text: 'Aucun jeton actif : créez-en un à l’étape 1.' }
      : used ? { ok: true, text: `Ça marche : le serveur a reçu un appel avec le jeton « ${used.name} », le ${dateTimeFr(used.lastUsedAt)}.` }
        : { ok: false, text: 'Aucun appel reçu pour l’instant. Vérifiez l’adresse du serveur et l’en-tête Authorization, posez une question à l’assistant, puis vérifiez de nouveau.' })
  })

  const message = <Notice msg={msg} />
  const table = list && (list.length === 0 ? <p className="muted small">Aucun jeton actif.</p> : (
    <div className="table-wrap"><table className="table">
      <thead><tr>{admin && <th>Compte</th>}<th>Nom</th><th>Créé le</th><th>Expire le</th><th>Dernière utilisation</th><th><span className="sr-only">Actions</span></th></tr></thead>
      <tbody>{list.map(t => (
        <tr key={t.id}>
          {admin && <td>{t.displayName || t.username}</td>}
          <td>{t.name}</td><td>{dateTimeFr(t.createdAt)}</td><td>{dateTimeFr(t.expiresAt)}</td>
          <td>{t.lastUsedAt ? dateTimeFr(t.lastUsedAt) : 'jamais'}</td>
          <td><button className="btn ghost small" onClick={() => revoke(t)} aria-label={`Révoquer le jeton « ${t.name} »`}>Révoquer</button></td>
        </tr>))}
      </tbody>
    </table></div>))

  if (admin) return (
    <div className="card" style={{ marginTop: 16 }}>
      <h2 className="card-title">Jetons d’accès actifs</h2>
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
          <h2 className="card-title"><span className="setup-step-n" aria-hidden="true">1</span> Créez un jeton</h2>
          <p className="muted small">Un jeton par assistant ou par poste : il se révoque seul, sans toucher aux autres.</p>
          <div className="setup-form">
            <div className="field"><label htmlFor="token-name">Nom du jeton</label>
              <input id="token-name" value={name} maxLength={100} onChange={e => setName(e.target.value)} placeholder="Ex. : assistant de mon éditeur" /></div>
            <div className="field"><label htmlFor="token-days">Durée</label>
              <select id="token-days" value={days} onChange={e => setDays(Number(e.target.value))}>
                {DURATIONS.map(d => <option key={d} value={d}>{d} jours</option>)}
              </select></div>
            <button className="btn" onClick={create} disabled={!name.trim()}>Créer un jeton</button>
          </div>
          {secret && <div className="notice warn" role="alert">
            <b>Copiez ce jeton maintenant : il ne sera plus affiché.</b><br />
            <code data-testid="token-secret">{secret}</code> <CopyButton text={secret} label="Copier le jeton" />{' '}
            <button className="btn ghost small" onClick={() => setSecret(null)}>J’ai copié le jeton</button>
          </div>}
        </li>
        <li className="card">
          <h2 className="card-title"><span className="setup-step-n" aria-hidden="true">2</span> Configurez votre assistant</h2>
          <p className="small">Adresse du serveur : <code>{server}</code> <CopyButton text={server} label="Copier l’adresse" /></p>
          <p className="small">Dans les réglages des serveurs MCP de votre assistant (souvent un fichier JSON, rubrique <code>mcpServers</code>), ajoutez :</p>
          <pre className="code-block" data-testid="mcp-config">{config}</pre>
          <p className="small"><CopyButton text={config} label="Copier la configuration" />{' '}
            <span className="muted">{secret ? 'Le jeton créé y figure déjà.' : `Remplacez ${PLACEHOLDER} par le jeton créé à l’étape 1.`}</span></p>
          <details className="setup-details">
            <summary>Ce que l’assistant pourra lire</summary>
            <ul>{TOOLS.map(([what, hint]) => <li key={what}><b>{what}</b> : {hint}</li>)}</ul>
            <p className="muted small">Rien ne s’écrit dans S-Aloha. L’assistant voit ce que vous voyez, avec vos droits et vos
              périmètres ; 60 appels par minute au plus, 20 résultats par appel.</p>
          </details>
        </li>
        <li className="card">
          <h2 className="card-title"><span className="setup-step-n" aria-hidden="true">3</span> Vérifiez</h2>
          <p className="small">Posez une question à votre assistant, par exemple « Quels sont mes dossiers en cours dans S-Aloha ? ».
            Son premier appel s’inscrit dans « Dernière utilisation ».</p>
          <p><button className="btn subtle" onClick={verify}>Vérifier</button></p>
          {check && <div className={check.ok ? 'notice ok' : 'notice warn'} role="status">{check.text}</div>}
          {table}
        </li>
      </ol>
    </>
  )
}
