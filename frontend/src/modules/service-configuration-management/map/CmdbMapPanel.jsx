// Cartographie de la CMDB (F19) : carte interactive et vue en tableau, chargées depuis l'API.
// La carte (React Flow) est chargée à part, au premier affichage (CAR-10) ; le tableau, non (CAR-11).
import React, { Suspense, lazy, useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api } from '../../../api'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import { downloadCsv } from '../../../core/pages/reporting/exportCsv'
import {
  TIERS, tableRows, tierLabel, nodeName, nodeHref,
  touchedByMany, neighborhood, shortestPath, nodeDegrees, adjacency, filterMap,
} from './layout'
import DataTable from '../../../core/components/DataTable'

const CmdbFlow = lazy(() => import('./CmdbFlow'))

const matches = (n, q) => !!n && !n.hidden && `${n.reference} ${n.title} ${n.ciType ?? ''}`.toLowerCase().includes(q)

/** Une analyse compte aussi ce que l'affichage réglé ne dessine pas : elle le dit. */
const hiddenText = n => n > 1 ? `${n} ne sont pas dessinés avec l’affichage choisi.` : '1 n’est pas dessiné avec l’affichage choisi.'

function NodeName({ node }) {
  if (!node) return '—'
  const href = nodeHref(node)
  return href ? <Link to={href}><b>{node.reference}</b> {node.title}</Link> : <i>{node.title}</i>
}

/** CAR-11 : la même carte en tableau — tier, élément, relation, élément relié, distance. */
export function MapTable({ map, query = '', onFocusNode }) {
  const q = query.trim().toLowerCase()
  const rows = tableRows(map).filter(r => !q || matches(r.node, q) || matches(r.other, q))
  return (
    <DataTable wrap={false} label="Carte en tableau" rows={rows} rowKey={(r, i) => i} empty="Aucun élément." columns={[
      { h: 'Tier', cell: 'status', v: r => tierLabel(r.tier) },
      {
        h: 'Élément',
        cell: 'title',
        v: r => (
          <span className="map-table-item">
            <NodeName node={r.node} />
            {onFocusNode && r.node && !r.node.hidden && (
              <button type="button" className="btn ghost small map-table-focus" onClick={() => onFocusNode(r.node.key)}>
                Voir sur carte
              </button>
            )}
          </span>
        ),
      },
      { h: 'Relation', v: r => r.relation },
      { h: 'Élément relié', v: r => <NodeName node={r.other} /> },
      { h: 'Distance', v: r => r.distance },
    ]} />
  )
}

