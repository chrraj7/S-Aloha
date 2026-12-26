import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { dateTimeFr } from '../../fields'
import Notice from '../../components/Notice'
import DataTable from '../../components/DataTable'
import Loading from '../../components/Loading'

const TONE = { OK: 't-done', 'Dégradé': 't-wait', 'Hors service': 't-bad' }
/** Du plus grave au moins grave : ce qui demande une action se lit en premier. */
const RANK = { 'Hors service': 0, 'Dégradé': 1, OK: 2 }
const worst = list => list.reduce((w, c) => (RANK[c.state] < RANK[w] ? c.state : w), 'OK')

const OPTIONAL = /^(Conteneur « |Fonctionnalité : )/
/**
 * Les composants rangés par nature, dans l'ordre où on les lit. L'API rend une liste plate (ADM-20) : un composant
 * qu'aucun groupe ne reconnaît va dans « Autres composants », jamais perdu.
 */
const GROUPS = [
  { title: 'Socle', hint: 'Ce sans quoi rien ne fonctionne.',
    has: n => ['Base de données', 'Annuaire', 'Heure de l\'organisation', 'Coffre de la découverte'].includes(n) },
  { title: 'Services reliés', hint: 'Leur panne réduit une fonction, sans arrêter l’application.',
    has: n => /^(Embeddings|Messagerie|Stockage)/.test(n) },
  { title: 'Tâches de fond', hint: 'Elles passent seules, à heure fixe.',
    has: n => /^(Rattrapage|Notifications|Planificateur|Tâches|Relevé|Index) /.test(n) },
  // Constat 82 : un conteneur ou une fonctionnalité se règle dans Fonctionnalités optionnelles.
  { title: 'Fonctionnalités optionnelles', hint: 'Les conteneurs à part et ce qui est activé.', link: true, has: n => OPTIONAL.test(n) },
]
const grouped = components => {
  const rest = components.filter(c => !GROUPS.some(g => g.has(c.name)))
  return [...GROUPS.map(g => ({ ...g, rows: components.filter(c => g.has(c.name)) })),
    { title: 'Autres composants', rows: rest }]
    .filter(g => g.rows.length)
    .map(g => ({ ...g, state: worst(g.rows), rows: [...g.rows].sort((a, b) => RANK[a.state] - RANK[b.state]) }))
}

const plural = (n, one, many) => `${n} ${n > 1 ? many : one}`
/** Une durée mesurée seulement : un contrôle lu en mémoire (0 ms) n'en a pas. */
const duration = ms => !ms ? null : ms < 1 ? '< 1 ms' : `${Math.round(ms)} ms`

/** La phrase de l'état général : ce qui ne va pas, nommé ; sinon que tout va. */
function Verdict({ components }) {
  const down = components.filter(c => c.state === 'Hors service')
  const degraded = components.filter(c => c.state === 'Dégradé')
  if (!down.length && !degraded.length) return <>Tout fonctionne : {plural(components.length, 'composant vérifié', 'composants vérifiés')}.</>
  const names = list => list.map(c => c.name).join(', ')
  return <>
    {down.length > 0 && <>{plural(down.length, 'composant hors service', 'composants hors service')} : {names(down)}. </>}
    {degraded.length > 0 && <>{plural(degraded.length, 'composant dégradé', 'composants dégradés')} : {names(degraded)}.</>}
  </>
}

/**
 * Administration → Santé (ADM-20, ADM-21) : l'état général et ce qui demande une action d'abord, puis les composants
 * par groupe, enfin la version déployée.
 */
export default function Health() {
  const [h, setH] = useState(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const load = () => { setBusy(true); setError(''); api.admin.health().then(setH).catch(e => setError(e.message)).finally(() => setBusy(false)) }
  useEffect(() => { load() }, [])
  if (!h) return error ? <Notice tone="error">{error}</Notice> : <Loading label="Vérification en cours…" lines={5} />
  return (
    <>
      <h1 className="page-title">Santé</h1>
      <p className="page-sub">L’état de chaque composant de la plateforme, vérifié à l’ouverture de la page.</p>
      {error && <Notice tone="error">{error}</Notice>}
      <section className={'health health-summary ' + TONE[h.state]} aria-label="État général">
        <div className="health-body">
          <div className="health-title">État général : <span className={'badge ' + TONE[h.state]}>{h.state}</span></div>
          <p><Verdict components={h.components} /></p>
          <p className="muted small">Vérifié le {dateTimeFr(h.checkedAt)}.</p>
        </div>
        <button className="btn ghost" onClick={load} disabled={busy}>{busy ? 'Vérification…' : 'Vérifier à nouveau'}</button>
      </section>
      {grouped(h.components).map(g => (
        <section key={g.title} className="health-group" aria-label={g.title}>
          <div className="card-head">
            <div>
              <h2 className="card-title tight">{g.title}{g.state !== 'OK' && <> <span className={'badge trailing ' + TONE[g.state]}>{g.state}</span></>}</h2>
              {g.hint && <p className="muted small">{g.hint}</p>}
            </div>
            {g.link && <Link to="/admin/features">Régler les fonctionnalités optionnelles</Link>}
          </div>
          {/* Colonnes de même largeur d'un groupe à l'autre ; leurs en-têtes, les mêmes partout, restent aux lecteurs d'écran. */}
          <DataTable compact headless caption={g.title} rows={g.rows} rowKey={c => c.name} columns={[
            { h: 'Composant', rowHeader: true, className: 'health-name', v: c => c.name.replace(/^Fonctionnalité : /, '') },
            { h: 'État', cell: 'status', v: c => <span className={'badge ' + TONE[c.state]}>{c.state}</span> },
            { h: 'Détail', cell: 'wide', v: c => c.message },
            { h: 'Durée', className: 'small mono health-duration', v: c => duration(c.durationMs) },
          ]} />
        </section>
      ))}
      <section className="card health-version" aria-label="Version déployée">
        <h2 className="card-title">Version déployée</h2>
        <dl className="record-fields">
          <div><dt>Version</dt><dd>{h.version || <span className="muted">inconnue</span>}</dd></div>
          <div><dt>Commit</dt><dd className="mono">{h.commit || <span className="muted">inconnu</span>}</dd></div>
          <div><dt>Environnement</dt><dd>{h.environment}</dd></div>
          <div><dt>Démarrée le</dt><dd>{dateTimeFr(h.startedAt)}</dd></div>
        </dl>
        <p className="muted small card-help">Les sondes publiques des orchestrateurs (Docker, Kubernetes) sont distinctes de cette page.</p>
      </section>
    </>
  )
}
