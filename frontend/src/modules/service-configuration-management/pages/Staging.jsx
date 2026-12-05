import React, { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api } from '../../../api'
import { dateTimeFr } from '../../../core/fields'
import { SOURCE_LABELS } from '../config'
import { ScoreMeter, Sources, StagingBadge } from '../components/Discovery'
import { confirmAction } from '../../../core/components/ConfirmDialog'
import Tabs, { useTabs } from '../../../core/components/Tabs'
import Loading from '../../../core/components/Loading'

/** Vues du sas : chaque tuile filtre la liste ; « À traiter » réunit ce qui attend une décision. */
const VIEWS = [
  { id: 'open', label: 'À traiter', count: s => s.toReconcile + s.conflicts, tone: 'blue', hint: 'À rapprocher ou en conflit' },
  { id: 'conflict', label: 'En conflit', count: s => s.conflicts, tone: 'red', hint: 'Critères contradictoires', status: 'En conflit' },
  { id: 'unknown', label: 'Actifs inconnus', count: s => s.unknown, tone: 'amber', hint: 'Ni dans l’annuaire ni en CMDB (Shadow IT)' },
  { id: 'reconciled', label: 'Rapprochés', count: s => s.reconciled, tone: 'emerald', hint: 'Reliés à un CI', status: 'Rapproché' },
  { id: 'ignored', label: 'Ignorés', count: s => s.ignored, tone: 'neutral', hint: 'Exclus de la CMDB', status: 'Ignoré' },
  { id: 'relations', label: 'Relations proposées', count: s => s.relations ?? 0, tone: 'violet', hint: 'Héberge, Se connecte à : à valider' },
]

/** Un côté d'une relation proposée : l'actif du sas et le CI dont il est rapproché. */
function Side({ asset }) {
  return (
    <>
      <Link to={'/configuration/staging/' + asset.id}><b>{asset.hostname ?? asset.ipAddress}</b></Link>
      <div className="small">{asset.ci
        ? <Link to={'/configuration/' + asset.ci.id}>{asset.ci.reference} {asset.ci.title}</Link>
        : <span className="muted">non rapproché ({asset.status})</span>}</div>
    </>
  )
}

/**
 * CFG-55, CFG-56 : relations déduites par la découverte (hébergement, flux réseau), proposées au gestionnaire. Accepter crée la
 * relation dans la CMDB, une fois les deux actifs rapprochés ; écarter ne la repropose plus.
 */
function Relations({ onChanged }) {
  const [rows, setRows] = useState(null)
  const [error, setError] = useState('')
  const load = () => api.discovery.relations.list({ status: 'Proposée' }).then(setRows).catch(e => setError(e.message))
  useEffect(() => { load() }, [])
  const act = (fn, r) => fn(r.id).then(() => { setError(''); load(); onChanged() }).catch(e => setError(e.message))
  return (
    <>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="table-scroll">
        <table>
          <thead><tr><th>Source</th><th>Relation</th><th>Cible</th><th>Motif</th><th></th></tr></thead>
          <tbody>
            {rows?.map(r => (
              <tr key={r.id}>
                <td><Side asset={r.source} /></td>
                <td><span className="badge t-progress">{r.type}</span></td>
                <td><Side asset={r.target} /></td>
                <td className="small">{r.reason}<div className="muted">vue le {dateTimeFr(r.lastSeenAt)}</div></td>
                <td className="row-actions">
                  <button className="btn small" onClick={() => act(api.discovery.relations.accept, r)} disabled={!r.ready}
                    title={r.ready ? undefined : 'Rapprocher d’abord les deux actifs de leurs CI'}>Accepter</button>
                  <button className="btn ghost small" onClick={() => act(api.discovery.relations.dismiss, r)}>Écarter</button>
                </td>
              </tr>))}
            {rows?.length === 0 && <tr><td colSpan={5} className="muted">Aucune relation à valider.</td></tr>}
          </tbody>
        </table>
      </div>
      {!rows && !error && <Loading />}
    </>
  )
}
const OPEN = ['À rapprocher', 'En conflit']
const SIZE = 25
/** Correspondance sûre : rapprochement proposé à 100 %, rien à arbitrer. */
const safe = a => a.status === 'À rapprocher' && a.confidenceScore === 100 && a.matchedCi

/**
 * Sas de staging (CFG-40) : les actifs découverts attendent ici d'être rapprochés d'un CI, créés en CI ou
 * ignorés. Gestionnaires, sur leurs périmètres. F15, étape 4b : vue filtrée et paginée par l'API, lignes en
 * liens, décisions par lot (rapprocher les correspondances sûres, ignorer la sélection), proposition de la
 * CMDB assistée dans la liste.
 */
