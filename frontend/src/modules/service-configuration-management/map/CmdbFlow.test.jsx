import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'

// React Flow ne se dessine pas dans jsdom : on garde ses propriétés et ce qu'il contient.
const fitView = vi.fn()
let flowProps
vi.mock('@xyflow/react', () => ({
  ReactFlow: ({ children, ...props }) => { flowProps = props; return <div data-testid="flow">{children}</div> },
  ReactFlowProvider: ({ children }) => <>{children}</>,
  Background: () => null, Controls: () => null, MiniMap: () => null, Handle: () => null,
  Panel: ({ children }) => <div>{children}</div>,
  Position: { Top: 'top', Bottom: 'bottom', Right: 'right' }, MarkerType: { ArrowClosed: 'arrowclosed' },
  useReactFlow: () => ({ setCenter: vi.fn(), fitView }),
}))
vi.mock('@xyflow/react/dist/style.css', () => ({}))
vi.mock('./map.css', () => ({}))

const { default: CmdbFlow, OPENING } = await import('./CmdbFlow')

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
