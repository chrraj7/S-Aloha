// CAR-10 : la carte dessinée par React Flow. Ce module est chargé à part (React.lazy) : le reste de
// l'interface ne charge ni la bibliothèque ni sa feuille de style (ADR-0031).
import React, { useEffect, useMemo } from 'react'
import { ReactFlow, ReactFlowProvider, Background, Controls, MiniMap, Panel, Handle, Position, MarkerType, useReactFlow } from '@xyflow/react'
import '@xyflow/react/dist/style.css'
import './map.css'
import { layout, propagation, handlesFor, NODE_WIDTH, NODE_HEIGHT } from './layout'
import { ciIconFor } from '../../../core/components/icons'

// Libellés d'accessibilité de React Flow, en français.
const ARIA = {
  'node.a11yDescription.default': 'Entrée ou espace pour sélectionner ; un double clic ouvre la fiche.',
  'node.a11yDescription.keyboardDisabled': 'Entrée ou espace pour sélectionner ; un double clic ouvre la fiche.',
  'node.a11yDescription.ariaLiveMessage': ({ direction }) => `Élément déplacé vers ${direction}.`,
  'edge.a11yDescription.default': 'Entrée ou espace pour sélectionner la relation.',
  'controls.ariaLabel': 'Commandes de la carte',
  'controls.zoomIn.ariaLabel': 'Zoomer',
  'controls.zoomOut.ariaLabel': 'Dézoomer',
  'controls.fitView.ariaLabel': 'Ajuster à la fenêtre',
  'controls.interactive.ariaLabel': 'Verrouiller ou déverrouiller la carte',
  'minimap.ariaLabel': 'Vue d’ensemble',
  'handle.ariaLabel': 'Point d’attache',
}

const SIDES = { top: Position.Top, bottom: Position.Bottom, right: Position.Right }
const handles = Object.entries(SIDES).flatMap(([side, position]) => [
  <Handle key={'s-' + side} id={'s-' + side} type="source" position={position} isConnectable={false} />,
  <Handle key={'t-' + side} id={'t-' + side} type="target" position={position} isConnectable={false} />,
])

/** Brique d'un élément : l'icône de son type (serveur, réseau, stockage…), puis type, référence et titre, état. */
export function CmdbNode({ data }) {
  const n = data.node
  const Icon = ciIconFor(n.kind, n.ciType)
  const cls = ['cmdb-node', n.kind === 'service' && 'is-service', n.status === 'Out of service' && 'is-down',
    n.hidden && 'is-hidden', data.found && 'is-found', data.failing && 'is-failing', data.touched && 'is-touched',
    data.incoherent && 'is-incoherent'].filter(Boolean).join(' ')
  return (
    <div className={cls} title={n.hidden ? n.title : `${n.reference} ${n.title}`}>
      {handles}
      <span className="cmdb-icon"><Icon size={22} /></span>
      <div className="cmdb-text">
        <div className="cmdb-type">{n.kind === 'service' ? 'Service' : n.ciType}</div>
        <div className="cmdb-title">{n.hidden ? n.title : <>{n.reference} · {n.title}</>}</div>
        {!n.hidden && <div className="cmdb-meta">{[n.status, n.criticality].filter(Boolean).join(' · ')}</div>}
      </div>
    </div>
  )
}

function Band({ data }) {
  return <div className="cmdb-band" style={{ width: data.width, height: data.height }}>{data.label}</div>
}

const nodeTypes = { cmdb: CmdbNode, band: Band }

/**
 * Échelle plancher à l'ouverture (audit de design, A41) : une grande carte ajustée à la fenêtre rendait ses
 * textes à moins de 5 px. Elle s'ouvre donc lisible, quitte à être partielle ; « Tout voir » donne la vue d'ensemble.
 */
export const OPENING = { minZoom: 0.6, maxZoom: 1 }