/** Tiroir latéral d'inspection au clic simple sur un élément de la carte. */
function MapInspector({
  node, map, critical, coherenceMessages, spotlight, onSpotlight,
  isFailing, onToggleFailing, onStartPath, onJump, onClose,
}) {
  const { out, inc } = useMemo(() => adjacency(map), [map])
  const byKey = useMemo(() => new Map(map.nodes.map(n => [n.key, n])), [map])
  const upstream = (inc.get(node.key) ?? []).map(x => ({ ...x, item: byKey.get(x.key) })).filter(x => x.item)
  const downstream = (out.get(node.key) ?? []).map(x => ({ ...x, item: byKey.get(x.key) })).filter(x => x.item)
  const href = nodeHref(node)

  return (
    <aside className="map-inspector" aria-label="Détails de l’élément sélectionné">
      <div className="map-inspector-head">
        <div className="map-inspector-titles">
          <div className="muted small">{node.kind === 'service' ? 'Service' : node.ciType} · Tier {node.tier}</div>
          <h3>{node.hidden ? node.title : `${node.reference} · ${node.title}`}</h3>
        </div>
        <button type="button" className="btn ghost small" aria-label="Fermer le panneau d’inspection" onClick={onClose}>✕</button>
      </div>

      {!node.hidden && (
        <div className="map-inspector-grid">
          <div className="map-inspector-kv">
            <span className="muted small">Statut</span>
            <strong className={node.status === 'Hors service' ? 'text-danger' : undefined}>{node.status || '—'}</strong>
          </div>
          <div className="map-inspector-kv">
            <span className="muted small">Criticité</span>
            <strong>{node.criticality || '—'}</strong>
          </div>
        </div>
      )}

      {coherenceMessages?.length > 0 && (
        <div className="notice warn map-inspector-alert" role="status">
          <strong>Écart de continuité</strong>
          <ul>{coherenceMessages.map((m, i) => <li key={i}>{m}</li>)}</ul>
        </div>
      )}

      {critical && (
        <div className="notice warn map-inspector-alert" role="status">
          <strong>Composant critique</strong>
          <div>Sa perte touche : {critical.touches.join(', ')}.</div>
        </div>
      )}

      {!node.hidden && (
        <div className="map-inspector-section">
          <div className="map-inspector-label">Focus et analyse</div>
          <div className="map-inspector-actions">
            <button type="button" className={'btn small' + (spotlight === 'both' ? '' : ' ghost')}
              aria-pressed={spotlight === 'both'} onClick={() => onSpotlight(spotlight === 'both' ? 'none' : 'both')}>
              Isoler la chaîne
            </button>
            <button type="button" className={'btn small' + (isFailing ? ' danger' : ' ghost')} onClick={onToggleFailing}>
              {isFailing ? 'Retirer panne' : 'Simuler panne'}
            </button>
            <button type="button" className={'btn small' + (spotlight === 'upstream' ? '' : ' ghost')}
              aria-pressed={spotlight === 'upstream'} onClick={() => onSpotlight(spotlight === 'upstream' ? 'none' : 'upstream')}>
              Amont seul (↑{upstream.length})
            </button>
            <button type="button" className={'btn small' + (spotlight === 'downstream' ? '' : ' ghost')}
              aria-pressed={spotlight === 'downstream'} onClick={() => onSpotlight(spotlight === 'downstream' ? 'none' : 'downstream')}>
              Aval seul (↓{downstream.length})
            </button>
            <button type="button" className="btn ghost small" onClick={onStartPath}>Chemin depuis ici</button>
            {href && <Link className="btn ghost small" to={href}>Ouvrir la fiche</Link>}
            {node.kind === 'ci' && node.id > 0 && (
              <Link className="btn ghost small" to={`/configuration/map?ci=${node.id}`}>Carte de ce CI</Link>
            )}
          </div>
        </div>
      )}

      <div className="map-inspector-section">
        <div className="map-inspector-label">Dépend de (causes amont · {upstream.length})</div>
        {upstream.length === 0 ? <p className="muted small">Aucune dépendance amont sur cette carte.</p> : (
          <ul className="map-inspector-list">
            {upstream.map((u, i) => (
              <li key={i}>
                <button type="button" className="map-inspector-jump" onClick={() => onJump(u.item.key)}>
                  <span className="map-inspector-jump-name">{nodeName(u.item)}</span>
                  <span className="muted small">{u.relation}</span>
                </button>
              </li>
            ))}
          </ul>
        )}
      </div>

      <div className="map-inspector-section">
        <div className="map-inspector-label">Impacte (aval · {downstream.length})</div>
        {downstream.length === 0 ? <p className="muted small">Aucun impact aval sur cette carte.</p> : (
          <ul className="map-inspector-list">
            {downstream.map((d, i) => (
              <li key={i}>
                <button type="button" className="map-inspector-jump" onClick={() => onJump(d.item.key)}>
                  <span className="map-inspector-jump-name">{nodeName(d.item)}</span>
                  <span className="muted small">{d.relation}</span>
                </button>
              </li>
            ))}
          </ul>
        )}
      </div>
    </aside>
  )
}

/**
 * Une carte : `load()` la demande à l'API (rechargée quand `reloadKey` change) ; `csvName`, le nom de l'export ;
 * `children`, des filtres au-dessus. Bascule carte et tableau, recherche 1/N, tiroir d'inspection, projecteur,
 * simulation multi-pannes, chemin A→B, composants critiques, orientation V/H, repli des tiers/clusters, export CSV/SVG.
 * Les réglages d'affichage ne changent que le dessin : toute analyse se fait sur la carte entière, sinon replier un
 * tier ferait annoncer qu'une panne ne touche rien (CAR-12).
 */
