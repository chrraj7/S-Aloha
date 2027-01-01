import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { act, cleanup, fireEvent, render, screen } from '@testing-library/react'

// React Flow ne se dessine pas dans jsdom : on garde ses propriétés et ce qu'il contient.
const fitView = vi.fn()
let flowProps
vi.mock('@xyflow/react', () => ({
  ReactFlow: ({ children, ...props }) => { flowProps = props; return <div data-testid="flow">{children}</div> },
  ReactFlowProvider: ({ children }) => <>{children}</>,
  Background: () => null, Controls: () => null, MiniMap: () => null, Handle: () => null,
  Panel: ({ children }) => <div>{children}</div>,
  Position: { Top: 'top', Bottom: 'bottom', Right: 'right', Left: 'left' }, MarkerType: { ArrowClosed: 'arrowclosed' },
  useReactFlow: () => ({ setCenter: vi.fn(), fitView }),
}))
vi.mock('@xyflow/react/dist/style.css', () => ({}))
vi.mock('./map.css', () => ({}))

const { default: CmdbFlow, OPENING, LANES } = await import('./CmdbFlow')

afterEach(() => { cleanup(); vi.clearAllMocks() })

const map = {
  nodes: [
    { key: 'service:3', kind: 'service', id: 3, tier: 2, reference: 'SVC-2026-0003', title: 'Paie', status: 'En service', hidden: false },
    { key: 'ci:7', kind: 'ci', id: 7, tier: 1, reference: 'CI-2026-0007', title: 'Portail', ciType: 'Application', status: 'En service', hidden: false },
  ],
  edges: [{ source: 'ci:7', target: 'service:3', relation: 'Supporte' }],
}

// Audit de design, A41 : la carte s'ouvre lisible, pas ajustée à la fenêtre quoi qu'il en coûte.
it('A41 : l’ouverture a une échelle plancher ; « Tout voir » ajuste à la fenêtre, « Vue lisible » y revient', () => {
  render(<CmdbFlow map={map} onOpen={() => {}} />)
  expect(OPENING.minZoom).toBeGreaterThanOrEqual(0.6)
  expect(flowProps.fitView).toBe(true)
  expect(flowProps.fitViewOptions).toEqual(OPENING)
  // L'utilisateur peut toujours dézoomer plus bas que l'échelle d'ouverture.
  expect(flowProps.minZoom).toBeLessThan(OPENING.minZoom)
  fireEvent.click(screen.getByRole('button', { name: 'Tout voir' }))
  expect(fitView).toHaveBeenLastCalledWith({ duration: 300 })
  fireEvent.click(screen.getByRole('button', { name: 'Vue lisible' }))
  expect(fitView).toHaveBeenLastCalledWith({ ...OPENING, duration: 300 })
})

// Demande du mainteneur (2026-12-12) : une icône expressive par type sur chaque brique, plutôt qu'un rectangle muet.
it('chaque brique porte l’icône de son type : service, serveur, réseau, stockage… et « Autre » à défaut', async () => {
  const { CmdbNode } = await import('./CmdbFlow')
  const { ciIconFor, IconCiService, IconCiServer, IconCiNetwork, IconCiStorage, IconCiOther } = await import('../../../core/components/icons')
  expect(ciIconFor('service', undefined)).toBe(IconCiService)
  expect(ciIconFor('ci', 'Serveur')).toBe(IconCiServer)
  expect(ciIconFor('ci', 'Réseau')).toBe(IconCiNetwork)
  expect(ciIconFor('ci', 'Stockage')).toBe(IconCiStorage)
  expect(ciIconFor('ci', 'Type inconnu')).toBe(IconCiOther)
  const { container } = render(<CmdbNode data={{ node: map.nodes[1] }} />)
  const icon = container.querySelector('.cmdb-icon svg')
  expect(icon).toBeTruthy()
  expect(icon.getAttribute('aria-hidden')).not.toBeNull()
  // Le type reste écrit : l'icône ne le remplace pas.
  expect(container.querySelector('.cmdb-type').textContent).toBe('Application')
})

it('active la virtualisation, le zoom sémantique (LOD), les arêtes typées et les badges de nœud', async () => {
  const { CmdbNode } = await import('./CmdbFlow')
  const flowMap = {
    nodes: map.nodes,
    edges: [{ source: 'ci:7', target: 'service:3', relation: 'Se connecte à' }],
  }
  const { container } = render(<CmdbFlow map={flowMap} onOpen={() => {}} />)
  expect(flowProps.onlyRenderVisibleElements).toBe(true)
  expect(flowProps.edges[0].className).toContain('is-flow')

  // Zoom sous le seuil LOD : la carte passe en vue compacte.
  act(() => { flowProps.onMoveEnd?.(null, { zoom: 0.4 }) })
  expect(container.querySelector('.cmdb-flow').classList.contains('is-lod-far')).toBe(true)
  expect(screen.getByText('Vue compacte')).toBeTruthy()

  // Badges de nœud : degrés, écart de continuité avec infobulle, impact +1, et bouton de cluster.
  const onToggleCluster = vi.fn()
  const rendered = render(
    <CmdbNode data={{
      node: map.nodes[1],
      degree: { up: 2, down: 3 },
      incoherent: true,
      coherenceTip: 'RTO dépassé',
      touched: true,
      impactDist: 1,
    }} />,
  )
  expect(rendered.container.querySelector('.cmdb-deg').textContent).toBe('↑2 ↓3')
  expect(rendered.container.querySelector('.cmdb-badge-warn').getAttribute('title')).toBe('RTO dépassé')
  expect(rendered.container.querySelector('.cmdb-pill.is-error').textContent).toBe('+1')

  const clustered = render(
    <CmdbNode data={{ node: map.nodes[1], clusterSize: 5, clusterCollapsed: true, onToggleCluster }} />,
  )
  fireEvent.click(clustered.getByRole('button', { name: '+5' }))
  expect(onToggleCluster).toHaveBeenCalledWith('ci:7')
})