export default function Staging() {
  const [params, setParams] = useSearchParams()
  const tabIds = useTabs()
  const view = VIEWS.find(v => v.id === params.get('view')) ?? VIEWS[0]
  const page = Math.max(Number(params.get('page')) || 1, 1)
  const [summary, setSummary] = useState(null)
  const [data, setData] = useState(null)
  const [q, setQ] = useState('')
  const [source, setSource] = useState('')
  const [error, setError] = useState('')
  const [selected, setSelected] = useState([])
  const [progress, setProgress] = useState(null)
  const [failures, setFailures] = useState([])

  const load = () => {
    api.discovery.staging.summary().then(setSummary).catch(e => setError(e.message))
    if (view.id === 'relations') return
    setData(null); setSelected([])
    api.discovery.staging.page({
      ...(view.status && { status: view.status }), ...(view.id === 'unknown' && { unknown: true }), ...(view.id === 'open' && { open: true }),
      ...(source && { source }), ...(q && { q }), page, size: SIZE,
    }).then(setData).catch(e => setError(e.message))
  }
  useEffect(() => { load() }, [view.id, source, page])
  const goto = patch => setParams(prev => {
    const next = new URLSearchParams(prev)
    for (const [k, v] of Object.entries(patch)) { if (v) next.set(k, v); else next.delete(k) }
    return next
  }, { replace: true })

  const busy = progress !== null
  const rows = data?.items
  const open = (rows ?? []).filter(a => OPEN.includes(a.status))
  const chosen = open.filter(a => selected.includes(a.id))
  const sure = (chosen.length ? chosen : open).filter(safe)
  const all = open.length > 0 && chosen.length === open.length
  // Décision par lot : une requête par actif, mêmes règles qu'une à une ; un refus reste affiché.
  const decide = async (items, label, act) => {
    if (busy || items.length === 0) return
    const failed = []
    setProgress({ label, done: 0, total: items.length })
    for (const [i, a] of items.entries()) {
      try { await act(a) } catch (e) { failed.push(`${a.hostname ?? a.ipAddress} : ${e.message}`) }
      setProgress(pr => pr && { ...pr, done: i + 1 })
    }
    setFailures(failed); setProgress(null); load()
  }

  const empty = summary && Object.values(summary).every(n => n === 0)
  const total = data?.total ?? 0
  return (
    <>
      <h1 className="page-title">Sas de staging</h1>
      <p className="page-sub">
        Les équipements découverts sur le réseau et dans l’annuaire attendent ici votre décision :
        aucun n’entre dans la CMDB sans être rapproché d’un CI ou créé.
      </p>
      {error && <div className="error" role="alert">{error}</div>}

      {empty ? (
        <div className="card empty-state">
          <h3>Aucun actif découvert pour l’instant</h3>
          <p className="muted">Créez une tâche de scan (balayage IP, SNMP ou annuaire) et lancez-la : les équipements trouvés arriveront ici.</p>
          <Link className="btn" to="/settings/discovery">Paramétrer la découverte</Link>
        </div>
      ) : <>
        <Tabs ids={tabIds} className="filter-tiles" label="Vues du sas" current={view.id}
          onSelect={id => setParams(id === 'open' ? {} : { view: id }, { replace: true })}
          tabClass={(v, on) => `filter-tile tone-${v.tone}${on ? ' on' : ''}`}
          tabs={VIEWS.map(v => ({ ...v, content: <>
            <span className="n">{summary ? v.count(summary) : '…'}</span>
            <span className="l">{v.label}</span>
            <span className="h">{v.hint}</span></> }))} />

        <div {...tabIds.panel(view.id)}>
        {view.id === 'relations' ? <Relations onChanged={load} /> : <>
        <form className="registry-toolbar" role="search" aria-label="Filtrer le sas" onSubmit={e => { e.preventDefault(); goto({ page: '' }); load() }}>
          <div className="field"><label htmlFor="sas-q">Rechercher</label>
            <input id="sas-q" type="search" placeholder="IP, nom d’hôte, MAC, n° de série" value={q} onChange={e => setQ(e.target.value)} /></div>
          <button type="submit" className="btn ghost">Rechercher</button>
          <div className="field"><label htmlFor="sas-source">Source</label>
            <select id="sas-source" value={source} onChange={e => { setSource(e.target.value); goto({ page: '' }) }}>
              <option value="">Toutes les sources</option>
              {Object.entries(SOURCE_LABELS).map(([k, l]) => <option key={k} value={k}>{l}</option>)}
            </select></div>
          <Link className="btn ghost registry-create" to="/settings/discovery">Tâches de scan</Link>
        </form>
        {failures.map(f => <div key={f} className="error" role="alert">{f}</div>)}

        <div className="table-scroll">
          <table aria-busy={!rows || undefined}>
            <caption className="sr-only">Actifs du sas{rows && ` : ${total}`}</caption>
            <thead><tr>
              <th scope="col"><input type="checkbox" style={{ width: 'auto' }} aria-label="Tout sélectionner (page)" disabled={busy || open.length === 0}
                checked={all} ref={el => { if (el) el.indeterminate = chosen.length > 0 && !all }}
                onChange={() => setSelected(all ? [] : open.map(a => a.id))} /></th>
              <th scope="col">Statut</th><th scope="col">Équipement</th><th scope="col">Adresse</th><th scope="col">Sources</th>
              <th scope="col">Rapprochement</th><th scope="col">Vu le</th>
            </tr></thead>
            <tbody>
              {!rows && [0, 1, 2].map(i => <tr key={i} aria-hidden="true">{Array.from({ length: 7 }, (_, j) => <td key={j}><span className="skeleton" /></td>)}</tr>)}
              {rows?.map(a => (
                <tr key={a.id} className={selected.includes(a.id) ? 'is-selected' : undefined}>
                  <td>{OPEN.includes(a.status) && <input type="checkbox" style={{ width: 'auto' }} disabled={busy}
                    aria-label={`Choisir ${a.hostname ?? a.ipAddress}`} checked={selected.includes(a.id)}
                    onChange={() => setSelected(s => (s.includes(a.id) ? s.filter(x => x !== a.id) : [...s, a.id]))} />}</td>
                  <td><StagingBadge status={a.status} />{a.unknown && <span className="badge t-wait" style={{ marginLeft: 6 }}>Inconnu</span>}</td>
                  <td><Link to={'/configuration/staging/' + a.id}><b>{a.hostname ?? a.ipAddress}</b></Link>
                    <div className="muted small">{a.detectedType}{a.detectedOs && ` · ${a.detectedOs}`}</div></td>
                  <td className="mono small">{a.ipAddress ?? '—'}{a.macAddress && <div className="muted">{a.macAddress}</div>}</td>
                  <td className="small"><Sources value={a.sources} /></td>
                  <td>
                    <ScoreMeter score={a.confidenceScore} rule={a.matchRule} />
                    {a.matchedCi && <div className="small">{a.status === 'Rapproché' ? '→ ' : 'proposé : '}<b>{a.matchedCi.reference}</b> {a.matchedCi.title}</div>}
                    {/* CMA-08, F15 constat 23 : la proposition de la CMDB assistée, dans la liste. */}
                    {a.assisted && <div className="small"><span className="c-pill">Assisté</span>{' '}
                      {a.assisted.ci ? <>rapprocher de <b>{a.assisted.ci.reference}</b> {a.assisted.ci.title}</> : <>créer en <b>{a.assisted.ciType}</b></>}</div>}
                  </td>
                  <td className="small">{dateTimeFr(a.lastSeenAt)}</td>
                </tr>
              ))}
              {rows?.length === 0 && <tr><td colSpan={7} className="muted">Rien dans cette vue : tout est à jour.</td></tr>}
            </tbody>
          </table>
        </div>
        {data && total > SIZE && (
          <nav className="pager" aria-label="Pages du sas">
            <span>{(page - 1) * SIZE + 1}–{Math.min(page * SIZE, total)} sur {total}</span>
            <span className="pager-buttons">
              <button type="button" className="btn ghost small" disabled={page <= 1} onClick={() => goto({ page: String(page - 1) })}>‹ Précédent</button>
              <button type="button" className="btn ghost small" disabled={page * SIZE >= total} onClick={() => goto({ page: String(page + 1) })}>Suivant ›</button>
            </span>
          </nav>)}
        {/* F15, constat 22 : décider par lot, avec les mêmes règles qu'une à une. */}
        {open.length > 0 && (
          <div className="bulk-bar" role="region" aria-label="Décision par lot">
            <span>{chosen.length ? `${chosen.length} sélectionné(s)` : 'Aucune sélection : les correspondances sûres de la page'}</span>
            <button className="btn small" disabled={busy || sure.length === 0}
              onClick={() => decide(sure, 'Rapprochement', a => api.discovery.staging.reconcile(a.id, { action: 'update', targetCiId: a.matchedCi.id }))}>
              Rapprocher les correspondances sûres ({sure.length})</button>
            <button className="btn ghost small" disabled={busy || chosen.length === 0}
              onClick={() => confirmAction({ title: `Ignorer ${chosen.length} actif(s) ?`, body: 'Ils sortent de la file, et se rétablissent depuis la vue Ignorés.', confirmLabel: 'Ignorer' })
                .then(ok => ok && decide(chosen, 'Exclusion', a => api.discovery.staging.ignore(a.id)))}>Ignorer la sélection</button>
            <span className="bulk-progress" role="status" aria-live="polite">{busy ? `${progress.label}… ${progress.done} / ${progress.total}` : ''}</span>
          </div>)}
        </>}
        </div>
      </>}
    </>
  )
}
