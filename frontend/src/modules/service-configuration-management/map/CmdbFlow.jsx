// CAR-10 : la carte dessinée par React Flow. Ce module est chargé à part (React.lazy) : le reste de
// l'interface ne charge ni la bibliothèque ni sa feuille de style (ADR-0031).
import React, { memo, useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { ReactFlow, ReactFlowProvider, Background, Controls, MiniMap, Panel, Handle, Position, MarkerType, useReactFlow } from '@xyflow/react'
import '@xyflow/react/dist/style.css'
import './map.css'
import { layout, propagation, handlesFor, isFlowRelation, NODE_WIDTH, NODE_HEIGHT } from './layout'
import { mapSvg, COLOR_TOKENS } from './exportSvg'
import { ciIconFor } from '../../../core/components/icons'

// Libellés d'accessibilité de React Flow, en français.
const ARIA = {
  'node.a11yDescription.default': 'Entrée ou espace pour inspecter ; les flèches déplacent l’élément inspecté ; un double clic ouvre la fiche.',
  'node.a11yDescription.keyboardDisabled': 'Entrée ou espace pour inspecter ; un double clic ouvre la fiche.',
  'node.a11yDescription.ariaLiveMessage': ({ direction }) => `Élément déplacé vers ${direction}.`,
  'edge.a11yDescription.default': 'Relation entre deux éléments de la carte.',
  'controls.ariaLabel': 'Commandes de la carte',
  'controls.zoomIn.ariaLabel': 'Zoomer',
  'controls.zoomOut.ariaLabel': 'Dézoomer',
  'controls.fitView.ariaLabel': 'Ajuster à la fenêtre',
  'controls.interactive.ariaLabel': 'Verrouiller ou déverrouiller la carte',
  'minimap.ariaLabel': 'Vue d’ensemble',
  'handle.ariaLabel': 'Point d’attache',
}

const SIDES = { top: Position.Top, bottom: Position.Bottom, right: Position.Right, left: Position.Left }
const handles = Object.entries(SIDES).flatMap(([side, position]) => [
  <Handle key={'s-' + side} id={'s-' + side} type="source" position={position} isConnectable={false} />,
  <Handle key={'t-' + side} id={'t-' + side} type="target" position={position} isConnectable={false} />,
])

/** Seuil de zoom sous lequel la carte passe en niveau de détail compact (LOD). */
export const LOD_ZOOM = 0.56

/** Brique d'un élément : icône de type, référence et titre, métadonnées, degrés, badges d'impact, de composant critique et de cluster. */
export const CmdbNode = memo(function CmdbNode({ data }) {
  const n = data.node
  const Icon = ciIconFor(n.kind, n.ciType)
  const impactDist = data.impactDist
  const cls = [
    'cmdb-node',
    n.kind === 'service' && 'is-service',
    n.status === 'Hors service' && 'is-down',
    n.hidden && 'is-hidden',
    data.found && 'is-found',
    data.selected && 'is-selected',
    data.failing && 'is-failing',
    data.touched && (impactDist === 1 ? 'is-impact-direct' : 'is-touched'),
    data.inShortest && 'is-shortest',
    data.criticalHighlight && 'is-critical',
    data.dimmed && 'is-dim',
    data.incoherent && 'is-incoherent',
  ].filter(Boolean).join(' ')
  const metaParts = [n.status, n.criticality].filter(Boolean)
  const deg = data.degree
  const degText = deg ? `↑${deg.up} ↓${deg.down}` : ''
  const clusterSize = data.clusterSize || 0
  return (
    <div className={cls} title={n.hidden ? n.title : `${n.reference} ${n.title}`}>
      {handles}
      <span className="cmdb-icon"><Icon size={22} /></span>
      <div className="cmdb-text">
        <div className="cmdb-type">{n.kind === 'service' ? 'Service' : n.ciType}</div>
        <div className="cmdb-title">{n.hidden ? n.title : <>{n.reference} · {n.title}</>}</div>
        {!n.hidden && (
          <div className="cmdb-meta">
            <span>{metaParts.join(' · ')}</span>
            {degText && <span className="cmdb-deg" aria-label={`${deg.up} amont, ${deg.down} aval`}>{degText}</span>}
          </div>
        )}
      </div>
      {data.incoherent && (
        <span className="cmdb-badge-warn" title={data.coherenceTip || 'Écart de continuité'} aria-label="Écart de continuité">!</span>
      )}
      {data.failing ? (
        <span className="cmdb-pill is-error">PANNE</span>
      ) : impactDist >= 1 ? (
        <span className={'cmdb-pill ' + (impactDist === 1 ? 'is-error' : 'is-warn')}>+{impactDist}</span>
      ) : data.criticalHighlight ? (
        <span className="cmdb-pill is-warn">Critique</span>
      ) : clusterSize > 0 && data.onToggleCluster ? (
        <button
          type="button"
          className="nodrag nopan cmdb-pill is-cluster"
          title={data.clusterCollapsed ? `Déplier les ${clusterSize} éléments hébergés` : `Replier les ${clusterSize} éléments hébergés`}
          onClick={e => { e.stopPropagation(); data.onToggleCluster(n.key) }}
        >
          {data.clusterCollapsed ? `+${clusterSize}` : `−${clusterSize}`}
        </button>
      ) : null}
    </div>
  )
})

const Band = memo(function Band({ data }) {
  return (
    <div className={'cmdb-band' + (data.alt ? ' is-alt' : '') + (data.collapsed ? ' is-collapsed' : '')}
      style={{ width: data.width, height: data.height }}>
      <span className="cmdb-band-label" title={data.label}>{data.label} ({data.count})</span>
      {data.onToggle && (
        <button
          type="button"
          className="nodrag nopan cmdb-band-toggle"
          onClick={e => { e.stopPropagation(); data.onToggle(data.tier) }}
        >
          {data.collapsed ? 'Déplier ▾' : 'Replier ▴'}
        </button>
      )}
    </div>
  )
})

const nodeTypes = { cmdb: CmdbNode, band: Band }

/**
 * Échelle plancher à l'ouverture (audit de design, A41) : une grande carte ajustée à la fenêtre rendait ses
 * textes à moins de 5 px. Elle s'ouvre donc lisible, quitte à être partielle ; « Tout voir » donne la vue d'ensemble.
 */
export const OPENING = { minZoom: 0.6, maxZoom: 1 }

/** Écarts des canaux d'une arête longue : tous tiennent entre deux colonnes, sans passer derrière la brique voisine. */
export const LANES = [12, 18, 24, 30]

/** Taille fixe d'une brique, donnée comme déjà mesurée : sans elle, React Flow oublie les points d'attache de chaque
 * élément redessiné jusqu'à la mesure suivante, et ses arêtes disparaissent le temps d'une image. */
const MEASURED = { width: NODE_WIDTH, height: NODE_HEIGHT }

/**
 * Rend le même objet tant que ses dépendances ne changent pas : React Flow et `memo` ne redessinent alors que
 * les éléments dont l'état change, et non toute la carte à chaque clic.
 */
function useStable() {
  const cache = useRef(new Map())
  return useCallback((id, deps, make) => {
    const known = cache.current.get(id)
    if (known && known.deps.length === deps.length && known.deps.every((d, i) => Object.is(d, deps[i]))) return known.value
    const value = make()
    cache.current.set(id, { deps, value })
    return value
  }, [])
}

function Flow({
  map, found, selected, onOpen, failing, touched, spotlight, shortest, incoherent, coherenceByKey,
  critical, showCritical, showAllLabels, orientation = 'vertical', collapsedTiers, tierCounts, onToggleTier,
  clusterSizes, collapsedClusters, onToggleCluster, degrees, onSelect, onPaneClick, fullscreen, onToggleFullscreen,
  exportRef,
}) {
  const { setCenter, fitView } = useReactFlow()
  const [customPos, setCustomPos] = useState({})
  const [zoomPct, setZoomPct] = useState(100)
  const [isFar, setIsFar] = useState(false)

  // Géométrie découplée des états visuels (clic, recherche, simulation, projecteur) : pas de recalcul de layout.
  const geo = useMemo(
    () => layout(map.nodes, map.edges, { orientation, collapsedTiers, tierCounts }),
    [map, orientation, collapsedTiers, tierCounts],
  )
  useEffect(() => { setCustomPos({}) }, [geo])
  const stable = useStable()

  const failingSet = useMemo(() => {
    if (!failing) return new Set()
    if (failing instanceof Set) return failing
    return Array.isArray(failing) ? new Set(failing) : new Set([failing])
  }, [failing])

  const simActive = failingSet.size > 0
  const shortestActive = !!shortest?.found
  const spotlightActive = !simActive && !shortestActive && !!spotlight

  const { nodes, edges } = useMemo(() => {
    const bandNodes = geo.bands.map((b, idx) => stable('band:' + b.tier, [b, onToggleTier], () => ({
      id: 'band:' + b.tier, type: 'band', position: { x: b.x, y: b.y }, width: b.width, height: b.height,
      selectable: false, draggable: false, focusable: false, zIndex: -1,
      data: {
        tier: b.tier, label: b.label, width: b.width, height: b.height, collapsed: b.collapsed, count: b.count,
        alt: idx % 2 === 1, onToggle: onToggleTier,
      },
    })))

    const cmdbNodes = map.nodes.map(n => {
      const pos = customPos[n.key] ?? geo.positions[n.key] ?? { x: 0, y: 0 }
      const isFailing = failingSet.has(n.key)
      const isTouched = !!touched?.nodes.has(n.key)
      const impactDist = touched?.distances?.get(n.key)
      const inShortest = !!shortest?.nodes.has(n.key)
      const isCritical = !!showCritical && !!critical?.has(n.key)
      const dimmed =
        (simActive && !isFailing && !isTouched) ||
        (shortestActive && !inShortest) ||
        (spotlightActive && !spotlight.nodes.has(n.key)) ||
        (!!showCritical && !!critical && !simActive && !shortestActive && !spotlightActive && !isCritical && n.kind !== 'service')
      const degree = degrees?.get(n.key)
      const state = {
        found: n.key === found,
        selected: n.key === selected,
        failing: isFailing,
        touched: isTouched,
        impactDist: isTouched ? (impactDist ?? 1) : undefined,
        inShortest,
        criticalHighlight: isCritical,
        dimmed,
        incoherent: !!incoherent?.has(n.key),
        coherenceTip: coherenceByKey?.get(n.key)?.join(' · '),
        clusterSize: clusterSizes?.get(n.key) ?? 0,
        clusterCollapsed: !!collapsedClusters?.has(n.key),
        onToggleCluster,
      }
      return stable(n.key, [n, pos.x, pos.y, degree, ...Object.values(state)], () => ({
        id: n.key,
        type: 'cmdb',
        position: pos,
        width: NODE_WIDTH,
        height: NODE_HEIGHT,
        measured: MEASURED,
        draggable: true,
        selected: state.selected,
        data: { node: n, degree, ...state },
        ariaLabel: n.hidden ? n.title : `${n.kind === 'service' ? 'Service' : n.ciType} ${n.reference} ${n.title}`,
      }))
    })

    const byKey = new Map(map.nodes.map(n => [n.key, n]))
    const name = k => { const n = byKey.get(k); return !n ? k : n.hidden ? n.title : n.reference }
    const lanes = new Map()
    const edges = map.edges.map((e, rank) => {
      const i = e.index ?? rank   // rang dans la carte entière, par lequel les analyses désignent l'arête
      // CAR-10 : la flèche suit la propagation d'une panne, de ce qui tombe vers ce qui est touché.
      const { from, to } = propagation(e)
      const fromPos = customPos[from] ?? geo.positions[from] ?? { x: 0, y: 0 }
      const toPos = customPos[to] ?? geo.positions[to] ?? { x: 0, y: 0 }
      const attach = handlesFor(fromPos, toPos, orientation)
      const isTouched = !!touched?.edges.has(i)
      const isShortest = !!shortest?.edges.has(i)
      const isFocus = spotlightActive
        ? spotlight.edges.has(i)
        : (!simActive && !shortestActive && !!selected && (from === selected || to === selected))
      const isDim = (simActive && !isTouched) || (shortestActive && !isShortest) || (spotlightActive && !isFocus)
      // Arête qui saute une ligne : un canal par arête à droite de la colonne, pour ne pas les empiler.
      let offset
      if (orientation === 'vertical' && attach.source === 's-right') {
        const column = Math.max(fromPos.x, toPos.x)
        const lane = lanes.get(column) ?? 0
        lanes.set(column, lane + 1)
        offset = LANES[lane % LANES.length]
      }
      const edgeCls = [
        isFlowRelation(e.relation) && 'is-flow',
        isTouched && 'is-touched',
        isShortest && 'is-shortest',
        isFocus && 'is-focus',
        (isTouched || isShortest || isFocus) && 'is-active',
        isDim && 'is-dim',
      ].filter(Boolean).join(' ')
      const ariaLabel = `${e.relation} ; une panne de ${name(from)} touche ${name(to)}`
      return stable(`e${i}`, [from, to, edgeCls, attach.source, attach.target, offset, ariaLabel], () => ({
        id: `e${i}`,
        source: from,
        target: to,
        label: e.relation,
        className: edgeCls || undefined,
        animated: isTouched || isShortest,
        sourceHandle: attach.source,
        targetHandle: attach.target,
        ...(offset != null ? { type: 'smoothstep', pathOptions: { offset, borderRadius: Math.min(10, offset) } } : {}),
        markerEnd: { type: MarkerType.ArrowClosed, width: 16, height: 16 },
        ariaLabel,
      }))
    })
    return { nodes: [...bandNodes, ...cmdbNodes], edges }
  }, [
    geo, map, customPos, found, selected, failingSet, touched, spotlight, shortest, incoherent, coherenceByKey,
    critical, showCritical, orientation, onToggleTier, clusterSizes, collapsedClusters, onToggleCluster, degrees,
    simActive, shortestActive, spotlightActive, stable,
  ])

  // Les déplacements se lisent sans relancer l'effet : sinon, déplacer un élément recentrerait la carte sur le dernier trouvé.
  const positionsRef = useRef(customPos)
  positionsRef.current = customPos
  useEffect(() => {
    const p = found && (positionsRef.current[found] ?? geo.positions[found])
    if (p) setCenter(p.x + NODE_WIDTH / 2, p.y + NODE_HEIGHT / 2, { zoom: 1.15, duration: 350 })
  }, [found, geo, setCenter])

  const syncZoom = useCallback((zoom) => {
    if (typeof zoom !== 'number') return
    setZoomPct(Math.round(zoom * 100))
    setIsFar(zoom < LOD_ZOOM)
  }, [])

  // Un déplacement suit le pointeur (ou les flèches) ; il ne s'enregistre pas (CAR-10).
  const onNodesChange = useCallback(changes => {
    const moved = changes.getByType('position').filter(c => c.position)
    if (moved.length > 0) setCustomPos(prev => ({ ...prev, ...Object.fromEntries(moved.map(c => [c.id, c.position])) }))
  }, [])

  // React Flow n'appelle pas `onNodeClick` au clavier : Entrée ou espace sur un élément l'inspecte, comme un clic.
  const onKeyDown = e => {
    if ((e.key !== 'Enter' && e.key !== ' ') || !e.target.classList?.contains('react-flow__node-cmdb')) return
    const node = map.nodes.find(n => n.key === e.target.dataset.id)
    if (!node) return
    e.preventDefault()
    onSelect?.(node)
  }

  // Export SVG : la carte entière, telle qu'elle est réglée, y compris ce qui est hors de l'écran.
  useEffect(() => {
    if (!exportRef) return undefined
    exportRef.current = () => {
      const style = getComputedStyle(document.documentElement)
      return mapSvg({ nodes, edges, bands: geo.bands, labels: showAllLabels,
        colors: Object.fromEntries(COLOR_TOKENS.map(t => [t, style.getPropertyValue(t).trim()])) })
    }
    return () => { exportRef.current = null }
  }, [exportRef, nodes, edges, geo, showAllLabels])

  const hasCustomPos = Object.keys(customPos).length > 0

  return (
    <div
      onKeyDown={onKeyDown}
      className={[
        'cmdb-flow',
        showAllLabels && 'show-all-labels',
        isFar && 'is-lod-far',
      ].filter(Boolean).join(' ')}
      role="region"
      aria-label="Carte de la CMDB"
    >
      <ReactFlow
        nodes={nodes}
        edges={edges}
        nodeTypes={nodeTypes}
        fitView
        fitViewOptions={OPENING}
        minZoom={0.1}
        maxZoom={2}
        onlyRenderVisibleElements
        nodesConnectable={false}
        elementsSelectable
        edgesFocusable
        deleteKeyCode={null}
        ariaLabelConfig={ARIA}
        onInit={inst => syncZoom(inst?.getZoom?.())}
        onMoveEnd={(_, vp) => syncZoom(vp?.zoom)}
        onNodesChange={onNodesChange}
        onNodeDoubleClick={(_, node) => node.type === 'cmdb' && onOpen(node.data.node)}
        onNodeClick={(_, node) => node.type === 'cmdb' && onSelect?.(node.data.node)}
        onPaneClick={() => onPaneClick?.()}
        proOptions={{ hideAttribution: true }}
      >
        <Background gap={24} />
        <Controls showInteractive={false} />
        <Panel position="top-left" className="cmdb-panel cmdb-status-panel">
          <span className="cmdb-zoom-pill" aria-label="Niveau de zoom">{zoomPct} %</span>
          {isFar && <span className="cmdb-lod-pill">Vue compacte</span>}
        </Panel>
        <Panel position="top-right" className="cmdb-panel">
          <button type="button" className="btn ghost small" onClick={() => fitView({ duration: 300 })}>Tout voir</button>
          <button type="button" className="btn ghost small" onClick={() => fitView({ ...OPENING, duration: 300 })}>Vue lisible</button>
          {hasCustomPos && (
            <button type="button" className="btn ghost small" onClick={() => setCustomPos({})}>Réaligner</button>
          )}
          {onToggleFullscreen && (
            <button type="button" className="btn ghost small" onClick={onToggleFullscreen}>
              {fullscreen ? 'Quitter plein écran' : 'Plein écran'}
            </button>
          )}
        </Panel>
        <MiniMap
          position="bottom-left"
          pannable
          zoomable
          nodeClassName={n => n.type === 'band' ? 'mini-band'
            : n.data.failing ? 'mini-down'
            : n.data.touched ? 'mini-touched'
            : n.data.inShortest ? 'mini-service'
            : n.data.node.hidden ? 'mini-hidden'
            : n.data.node.status === 'Hors service' ? 'mini-down'
            : n.data.node.kind === 'service' ? 'mini-service' : 'mini-ci'}
        />
      </ReactFlow>
    </div>
  )
}

/** La carte : `map` est la réponse de l'API (nœuds, arêtes) ; `found`, la clé du nœud recherché ; `onOpen`, l'ouverture d'une fiche. */
export default function CmdbFlow(props) {
  return (
    <ReactFlowProvider>
      <Flow {...props} />
    </ReactFlowProvider>
  )
}