const shownNode = key => flowProps.nodes.find(n => n.id === key)

it('CAR-10 : un élément suit le pointeur pendant le déplacement, et les autres ne sont pas redessinés', async () => {
  // Le vrai jeu de changements de React Flow : une imitation cacherait un changement de sa forme.
  const { NodeChangeset } = await vi.importActual('@xyflow/react')
  render(<CmdbFlow map={map} onOpen={() => {}} />)
  const other = shownNode('service:3'), before = shownNode('ci:7')
  act(() => flowProps.onNodesChange(new NodeChangeset([{ id: 'ci:7', type: 'position', position: { x: 321, y: 123 }, dragging: true }])))
  expect(shownNode('ci:7').position).toEqual({ x: 321, y: 123 })
  expect(shownNode('ci:7')).not.toBe(before)
  expect(shownNode('service:3')).toBe(other)
  fireEvent.click(screen.getByRole('button', { name: 'Réaligner' }))
  expect(shownNode('ci:7').position).toEqual(before.position)
})

it('CAR-10 : un élément redessiné garde sa taille connue, ses arêtes ne disparaissent pas le temps d’une mesure', () => {
  render(<CmdbFlow map={map} onOpen={() => {}} selected="ci:7" />)
  for (const n of flowProps.nodes.filter(x => x.type === 'cmdb')) expect(n.measured).toEqual({ width: n.width, height: n.height })
})

it('un clic ne redessine que l’élément sélectionné : les autres gardent le même objet', () => {
  const lone = { ...map, nodes: [...map.nodes, { ...map.nodes[1], key: 'ci:8', id: 8 }] }
  const { rerender } = render(<CmdbFlow map={lone} onOpen={() => {}} />)
  const kept = shownNode('ci:8'), band = shownNode('band:0'), chosen = shownNode('ci:7')
  rerender(<CmdbFlow map={lone} onOpen={() => {}} selected="ci:7" />)
  expect(shownNode('ci:8')).toBe(kept)
  expect(shownNode('band:0')).toBe(band)
  expect(shownNode('ci:7')).not.toBe(chosen)
  expect(shownNode('ci:7').selected).toBe(true)
})

it('Entrée et espace inspectent l’élément qui a le focus, comme un clic', () => {
  const onSelect = vi.fn()
  render(<CmdbFlow map={map} onOpen={() => {}} onSelect={onSelect} />)
  // React Flow est simulé : l'élément qu'il poserait dans la page l'est ici à sa place.
  const el = document.createElement('div')
  el.className = 'react-flow__node react-flow__node-cmdb'; el.dataset.id = 'ci:7'
  const inner = document.createElement('button')
  el.append(inner)
  screen.getByTestId('flow').append(el)
  fireEvent.keyDown(el, { key: 'Enter' })
  fireEvent.keyDown(el, { key: ' ' })
  expect(onSelect.mock.calls.map(([n]) => n.key)).toEqual(['ci:7', 'ci:7'])
  // Un bouton posé dans la brique (repli d'un cluster) garde ses propres touches.
  fireEvent.keyDown(inner, { key: 'Enter' })
  expect(onSelect).toHaveBeenCalledTimes(2)
  el.remove()
})

it('les arêtes longues d’une même colonne prennent des canaux distincts, qui tiennent entre deux colonnes', () => {
  const n = (key, tier) => ({ ...map.nodes[1], key, tier, kind: tier === 2 ? 'service' : 'ci' })
  const long = { nodes: [n('s', 2), n('a', 1), n('b', 0), n('c', 0), n('d', 0)], edges: [
    { source: 'b', target: 'c', relation: 'Héberge' }, { source: 'c', target: 'd', relation: 'Héberge' },
    { source: 'b', target: 's', relation: 'Supporte' }, { source: 'c', target: 's', relation: 'Supporte' }, { source: 'd', target: 's', relation: 'Supporte' }] }
  render(<CmdbFlow map={long} onOpen={() => {}} />)
  const offsets = flowProps.edges.filter(e => e.target === 's').map(e => e.pathOptions.offset)
  expect(new Set(offsets).size).toBe(3)
  expect(Math.max(...LANES)).toBeLessThan(40)
})

it('l’export dessine toute la carte, et non les seuls éléments visibles', () => {
  const exportRef = { current: null }
  render(<CmdbFlow map={map} onOpen={() => {}} exportRef={exportRef} />)
  const svg = exportRef.current()
  expect(svg).toContain('data-key="ci:7"')
  expect(svg).toContain('data-key="service:3"')
  expect(svg).toContain('marker-end')
})
