// CMDB map (F19): a map and its table view, loaded from the API. The map
// (React Flow) is loaded separately, on first display (CAR-10); the table is not (CAR-11).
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

/** CAR-11: the same map as a table — tier, item, relationship, related item, distance. */
export function MapTable({ map, query = '' }) {
  const q = query.trim().toLowerCase()
  const rows = tableRows(map).filter(r => !q || matches(r.node, q) || matches(r.other, q))
  return (
    <DataTable wrap={false} label="Map as a table" rows={rows} rowKey={(r, i) => i} empty="No item." columns={[
      { h: 'Tier', cell: 'status', v: r => tierLabel(r.tier) },
      { h: 'Item', cell: 'title', v: r => <NodeName node={r.node} /> },
      { h: 'Relation', v: r => r.relation },
      { h: 'Linked item', v: r => <NodeName node={r.other} /> },
      { h: 'Distance', v: r => r.distance },
    ]} />
  )
}

/**
 * A map: `load()` requests it from the API (reloaded when `reloadKey` changes); `csvName`, the name of the export;
 * `children`, filters above. Map and table toggle, search for an item, warnings.
 */
export default function CmdbMapPanel({ load, reloadKey, csvName, children }) {
  const navigate = useNavigate()
  const [map, setMap] = useState(null)
  const [error, setError] = useState('')
  // On a phone the map is a sliver: the table view opens first, the map stays one click away.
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
    if (q && !hit) setError(`No item on the map matches “${query.trim()}”.`)
    else setError('')
  }
  const exportCsv = () => downloadCsv(csvName, [{
    title: 'CMDB service mapping', header: ['Tier', 'Item', 'Relation', 'Linked item', 'Distance'],
    rows: tableRows(map).map(r => [tierLabel(r.tier), nodeName(r.node), r.relation, nodeName(r.other), r.distance]),
  }])
  // CAR-12: the simulated failure of a map item, without changing or notifying anything.
  const touched = useMemo(() => map && failing ? touchedBy(map, failing) : null, [map, failing])
  const byKey = useMemo(() => new Map((map?.nodes ?? []).map(n => [n.key, n])), [map])
  const touchedServices = touched ? [...touched.nodes].map(k => byKey.get(k)).filter(n => n?.kind === 'service') : []
  // CAR-13: continuity gaps (map of a service), marked on their nodes.
  const incoherent = useMemo(() => new Set((map?.coherence ?? []).map(i => i.key).filter(Boolean)), [map])
  const counts = useMemo(() => map && TIERS.map(t => ({ ...t, count: map.nodes.filter(n => n.tier === t.tier).length })), [map])

  return (
    <div>
      {children}
      {error && <Notice tone="error">{error}</Notice>}
      {!map && !error && <Loading />}
      {map?.tooMany && <Notice tone="warn">The map has {map.count} items, beyond the 500 it draws: choose a filter.</Notice>}
      {map && !map.tooMany && <>
        {map.coherence?.length > 0 && (
          <div className="notice warn" role="status">
            <b>Service continuity: {map.coherence.length} gap{map.coherence.length > 1 ? 's' : ''}</b>
            <ul className="coherence-list">{map.coherence.map((i, k) => <li key={k}>{i.message}</li>)}</ul>
          </div>)}
        {map.truncated && <Notice tone="warn">Map truncated to the 500 closest items: {map.omitted} are not drawn.</Notice>}
        <div className="map-toolbar">
          <div role="group" aria-label="Display" className="segmented">
            <button className={'btn small' + (mode === 'carte' ? '' : ' ghost')} aria-pressed={mode === 'carte'} onClick={() => setMode('carte')}>Map</button>
            <button className={'btn small' + (mode === 'tableau' ? '' : ' ghost')} aria-pressed={mode === 'tableau'} onClick={() => setMode('tableau')}>Table</button>
          </div>
          <form onSubmit={search} className="map-search" role="search">
            <input aria-label="Search for an item on the map" placeholder="Reference or name" value={query}
              onChange={e => setQuery(e.target.value)} className="map-search-input" />
            <button className="btn ghost small" type="submit">Search</button>
          </form>
          <button className="btn ghost small" onClick={exportCsv} disabled={map.nodes.length === 0}>Export (CSV / Excel)</button>
          <select aria-label="Simulate the failure of an item" value={failing} onChange={e => setFailing(e.target.value)} className="map-simulate">
            <option value="">Simulate a failure…</option>
            {map.nodes.filter(n => !n.hidden).map(n => <option key={n.key} value={n.key}>{n.reference} {n.title}</option>)}
          </select>
          <span className="muted small">{counts.map(c => `${c.label.split(' — ')[0]}: ${c.count}`).join(' · ')}</span>
        </div>
        {touched && (
          <div className="notice warn" role="status">
            Si <b>{nodeName(byKey.get(failing))}</b> fails: {touched.nodes.size === 0 ? 'nothing else on this map is affected.'
              : <>{touched.nodes.size} item{touched.nodes.size > 1 ? 's' : ''} affected{touched.nodes.size > 1 ? 's' : ''}{touchedServices.length > 0
                && <>, of which {touchedServices.length > 1 ? 'the services' : 'the service'} {touchedServices.map(s => s.title).join(', ')}</>}.</>}
            {' '}Simulation only: nothing is changed or notified.{' '}
            <button className="btn ghost small" onClick={() => setFailing('')}>Stop the simulation</button>
          </div>)}
        {map.nodes.length === 0 ? <p className="muted">No item to map.</p>
          : mode === 'tableau' ? <MapTable map={map} query={query} />
            : <Suspense fallback={<Loading />}>
              <CmdbFlow map={map} found={found} onOpen={n => nodeHref(n) && navigate(nodeHref(n))}
                failing={failing} touched={touched} incoherent={incoherent} onSelect={n => !n.hidden && failing && setFailing(n.key)} />
              <p className="muted small map-legend">The arrows follow the spread of a failure: from what fails to what is affected. The map opens at a readable scale: drag it to move around, “Show all” for the whole. Double-clicking an item opens its record; during a simulation, a click simulates its failure.</p>
            </Suspense>}
      </>}
    </div>
  )
}
