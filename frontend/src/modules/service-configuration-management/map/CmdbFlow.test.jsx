import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'

// React Flow does not draw in jsdom: we keep its properties and what it contains.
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
    { key: 'service:3', kind: 'service', id: 3, tier: 2, reference: 'SVC-2026-0003', title: 'Paie', status: 'In service', hidden: false },
    { key: 'ci:7', kind: 'ci', id: 7, tier: 1, reference: 'CI-2026-0007', title: 'Portal', ciType: 'Application', status: 'In service', hidden: false },
  ],
  edges: [{ source: 'ci:7', target: 'service:3', relation: 'Supports' }],
}

// Design audit, A41: the map opens readable, not fitted to the window at any cost.
it('A41: the opening has a minimum scale; "Show all" fits to the window, "Readable view" goes back to it', () => {
  render(<CmdbFlow map={map} onOpen={() => {}} />)
  expect(OPENING.minZoom).toBeGreaterThanOrEqual(0.6)
  expect(flowProps.fitView).toBe(true)
  expect(flowProps.fitViewOptions).toEqual(OPENING)
  // The user can always zoom out below the opening scale.
  expect(flowProps.minZoom).toBeLessThan(OPENING.minZoom)
  fireEvent.click(screen.getByRole('button', { name: 'Show all' }))
  expect(fitView).toHaveBeenLastCalledWith({ duration: 300 })
  fireEvent.click(screen.getByRole('button', { name: 'Readable view' }))
  expect(fitView).toHaveBeenLastCalledWith({ ...OPENING, duration: 300 })
})

// Maintainer's request (2026-12-12): an expressive icon per type on each building block, rather than a mute rectangle.
it('each building block carries the icon of its type: service, server, network, storage… and "Other" failing that', async () => {
  const { CmdbNode } = await import('./CmdbFlow')
  const { ciIconFor, IconCiService, IconCiServer, IconCiNetwork, IconCiStorage, IconCiOther } = await import('../../../core/components/icons')
  expect(ciIconFor('service', undefined)).toBe(IconCiService)
  expect(ciIconFor('ci', 'Server')).toBe(IconCiServer)
  expect(ciIconFor('ci', 'Network')).toBe(IconCiNetwork)
  expect(ciIconFor('ci', 'Storage')).toBe(IconCiStorage)
  expect(ciIconFor('ci', 'Type inconnu')).toBe(IconCiOther)
  const { container } = render(<CmdbNode data={{ node: map.nodes[1] }} />)
  const icon = container.querySelector('.cmdb-icon svg')
  expect(icon).toBeTruthy()
  expect(icon.getAttribute('aria-hidden')).not.toBeNull()
  // The type stays written: the icon does not replace it.
  expect(container.querySelector('.cmdb-type').textContent).toBe('Application')
})