export default function CmdbMapPanel({ load, reloadKey, csvName, children }) {
  const navigate = useNavigate()
  const panelRef = useRef(null)
  const exportRef = useRef(null)
  const searchInputRef = useRef(null)

  const [map, setMap] = useState(null)
  const mapRef = useRef(null)
  mapRef.current = map
  const [error, setError] = useState('')
  // Sur téléphone la carte est un trait : la vue en tableau s'ouvre d'abord, la carte reste à un clic.
  const [mode, setMode] = useState(() => (typeof window !== 'undefined' && window.matchMedia?.('(max-width: 640px)').matches ? 'tableau' : 'carte'))

  // Recherche 1/N
  const [query, setQuery] = useState('')
  const [searchIndex, setSearchIndex] = useState(0)
  const [found, setFound] = useState(null)

  // Analyse & interaction
  const [selectedKey, setSelectedKey] = useState(null)
  const [spotlight, setSpotlight] = useState('none') // 'none' | 'both' | 'upstream' | 'downstream'
  const [simMode, setSimMode] = useState(false)
  const [failingKeys, setFailingKeys] = useState(() => new Set())
  const [pathMode, setPathMode] = useState(false)
  const [pathStart, setPathStart] = useState(null)
  const [pathEnd, setPathEnd] = useState(null)
  const [showCritical, setShowCritical] = useState(false)
  const [critical, setCritical] = useState(null)   // Map clé → composant critique (CAR-14), lue au premier affichage

  // Options d'affichage
  const [orientation, setOrientation] = useState('vertical')
  const [relationKind, setRelationKind] = useState('')
  const [showAllLabels, setShowAllLabels] = useState(false)
  const [hideIsolated, setHideIsolated] = useState(false)
  const [collapsedTiers, setCollapsedTiers] = useState(() => new Set())
  const [collapsedClusters, setCollapsedClusters] = useState(() => new Set())
  const [optionsOpen, setOptionsOpen] = useState(false)
  const [fullscreen, setFullscreen] = useState(false)

  useEffect(() => {
    let live = true
    setMap(null); setError(''); setFound(null); setSelectedKey(null); setSpotlight('none')
    setSimMode(false); setFailingKeys(new Set()); setPathMode(false); setPathStart(null); setPathEnd(null)
    setCollapsedTiers(new Set()); setCollapsedClusters(new Set())
    setShowCritical(false); setCritical(null)
    Promise.resolve().then(load).then(m => live && setMap(m)).catch(e => live && setError(e.message))
    return () => { live = false }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [reloadKey])

  // Raccourcis clavier : `/` focalise la recherche, `Échap` quitte plein écran ou ferme l'inspecteur.
  useEffect(() => {
    const onKey = e => {
      const tag = e.target?.tagName
      const inInput = tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT'
      if (e.key === '/' && !inInput && searchInputRef.current) {
        e.preventDefault()
        searchInputRef.current.focus()
      } else if (e.key === 'Escape') {
        // Le navigateur quitte lui-même son plein écran ; ici, le repli en feuille de style quand il n'en offre pas.
        if (fullscreen && !document.fullscreenElement) setFullscreen(false)
        else if (selectedKey) { setSelectedKey(null); setSpotlight('none') }
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [fullscreen, selectedKey])

  const filtered = useMemo(
    () => (map && !map.tooMany ? filterMap(map, { relationKind, hideIsolated, collapsedTiers, collapsedClusters }) : null),
    [map, relationKind, hideIsolated, collapsedTiers, collapsedClusters],
  )
  const viewMap = filtered?.map ?? map
  const drawn = useMemo(() => new Set((viewMap?.nodes ?? []).map(n => n.key)), [viewMap])

  const searchHits = useMemo(() => {
    const q = query.trim().toLowerCase()
    if (!q || !map?.nodes) return []
    return map.nodes.filter(n => matches(n, q))
  }, [map, query])

  /** Amène la carte sur un élément ; s'il n'est pas dessiné, lève ce qui le cache. */
  const goTo = key => {
    const node = map.nodes.find(n => n.key === key)
    if (!node) return
    if (!drawn.has(key)) {
      // Un élément peut dépendre de plusieurs hôtes : un seul hôte replié suffit à le masquer.
      const hosts = [...(filtered?.clusters ?? [])].filter(([, children]) => children.has(key)).map(([host]) => host)
      setCollapsedTiers(prev => { const next = new Set(prev); next.delete(node.tier); return next })
      setCollapsedClusters(prev => new Set([...prev].filter(host => !hosts.includes(host))))
      setHideIsolated(false)
    }
    setFound(key)
    setSelectedKey(key)
  }

  const search = e => {
    e.preventDefault()
    const q = query.trim().toLowerCase()
    if (!q) { setFound(null); setError(''); return }
    if (searchHits.length === 0) {
      setFound(null)
      setError(`Aucun élément de la carte ne correspond à « ${query.trim()} ».`)
      return
    }
    const current = searchIndex % searchHits.length
    // Valider de nouveau la même recherche passe au résultat suivant.
    if (searchHits[current].key === found) { stepSearch(1); return }
    goTo(searchHits[current].key)
    setError('')
  }

  const stepSearch = delta => {
    if (searchHits.length === 0) return
    const next = (searchIndex + delta + searchHits.length) % searchHits.length
    setSearchIndex(next)
    goTo(searchHits[next].key)
    setError('')
  }

  const exportCsv = () => downloadCsv(csvName, [{
    title: 'Cartographie de la CMDB', header: ['Tier', 'Élément', 'Relation', 'Élément relié', 'Distance'],
    rows: tableRows(map).map(r => [tierLabel(r.tier), nodeName(r.node), r.relation, nodeName(r.other), r.distance]),
  }])

  const exportSvg = () => {
    const doc = exportRef.current?.()
    if (!doc) return
    const blob = new Blob([doc], { type: 'image/svg+xml;charset=utf-8' })
    const url = URL.createObjectURL(blob)
    const a = document.createElement('a')
    a.href = url
    a.download = (csvName || 'tafarina-cartographie.csv').replace(/\.csv$/i, '') + '.svg'
    a.click()
    URL.revokeObjectURL(url)
  }

  // CAR-12 : panne simulée (simple ou multi-pannes), sans rien modifier ni notifier.
  const touched = useMemo(
    () => (map?.nodes && failingKeys.size > 0 ? touchedByMany(map, failingKeys) : null),
    [map, failingKeys],
  )
  const byKey = useMemo(() => new Map((map?.nodes ?? []).map(n => [n.key, n])), [map])
  const touchedServices = touched ? [...touched.nodes].map(k => byKey.get(k)).filter(n => n?.kind === 'service') : []
  const undrawn = keys => [...keys].filter(k => !drawn.has(k)).length

  // Plus court chemin A -> B
  const shortest = useMemo(
    () => (map && pathMode && pathStart && pathEnd ? shortestPath(map, pathStart, pathEnd) : null),
    [map, pathMode, pathStart, pathEnd],
  )

  // Mode Projecteur (amont/aval/chaîne)
  const spotlightSet = useMemo(
    () => (map && selectedKey && spotlight !== 'none' ? neighborhood(map, selectedKey, spotlight) : null),
    [map, selectedKey, spotlight],
  )

  const degrees = useMemo(() => (map?.nodes ? nodeDegrees(map) : new Map()), [map])

  // CAR-14 : les composants critiques se calculent dans l'API, sur toute la CMDB ; la carte ne fait que les montrer.
  const toggleCritical = () => {
    if (showCritical) { setShowCritical(false); return }
    setShowCritical(true)
    setError('')
    if (critical) return
    const asked = map
    api.configurationItems.critical()
      .then(rows => mapRef.current === asked && setCritical(new Map(rows.map(c => [`ci:${c.id}`, c]))))
      .catch(e => { if (mapRef.current === asked) { setShowCritical(false); setError(e.message) } })
  }
  const criticalCount = critical ? map.nodes.filter(n => critical.has(n.key)).length : 0

  // CAR-13 : écarts de continuité (carte d'un service), marqués sur leurs nœuds et détaillés dans l'inspecteur.
  const coherenceByKey = useMemo(() => {
    const m = new Map()
    for (const item of map?.coherence ?? []) {
      if (!item.key) continue
      if (!m.has(item.key)) m.set(item.key, [])
      m.get(item.key).push(item.message)
    }
    return m
  }, [map])
  const incoherent = useMemo(() => new Set(coherenceByKey.keys()), [coherenceByKey])

  const counts = useMemo(
    () => map && TIERS.map(t => ({ ...t, count: map.nodes.filter(n => n.tier === t.tier).length })),
    [map],
  )
  // Jusqu'à 500 choix : la liste n'est pas reconstruite à chaque clic sur la carte.
  const failureOptions = useMemo(
    () => (map?.nodes ?? []).filter(n => !n.hidden).map(n => <option key={n.key} value={n.key}>{n.reference} {n.title}</option>),
    [map],
  )

  // Plein écran du panneau entier : la recherche, la simulation et son résultat restent visibles.
  useEffect(() => {
    const sync = () => setFullscreen(!!panelRef.current && document.fullscreenElement === panelRef.current)
    document.addEventListener('fullscreenchange', sync)
    return () => document.removeEventListener('fullscreenchange', sync)
  }, [])
  const toggleFullscreen = () => {
    if (document.fullscreenElement) { document.exitFullscreen(); return }
    if (fullscreen || !panelRef.current?.requestFullscreen) { setFullscreen(f => !f); return }
    Promise.resolve(panelRef.current.requestFullscreen()).catch(() => setFullscreen(true))
  }

  const toggleFailingKey = useCallback(key => {
    setPathMode(false); setPathStart(null); setPathEnd(null)
    setFailingKeys(prev => {
      const next = new Set(prev)
      if (next.has(key)) next.delete(key)
      else next.add(key)
      return next
    })
  }, [])

  const handleSelectNode = useCallback(node => {
    if (!node) return
    if (simMode && !node.hidden) {
      toggleFailingKey(node.key)
      setSelectedKey(node.key)
      return
    }
    if (pathMode && !node.hidden) {
      if (!pathStart || (pathStart && pathEnd)) {
        setPathStart(node.key); setPathEnd(null)
      } else {
        setPathEnd(node.key)
      }
      setSelectedKey(node.key)
      return
    }
    setSelectedKey(node.key)
  }, [simMode, pathMode, pathStart, pathEnd, toggleFailingKey])

  const handleToggleTier = useCallback(tier => {
    setCollapsedTiers(prev => {
      const next = new Set(prev)
      if (next.has(tier)) next.delete(tier)
      else next.add(tier)
      return next
    })
  }, [])

  const handleToggleCluster = useCallback(hostKey => {
    setCollapsedClusters(prev => {
      const next = new Set(prev)
      if (next.has(hostKey)) next.delete(hostKey)
      else next.add(hostKey)
      return next
    })
  }, [])

  const selectedNode = selectedKey ? byKey.get(selectedKey) : null
  const firstFailing = failingKeys.size === 1 ? [...failingKeys][0] : ''
  const failingNames = [...failingKeys].map(k => nodeName(byKey.get(k))).filter(Boolean)

  return (
    <div ref={panelRef} className={'map-panel' + (fullscreen ? ' is-fullscreen' : '')}>
      {children}
      {error && <Notice tone="error">{error}</Notice>}
      {!map && !error && <Loading />}
      {map?.tooMany && <Notice tone="warn">La carte compte {map.count} éléments, au-delà des 500 qu’elle dessine : choisir un filtre.</Notice>}
      {map && !map.tooMany && <>
        {map.coherence?.length > 0 && (
          <div className="notice warn" role="status">
            <b>Continuité du service : {map.coherence.length} écart{map.coherence.length > 1 ? 's' : ''}</b>
            <ul className="coherence-list">{map.coherence.map((i, k) => <li key={k}>{i.message}</li>)}</ul>
          </div>)}
        {map.truncated && <Notice tone="warn">Carte tronquée aux 500 éléments les plus proches : {map.omitted} ne sont pas dessinés.</Notice>}

        <div className="map-toolbar">
          <div role="group" aria-label="Affichage" className="segmented">
            <button type="button" className={'btn small' + (mode === 'carte' ? '' : ' ghost')} aria-pressed={mode === 'carte'} onClick={() => setMode('carte')}>Carte</button>
            <button type="button" className={'btn small' + (mode === 'tableau' ? '' : ' ghost')} aria-pressed={mode === 'tableau'} onClick={() => { if (fullscreen) toggleFullscreen(); setMode('tableau') }}>Tableau</button>
          </div>

          <form onSubmit={search} className="map-search" role="search">
            <input
              ref={searchInputRef}
              aria-label="Chercher un élément de la carte"
              placeholder="Référence ou nom (/)"
              value={query}
              onChange={e => { setQuery(e.target.value); setSearchIndex(0); setError('') }}
              className="map-search-input"
            />
            {query.trim() && (
              <span className="map-search-count muted small" aria-live="polite">
                {searchHits.length > 0 ? `${(searchIndex % searchHits.length) + 1}/${searchHits.length}` : '0/0'}
              </span>
            )}
            {searchHits.length > 1 && <>
              <button type="button" className="btn ghost small" aria-label="Occurrence précédente" onClick={() => stepSearch(-1)}>↑</button>
              <button type="button" className="btn ghost small" aria-label="Occurrence suivante" onClick={() => stepSearch(1)}>↓</button>
            </>}
            <button className="btn ghost small" type="submit">Chercher</button>
          </form>

          <select
            aria-label="Simuler la panne d’un élément"
            value={firstFailing}
            onChange={e => {
              const v = e.target.value
              setPathMode(false); setPathStart(null); setPathEnd(null)
              if (!v) { setFailingKeys(new Set()); setSimMode(false) }
              else { setFailingKeys(new Set([v])); setSimMode(true) }
            }}
            className="map-simulate"
          >
            <option value="">Simuler une panne…</option>
            {failureOptions}
          </select>

          <button type="button" className={'btn small' + (simMode ? '' : ' ghost')} aria-pressed={simMode}
            onClick={() => {
              setPathMode(false); setPathStart(null); setPathEnd(null)
              setSimMode(s => { if (s) setFailingKeys(new Set()); return !s })
            }}>
            Multi-pannes{failingKeys.size > 0 ? ` (${failingKeys.size})` : ''}
          </button>

          <button type="button" className={'btn small' + (pathMode ? '' : ' ghost')} aria-pressed={pathMode}
            onClick={() => {
              setSimMode(false); setFailingKeys(new Set())
              setPathMode(p => { if (p) { setPathStart(null); setPathEnd(null) } return !p })
            }}>
            Chemin A → B
          </button>

          {mode === 'carte' && (
            <button type="button" className={'btn small' + (showCritical ? '' : ' ghost')} aria-pressed={showCritical} onClick={toggleCritical}>
              Composants critiques{critical ? ` (${criticalCount})` : ''}
            </button>
          )}

          <button type="button" className="btn ghost small map-options-toggle" aria-expanded={optionsOpen}
            onClick={() => setOptionsOpen(o => !o)}>
            Options {optionsOpen ? '▴' : '▾'}
          </button>

          <span className="muted small">{counts.map(c => `${c.label.split(' — ')[0]} : ${c.count}`).join(' · ')}</span>
        </div>

        <div className={'map-subbar' + (optionsOpen ? ' is-open' : '')}>
          {mode === 'carte' && <>
            <label className="map-subbar-field">
              <span className="muted small">Relations</span>
              <select aria-label="Filtrer par famille de relations" value={relationKind} onChange={e => setRelationKind(e.target.value)}>
                <option value="">Toutes</option>
                <option value="structure">Structure (Héberge / Dépend / Supporte)</option>
                <option value="flow">Flux et données (Se connecte / Lit / Écrit)</option>
              </select>
            </label>

            <button type="button" className="btn ghost small" onClick={() => setOrientation(o => (o === 'vertical' ? 'horizontal' : 'vertical'))}>
              Orientation : {orientation === 'vertical' ? 'Verticale ↕' : 'Horizontale ↔'}
            </button>

            <label className="map-subbar-check">
              <input type="checkbox" checked={showAllLabels} onChange={e => setShowAllLabels(e.target.checked)} />
              <span>Libellés d’arêtes</span>
            </label>

            <label className="map-subbar-check">
              <input type="checkbox" checked={hideIsolated} onChange={e => setHideIsolated(e.target.checked)} />
              <span>Masquer les isolés ({filtered?.isolatedCount ?? 0})</span>
            </label>
          </>}

          <button type="button" className="btn ghost small" onClick={exportCsv} disabled={map.nodes.length === 0}>Exporter (CSV / Excel)</button>
          {mode === 'carte' && (
            <button type="button" className="btn ghost small" onClick={exportSvg} disabled={map.nodes.length === 0}>Export SVG</button>
          )}
        </div>

        {(touched || simMode) && (
          <div className="notice warn" role="status">
            {failingKeys.size === 0 ? (
              <>Mode simulation multi-pannes actif : cliquez un ou plusieurs éléments sur la carte pour simuler leur panne simultanée. </>
            ) : (
              <>
                Si <b>{failingNames.join(' + ')}</b> {failingKeys.size > 1 ? 'tombent ensemble' : 'tombe'} :{' '}
                {touched.nodes.size === 0 ? 'rien d’autre sur cette carte n’est touché.'
                  : <>{touched.nodes.size} élément{touched.nodes.size > 1 ? 's' : ''} touché{touched.nodes.size > 1 ? 's' : ''}{touchedServices.length > 0
                    && <>, dont {touchedServices.length > 1 ? 'les services' : 'le service'} {touchedServices.map(s => s.title).join(', ')}</>}.</>}
                {undrawn([...failingKeys, ...touched.nodes]) > 0 && ` ${hiddenText(undrawn([...failingKeys, ...touched.nodes]))}`}
                {' '}Simulation seulement : rien n’est modifié ni notifié.{' '}
              </>
            )}
            <button type="button" className="btn ghost small" onClick={() => { setFailingKeys(new Set()); setSimMode(false) }}>Arrêter la simulation</button>
          </div>
        )}

        {pathMode && (
          <div className="notice info" role="status">
            {!pathStart ? (
              <><b>Chemin A → B</b> : cliquez sur un premier élément (A) sur la carte. </>
            ) : !pathEnd ? (
              <><b>Chemin A → B</b> : départ <b>{nodeName(byKey.get(pathStart))}</b> — cliquez sur la destination (B). </>
            ) : shortest?.found ? (
              <><b>Chemin {nodeName(byKey.get(pathStart))} → {nodeName(byKey.get(pathEnd))}</b> : {shortest.edges.size} saut{shortest.edges.size > 1 ? 's' : ''} ({shortest.nodes.size} éléments).{undrawn(shortest.nodes) > 0 && ` ${hiddenText(undrawn(shortest.nodes))}`} </>
            ) : (
              <>Aucun chemin reliant <b>{nodeName(byKey.get(pathStart))}</b> et <b>{nodeName(byKey.get(pathEnd))}</b> sur cette carte. </>
            )}
            <button type="button" className="btn ghost small" onClick={() => { setPathMode(false); setPathStart(null); setPathEnd(null) }}>Fermer le chemin</button>
          </div>
        )}

        {spotlightSet && !touched && !shortest?.found && selectedNode && (
          <div className="notice info" role="status">
            <b>Mode Projecteur</b> ({spotlight === 'upstream' ? 'amont' : spotlight === 'downstream' ? 'aval' : 'amont + aval'}) autour de <b>{nodeName(selectedNode)}</b> : {spotlightSet.nodes.size} élément{spotlightSet.nodes.size > 1 ? 's' : ''} isolé{spotlightSet.nodes.size > 1 ? 's' : ''}.{undrawn(spotlightSet.nodes) > 0 && ` ${hiddenText(undrawn(spotlightSet.nodes))}`}{' '}
            <button type="button" className="btn ghost small" onClick={() => setSpotlight('none')}>Tout réafficher</button>
          </div>
        )}

        {map.nodes.length === 0 ? <p className="muted">Aucun élément à cartographier.</p>
          : mode === 'tableau' ? (
            <MapTable
              map={map}
              query={query}
              onFocusNode={key => { setMode('carte'); goTo(key) }}
            />
          ) : (
            <Suspense fallback={<Loading />}>
              <div className="map-stage-wrap">
                <CmdbFlow
                  exportRef={exportRef}
                  map={viewMap}
                  found={found}
                  selected={selectedKey}
                  onOpen={n => nodeHref(n) && navigate(nodeHref(n))}
                  failing={failingKeys}
                  touched={touched}
                  spotlight={spotlightSet}
                  shortest={shortest}
                  incoherent={incoherent}
                  coherenceByKey={coherenceByKey}
                  critical={critical}
                  showCritical={showCritical}
                  showAllLabels={showAllLabels}
                  orientation={orientation}
                  collapsedTiers={collapsedTiers}
                  tierCounts={filtered?.tierCounts}
                  onToggleTier={handleToggleTier}
                  clusterSizes={filtered?.clusterSizes}
                  collapsedClusters={collapsedClusters}
                  onToggleCluster={handleToggleCluster}
                  degrees={degrees}
                  onSelect={handleSelectNode}
                  onPaneClick={() => { if (!simMode && !pathMode) { setSelectedKey(null); setSpotlight('none') } }}
                  fullscreen={fullscreen}
                  onToggleFullscreen={toggleFullscreen}
                />
                {selectedNode && (
                  <MapInspector
                    node={selectedNode}
                    map={map}
                    critical={critical?.get(selectedNode.key)}
                    coherenceMessages={coherenceByKey.get(selectedNode.key)}
                    spotlight={spotlight}
                    onSpotlight={setSpotlight}
                    isFailing={failingKeys.has(selectedNode.key)}
                    onToggleFailing={() => { toggleFailingKey(selectedNode.key); setSimMode(true) }}
                    onStartPath={() => {
                      setSimMode(false); setFailingKeys(new Set())
                      setPathMode(true); setPathStart(selectedNode.key); setPathEnd(null)
                    }}
                    onJump={goTo}
                    onClose={() => { setSelectedKey(null); setSpotlight('none') }}
                  />
                )}
              </div>
              <div className="map-legend-bar muted small" aria-label="Légende de la carte">
                <span className="map-legend-item"><span className="map-swatch is-service" />Service</span>
                <span className="map-legend-item"><span className="map-swatch is-ci" />CI</span>
                <span className="map-legend-item"><span className="map-swatch is-down" />Hors service / Impact +1</span>
                <span className="map-legend-item"><span className="map-swatch is-warn" />Impact +2 et plus / Critique / Écart (!)</span>
                <span className="map-legend-item"><span className="map-line is-solid" />Structure</span>
                <span className="map-legend-item"><span className="map-line is-dashed" />Flux réseau / données</span>
                <span className="map-legend-hint">Flèches : de ce qui tombe vers ce qui est touché · Clic = inspecter · Double-clic = fiche</span>
              </div>
            </Suspense>
          )}
      </>}
    </div>
  )
}
