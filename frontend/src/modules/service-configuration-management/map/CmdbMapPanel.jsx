// Cartographie de la CMDB (F19) : une carte et sa vue en tableau, chargées depuis l'API. La carte
// (React Flow) est chargée à part, au premier affichage (CAR-10) ; le tableau, non (CAR-11).
import React, { Suspense, lazy, useEffect, useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import { downloadCsv } from '../../../core/pages/reporting/exportCsv'
import { TIERS, tableRows, tierLabel, nodeName, nodeHref, touchedBy } from './layout'
import DataTable from '../../../core/components/DataTable'

const CmdbFlow = lazy(() => import('./CmdbFlow'))

const matches = (n, q) => !!n && !n.hidden && `${n.reference} ${n.title}`.toLowerCase().includes(q)

function NodeName({ node }) {
  if (!node) return '—'
  const href = nodeHref(node)
  return href ? <Link to={href}><b>{node.reference}</b> {node.title}</Link> : <i>{node.title}</i>
}

/** CAR-11 : la même carte en tableau — tier, élément, relation, élément relié, distance. */
export function MapTable({ map, query = '' }) {
  const q = query.trim().toLowerCase()
  const rows = tableRows(map).filter(r => !q || matches(r.node, q) || matches(r.other, q))
  return (
    <DataTable wrap={false} label="Carte en tableau" rows={rows} rowKey={(r, i) => i} empty="Aucun élément." columns={[
      { h: 'Tier', cell: 'status', v: r => tierLabel(r.tier) },
      { h: 'Élément', cell: 'title', v: r => <NodeName node={r.node} /> },
      { h: 'Relation', v: r => r.relation },
      { h: 'Élément relié', v: r => <NodeName node={r.other} /> },
      { h: 'Distance', v: r => r.distance },
    ]} />
  )
}

/**
 * Une carte : `load()` la demande à l'API (rechargée quand `reloadKey` change) ; `csvName`, le nom de l'export ;
 * `children`, des filtres au-dessus. Bascule carte et tableau, recherche d'un élément, avertissements.
 */
export default function CmdbMapPanel({ load, reloadKey, csvName, children }) {
  const navigate = useNavigate()
  const [map, setMap] = useState(null)
  const [error, setError] = useState('')
  // Sur téléphone la carte est un trait : la vue en tableau s'ouvre d'abord, la carte reste à un clic.
  const [mode, setMode] = useState(() => (typeof window !== 'undefined' && window.matchMedia?.('(max-width: 640px)').matches ? 'tableau' : 'carte'))
  const [query, setQuery] = useState('')
  const [found, setFound] = useState(null)
  const [failing, setFailing] = useState('')

  useEffect(() => {
    let live = true
    setMap(null); setError(''); setFound(null); setFailing('')
    Promise.resolve().then(load).then(m => live && setMap(m)).catch(e => live && setError(e.message))
    return () => { live = false }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [reloadKey])

  const search = e => {
    e.preventDefault()
    const q = query.trim().toLowerCase()
    const hit = q && map?.nodes.find(n => matches(n, q))
    setFound(hit ? hit.key : null)
    if (q && !hit) setError(`Aucun élément de la carte ne correspond à « ${query.trim()} ».`)
    else setError('')
  }
  const exportCsv = () => downloadCsv(csvName, [{
    title: 'Cartographie de la CMDB', header: ['Tier', 'Élément', 'Relation', 'Élément relié', 'Distance'],
    rows: tableRows(map).map(r => [tierLabel(r.tier), nodeName(r.node), r.relation, nodeName(r.other), r.distance]),
  }])
  // CAR-12 : la panne simulée d'un élément de la carte, sans rien modifier ni notifier.
  const touched = useMemo(() => map && failing ? touchedBy(map, failing) : null, [map, failing])
  const byKey = useMemo(() => new Map((map?.nodes ?? []).map(n => [n.key, n])), [map])
  const touchedServices = touched ? [...touched.nodes].map(k => byKey.get(k)).filter(n => n?.kind === 'service') : []
  // CAR-13 : écarts de continuité (carte d'un service), marqués sur leurs nœuds.
  const incoherent = useMemo(() => new Set((map?.coherence ?? []).map(i => i.key).filter(Boolean)), [map])
  const counts = useMemo(() => map && TIERS.map(t => ({ ...t, count: map.nodes.filter(n => n.tier === t.tier).length })), [map])

  return (
    <div>
      {children}
      {error && <Notice tone="error">{error}</Notice>}
      {!map && !error && <Loading />}
      {map?.tooMany && <Notice tone="warn">La carte compte {map.count} éléments, au-delà des 500 qu’elle dessine : choisir un filtre.</Notice>}
      {map && !map.tooMany && <>
        {map.coherence?.length > 0 && (
          <div className="notice warn" role="status">
            <b>Continuité du service : {map.coherence.length} écart{map.coherence.length > 1 ? 's' : ''}</b>
            <ul style={{ margin: '4px 0 0', paddingLeft: 18 }}>{map.coherence.map((i, k) => <li key={k}>{i.message}</li>)}</ul>
          </div>)}
        {map.truncated && <Notice tone="warn">Carte tronquée aux 500 éléments les plus proches : {map.omitted} ne sont pas dessinés.</Notice>}
        <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap', alignItems: 'center', margin: '8px 0 12px' }}>
          <div role="group" aria-label="Affichage" className="segmented">
            <button className={'btn small' + (mode === 'carte' ? '' : ' ghost')} aria-pressed={mode === 'carte'} onClick={() => setMode('carte')}>Carte</button>
            <button className={'btn small' + (mode === 'tableau' ? '' : ' ghost')} aria-pressed={mode === 'tableau'} onClick={() => setMode('tableau')}>Tableau</button>
          </div>
          <form onSubmit={search} style={{ display: 'flex', gap: 6 }} role="search">
            <input aria-label="Chercher un élément de la carte" placeholder="Référence ou nom" value={query}
              onChange={e => setQuery(e.target.value)} style={{ maxWidth: 220 }} />
            <button className="btn ghost small" type="submit">Chercher</button>
          </form>
          <button className="btn ghost small" onClick={exportCsv} disabled={map.nodes.length === 0}>Exporter (CSV / Excel)</button>
          <select aria-label="Simuler la panne d’un élément" value={failing} onChange={e => setFailing(e.target.value)} style={{ maxWidth: 260 }}>
            <option value="">Simuler une panne…</option>
            {map.nodes.filter(n => !n.hidden).map(n => <option key={n.key} value={n.key}>{n.reference} {n.title}</option>)}
          </select>
          <span className="muted small">{counts.map(c => `${c.label.split(' — ')[0]} : ${c.count}`).join(' · ')}</span>
        </div>
        {touched && (
          <div className="notice warn" role="status">
            Si <b>{nodeName(byKey.get(failing))}</b> tombe : {touched.nodes.size === 0 ? 'rien d’autre sur cette carte n’est touché.'
              : <>{touched.nodes.size} élément{touched.nodes.size > 1 ? 's' : ''} touché{touched.nodes.size > 1 ? 's' : ''}{touchedServices.length > 0
                && <>, dont {touchedServices.length > 1 ? 'les services' : 'le service'} {touchedServices.map(s => s.title).join(', ')}</>}.</>}
            {' '}Simulation seulement : rien n’est modifié ni notifié.{' '}
            <button className="btn ghost small" onClick={() => setFailing('')}>Arrêter la simulation</button>
          </div>)}
        {map.nodes.length === 0 ? <p className="muted">Aucun élément à cartographier.</p>
          : mode === 'tableau' ? <MapTable map={map} query={query} />
            : <Suspense fallback={<Loading />}>
              <CmdbFlow map={map} found={found} onOpen={n => nodeHref(n) && navigate(nodeHref(n))}
                failing={failing} touched={touched} incoherent={incoherent} onSelect={n => !n.hidden && failing && setFailing(n.key)} />
              <p className="muted small" style={{ marginTop: 6 }}>Les flèches suivent la propagation d’une panne : de ce qui tombe vers ce qui est touché. La carte s’ouvre à une échelle lisible : la faire glisser pour la parcourir, « Tout voir » pour l’ensemble. Double-cliquer un élément ouvre sa fiche ; pendant une simulation, un clic simule sa panne.</p>
            </Suspense>}
      </>}
    </div>
  )
}
