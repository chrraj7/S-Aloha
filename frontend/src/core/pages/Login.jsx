import React, { useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { api, safeNext, setUser } from '../../api'
import { refreshFeatures } from '../features'
import { BrandMark, IconIncident, IconConfig, IconCode, IconConsole } from '../components/icons'
import { SOURCE_URL, LICENSE_LABEL } from '../about'
import Notice from '../components/Notice'
import { useOrganisation } from '../organisation'
import { LoginIdentity, SupportContact } from '../components/OrganisationBrand'

// Ce que l'outil permet de faire, pas la liste de ses menus. Chaque bloc
// renvoie à une fonctionnalité existante (docs/reference/regles-metier.md) ;
// les fonctionnalités assistées, que l'Admin active, viennent en tête (F14).
const FEATURES = [
  { Icon: IconIncident, title: 'Tickets triaged as they are entered',
    text: 'Category, service, group and impact suggested from resolved incidents; probable outages flagged.' },
  { Icon: IconConfig, title: 'A CMDB kept up to date',
    text: 'Rename, normalise, merge, link: a language model proposes, a manager decides.' },
  { Icon: IconCode, title: 'S-Aloha in your assistant',
    text: 'Through the MCP server, read-only, with your permissions and a revocable personal token.' },
  { Icon: IconConsole, title: 'Know what to handle first',
    text: 'One console per role, ranked by severity: delays, major incidents, pending decisions.' },
]

export default function Login() {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const nav = useNavigate()
  const [params] = useSearchParams()
  // ORG-03 à ORG-06 : l'organisation sur la carte de connexion ; le panneau de marque et ses quatre blocs restent.
  const org = useOrganisation()

  const submit = async (e) => {
    e.preventDefault()
    setError(''); setBusy(true)
    try {
      setUser(await api.login(username, password))
      refreshFeatures(true)   // OPT-04 : fonctionnalités activées, lues à la connexion
      nav(safeNext(params.get('next')), { replace: true })   // constat 83 : la page demandée
    } catch (e) { setError(e.message) }
    finally { setBusy(false) }
  }

  return (
    <div className="login">
      <aside className="login-hero">
        <div className="login-glow a" aria-hidden />
        <div className="login-glow b" aria-hidden />

        <div className="brand">
          <div className="brand-mark large"><BrandMark size={40} /></div>
          <span className="brand-name large">S-Aloha</span>
        </div>

        <div className="login-hero-body">
          <div className="login-message">
            <p className="login-kicker">IT service management for the IT department</p>
            <h1>Steer the IT service, from incident to improvement.</h1>
            <p className="login-motto">
              <span lang="mg">“Ny fahaiza-manao ho amin'ny tolotra tsara kokoa.”</span>
              <span className="login-motto-fr">Know-how serving a better offer.</span>
            </p>
            <p className="login-pun">
              <i lang="mg">Aloha</i> means “first” in Malagasy:
              {' '}<i lang="mg">Service alohan'ny zavatra rehetra</i>, service before all else.
            </p>
          </div>

          <div>
            <p className="login-kicker">What you do there</p>
            <ul className="login-features">
              {FEATURES.map(({ Icon, title, text }) => (
                <li key={title}>
                  <b><Icon size={17} />{title}</b>
                  <p>{text}</p>
                </li>
              ))}
            </ul>
          </div>
        </div>
      </aside>

      <div className="login-side bg-canvas">
        <form className="login-card" onSubmit={submit}>
          <div className="login-compact-brand">
            <div className="brand-mark large"><BrandMark size={40} /></div>
            <div>
              <p className="brand-name large">S-Aloha</p>
              <p className="muted small">IT service management</p>
            </div>
          </div>
          <LoginIdentity org={org} />
          <div>
            <h2>Connexion</h2>
            <p className="muted small">With your Active Directory account.</p>
          </div>
          {error && <Notice tone="error">{error}</Notice>}
          <div className="field">
            <label htmlFor="username">Username</label>
            <input id="username" value={username} onChange={e => setUsername(e.target.value)}
              placeholder="first.last" autoFocus autoComplete="username" required />
          </div>
          <div className="field">
            <label htmlFor="password">Password</label>
            <input id="password" type="password" value={password} onChange={e => setPassword(e.target.value)}
              autoComplete="current-password" required />
          </div>
          <button className="btn block" type="submit" disabled={busy}>
            {busy ? 'Connexion…' : 'Se connecter'}
          </button>
          <SupportContact org={org} />
          {/* ORG-04 : ce lien reste, aucun réglage ne l'ôte (ADR-0006). */}
          <a className="source-link muted" href={SOURCE_URL} target="_blank" rel="noreferrer">Source code · {LICENSE_LABEL}</a>
        </form>
      </div>
    </div>
  )
}