function Flow({ map, found, onOpen, failing, touched, incoherent, onSelect }) {
  const { setCenter, fitView } = useReactFlow()
  const { nodes, edges, positions } = useMemo(() => {
    const { positions, bands, width } = layout(map.nodes, map.edges)
    const bandNodes = bands.map(b => ({
      id: 'band:' + b.tier, type: 'band', position: { x: -60, y: b.y }, selectable: false, draggable: false, focusable: false,
      zIndex: -1, data: { label: b.label, width: width + 120, height: b.height },
    }))
    const nodes = map.nodes.map(n => ({
      id: n.key, type: 'cmdb', position: positions[n.key], draggable: true,
      data: { node: n, found: n.key === found, failing: n.key === failing, touched: !!touched?.nodes.has(n.key), incoherent: !!incoherent?.has(n.key) },
      ariaLabel: n.hidden ? n.title : `${n.kind === 'service' ? 'Service' : n.ciType} ${n.reference} ${n.title}`,
    }))
    const byKey = new Map(map.nodes.map(n => [n.key, n]))
    const name = k => { const n = byKey.get(k); return n.hidden ? n.title : n.reference }
    const edges = map.edges.map((e, i) => {
      // CAR-10 : la flèche suit la propagation d'une panne, de ce qui tombe vers ce qui est touché.
      const { from, to } = propagation(e)
      const attach = handlesFor(positions[from], positions[to])
      return {
        id: `e${i}`, source: from, target: to, label: e.relation,
        className: touched?.edges.has(i) ? 'is-touched' : undefined, animated: !!touched?.edges.has(i),
        sourceHandle: attach.source, targetHandle: attach.target,
        // Une arête qui saute une ligne passe en équerre à droite de la colonne, même quand ses deux nœuds sont alignés.
        ...(attach.source === 's-right' ? { type: 'smoothstep', pathOptions: { offset: 28, borderRadius: 10 } } : {}),
        markerEnd: { type: MarkerType.ArrowClosed, width: 16, height: 16 },
        ariaLabel: `${e.relation} ; une panne de ${name(from)} touche ${name(to)}`,
      }
    })
    return { nodes: [...bandNodes, ...nodes], edges, positions }
  }, [map, found, failing, touched, incoherent])

  useEffect(() => {
    const p = found && positions[found]
    if (p) setCenter(p.x + NODE_WIDTH / 2, p.y + NODE_HEIGHT / 2, { zoom: 1.2, duration: 400 })
  }, [found, positions, setCenter])

  return (
    <ReactFlow nodes={nodes} edges={edges} nodeTypes={nodeTypes} fitView fitViewOptions={OPENING} minZoom={0.1} maxZoom={2}
      nodesConnectable={false} elementsSelectable edgesFocusable deleteKeyCode={null} ariaLabelConfig={ARIA}
      onNodeDoubleClick={(_, node) => node.type === 'cmdb' && onOpen(node.data.node)}
      onNodeClick={(_, node) => node.type === 'cmdb' && onSelect?.(node.data.node)}
      proOptions={{ hideAttribution: true }}>
      <Background gap={24} />
      <Controls showInteractive={false} />
      <Panel position="top-right" className="cmdb-panel">
        <button type="button" className="btn ghost small" onClick={() => fitView({ duration: 300 })}>Tout voir</button>
        <button type="button" className="btn ghost small" onClick={() => fitView({ ...OPENING, duration: 300 })}>Vue lisible</button>
      </Panel>
      <MiniMap pannable zoomable nodeClassName={n => n.type === 'band' ? 'mini-band'
        : n.data.failing ? 'mini-down' : n.data.touched ? 'mini-touched'
        : n.data.node.hidden ? 'mini-hidden' : n.data.node.status === 'Out of service' ? 'mini-down'
          : n.data.node.kind === 'service' ? 'mini-service' : 'mini-ci'} />
    </ReactFlow>
  )
}

/** La carte : `map` est la réponse de l'API (nœuds, arêtes) ; `found`, la clé du nœud recherché ; `onOpen`, l'ouverture d'une fiche. */
export default function CmdbFlow(props) {
  return (
    <div className="cmdb-flow" role="region" aria-label="Carte de la CMDB">
      <ReactFlowProvider><Flow {...props} /></ReactFlowProvider>
    </div>
  )
}
