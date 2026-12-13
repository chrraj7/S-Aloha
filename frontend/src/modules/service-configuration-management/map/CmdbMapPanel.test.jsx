import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import CmdbMapPanel from './CmdbMapPanel'

// The React Flow map does not draw in jsdom: it is replaced by a list of its nodes.
vi.mock('./CmdbFlow', () => ({
  default: ({ map, found }) => <ul aria-label="CMDB map">{map.nodes.map(n =>
    <li key={n.key} data-found={n.key === found ? 'oui' : 'non'}>{n.hidden ? n.title : n.reference}</li>)}</ul>,
}))
afterEach(() => { cleanup(); vi.clearAllMocks() })

const map = {
  nodes: [
    { key: 'service:3', kind: 'service', id: 3, tier: 2, reference: 'SVC-2026-0003', title: 'Management des sinistres', status: 'In service', hidden: false, distance: 0 },
    { key: 'ci:7', kind: 'ci', id: 7, tier: 1, reference: 'CI-2026-0007', title: 'Portail sinistre', ciType: 'Application', status: 'In service', hidden: false, distance: 1 },
    { key: 'hidden:1', kind: 'ci', id: 0, tier: 0, reference: '', title: 'CI in another perimeter', ciType: 'Server', status: 'In service', hidden: true, distance: 2 },
  ],
  edges: [
    { source: 'ci:7', target: 'service:3', relation: 'Supports' },
    { source: 'hidden:1', target: 'ci:7', relation: 'Hosts' },
  ],
  truncated: true, omitted: 4, tooMany: false, count: 3,
}
const show = (m = map) => render(<MemoryRouter><CmdbMapPanel reloadKey={1} csvName="carte.csv" load={() => Promise.resolve(m)} /></MemoryRouter>)

it('CAR-05, CAR-10: draws the map, says it is truncated, and finds an item', async () => {
  show()
  const carte = await screen.findByRole('list', { name: 'CMDB map' })
  expect(within(carte).getAllByRole('listitem')).toHaveLength(3)
  expect(screen.getByText(/Map truncated to the 500 closest items: 4/)).toBeTruthy()
  expect(screen.getByText('Tier 2: 1 · Tier 1: 1 · Tier 0: 1')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Search for an item on the map'), { target: { value: 'portail' } })
  fireEvent.click(screen.getByRole('button', { name: 'Search' }))
  expect(within(carte).getByText('CI-2026-0007').getAttribute('data-found')).toBe('oui')
})

it('CAR-08, CAR-11: the table view does not describe a CI from another perimeter', async () => {
  show()
  fireEvent.click(await screen.findByRole('button', { name: 'Table' }))
  const table = screen.getByRole('table', { name: 'Map as a table' })
  const rows = within(table).getAllByRole('row').slice(1).map(r => r.textContent)
  expect(rows[0]).toContain('Tier 1 — Applications and data')
  expect(rows[0]).toContain('Supports')
  expect(rows[1]).toContain('CI in another perimeter')
  expect(within(table).queryByRole('link', { name: /autre périmètre/ })).toBeNull()
  // Shared table: column headers, and in a phone's card the tier first, the item as the title.
  expect(within(table).getAllByRole('columnheader').map(h => [h.textContent, h.getAttribute('scope')])).toEqual(
    [['Tier', 'col'], ['Item', 'col'], ['Relation', 'col'], ['Linked item', 'col'], ['Distance', 'col']])
  const first = within(table).getAllByRole('row')[1]
  expect([...first.children].map(c => c.dataset.cell ?? c.dataset.label)).toEqual(['status', 'title', 'Relation', 'Linked item', 'Distance'])
})

it('CAR-07: beyond 500 items, asks for a filter instead of drawing', async () => {
  show({ nodes: [], edges: [], truncated: false, omitted: 0, tooMany: true, count: 812 })
  expect(await screen.findByText(/The map has 812 items/)).toBeTruthy()
  expect(screen.queryByRole('list', { name: 'CMDB map' })).toBeNull()
})

it('CAR-12: simulates the failure of an item without changing anything, and says what it affects', async () => {
  show()
  fireEvent.change(await screen.findByLabelText('Simulate the failure of an item'), { target: { value: 'ci:7' } })
  const notice = screen.getByText(/Si/, { selector: 'div.notice' })
  expect(notice.textContent).toContain('Si CI-2026-0007 Portail sinistre fails: 1 item affected, of which the service Management des sinistres.')
  expect(notice.textContent).toContain('nothing is changed or notified')
  fireEvent.click(screen.getByRole('button', { name: 'Stop the simulation' }))
  expect(screen.queryByText(/Simulation seulement/)).toBeNull()
})

it('CAR-13: shows the continuity gaps of the service', async () => {
  show({ ...map, truncated: false, coherence: [{ kind: 'rto', key: 'ci:7', message: 'CI-2026-0007 Portail sinistre: RTO de 8 h, au-delà du RTO cible du service (4 h).' }] })
  expect(await screen.findByText('Service continuity: 1 gap')).toBeTruthy()
  expect(screen.getByText(/RTO de 8 h, au-delà du RTO cible/)).toBeTruthy()
})

// Design audit, A41: on a phone the map is unreadable; the table view opens first.
it('A41: at 640 px and below, the table view opens by default, the map stays one click away', async () => {
  const before = window.matchMedia
  window.matchMedia = q => ({ matches: q === '(max-width: 640px)', media: q, addEventListener() {}, removeEventListener() {}, addListener() {}, removeListener() {} })
  try {
    show()
    expect(await screen.findByRole('table', { name: 'Map as a table' })).toBeTruthy()
    expect(screen.getByRole('button', { name: 'Table' }).getAttribute('aria-pressed')).toBe('true')
    expect(screen.queryByRole('list', { name: 'CMDB map' })).toBeNull()
    fireEvent.click(screen.getByRole('button', { name: 'Map' }))
    expect(await screen.findByRole('list', { name: 'CMDB map' })).toBeTruthy()
  } finally { window.matchMedia = before }
})
