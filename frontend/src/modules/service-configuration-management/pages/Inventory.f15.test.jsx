import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// F15, findings 30 and 31 (2026-11-30 audit) and the RTO / RPO column: incomplete governance
// written, the tiles that filter, the RTO / RPO value in one piece.
const data = {
  summary: { applications: 2, governed: 1, hardware: 2, missingSerial: 0, supportPassed: 1, supportNear: 0, warrantyExpired: 1 },
  applications: [
    { id: 1, reference: 'CI-2026-0001', title: 'Paie', appCode: 'PAIE', status: 'In service', environment: 'Production', governed: true,
      criticality: 'High', rtoHours: 4, rpoHours: 1 },
    { id: 2, reference: 'CI-2026-0002', title: 'Intranet', appCode: null, status: 'In service', environment: 'Production', governed: false,
      criticality: null, rtoHours: null, rpoHours: null },
  ],
  hardware: [
    { id: 3, reference: 'CI-2026-0003', title: 'srv-ancien', ciType: 'Server', status: 'In service', supportState: 'End of support passed',
      warranty: 'Expired', supportSource: 'CI record' },
    { id: 4, reference: 'CI-2026-0004', title: 'srv-neuf', ciType: 'Server', status: 'In service', supportState: 'Supported',
      warranty: 'Under warranty', supportSource: 'CI record' },
  ],
}
vi.mock('../../../api', () => ({ api: { configurationItems: { inventory: () => Promise.resolve(data) } } }))
const { default: Inventory } = await import('./Inventory')
afterEach(cleanup)
const page = () => render(<MemoryRouter initialEntries={['/configuration/inventory']}>
  <Routes><Route path="/configuration/inventory" element={<Inventory />} /></Routes></MemoryRouter>)

it('finding 30: incomplete governance is written in the row; RTO / RPO does not break', async () => {
  page()
  const row = (await screen.findByText('Intranet')).closest('tr')
  expect(within(row).getByText('Incomplete governance')).toBeTruthy()
  const paie = screen.getByText('Paie').closest('tr')
  expect(within(paie).queryByText('Incomplete governance')).toBeNull()
  expect(within(paie).getByText('4 h / 1 h').className).toContain('nowrap')
})

it('finding 31: a tile filters the list it counts, and is undone on the second click', async () => {
  page()
  const tile = await screen.findByRole('button', { name: /End of support passed/ })
  expect(tile.getAttribute('aria-pressed')).toBe('false')
  fireEvent.click(tile)
  expect(screen.getByRole('tab', { name: 'Hardware assets' }).getAttribute('aria-selected')).toBe('true')
  expect(screen.getByText('srv-ancien')).toBeTruthy()
  expect(screen.queryByText('srv-neuf')).toBeNull()
  expect(screen.getByRole('button', { name: /End of support passed/ }).getAttribute('aria-pressed')).toBe('true')
  fireEvent.click(screen.getByRole('button', { name: /End of support passed/ }))
  expect(screen.getByText('srv-neuf')).toBeTruthy()
  // "Applications" opens those to complete.
  fireEvent.click(screen.getByRole('button', { name: /^Applications/ }))
  expect(screen.getByText('Intranet')).toBeTruthy()
  expect(screen.queryByText('Paie')).toBeNull()
})

// Design audit, A40: no tile pressed on opening; "Not specified" is not a badge.
it('A40: on opening no tile is pressed, and a tile without a filter never becomes so', async () => {
  page()
  await screen.findByText('Intranet')
  for (const tile of screen.getAllByRole('button', { pressed: false })) expect(tile.getAttribute('aria-pressed')).toBe('false')
  expect(screen.queryByRole('button', { pressed: true })).toBeNull()
  fireEvent.click(screen.getByRole('button', { name: /^Hardware assets/ }))
  expect(screen.getByRole('tab', { name: 'Hardware assets' }).getAttribute('aria-selected')).toBe('true')
  expect(screen.getByRole('button', { name: /^Hardware assets/ }).getAttribute('aria-pressed')).toBe('false')
})

it('A40: a warranty or a support not filled in is written in grey, without a badge', async () => {
  data.hardware.push({ id: 5, reference: 'CI-2026-0005', title: 'sw-etage', ciType: 'Network', status: 'In service',
    supportState: 'Not specified', warranty: 'Not specified', supportSource: 'CI record' })
  try {
    page()
    fireEvent.click(await screen.findByRole('tab', { name: 'Hardware assets' }))
    const row = (await screen.findByText('sw-etage')).closest('tr')
    const marks = within(row).getAllByText('Not specified')
    expect(marks).toHaveLength(2)
    for (const m of marks) expect(m.className).not.toContain('badge')
    // A state that requires an action keeps its badge.
    expect(within(screen.getByText('srv-ancien').closest('tr')).getByText('Expired').className).toContain('badge')
  } finally { data.hardware.pop() }
})
