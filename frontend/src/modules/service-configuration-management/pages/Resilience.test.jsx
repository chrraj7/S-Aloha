import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Resilience from './Resilience'

vi.mock('../../../api', () => ({
  api: {
    configurationItems: {
      critical: () => Promise.resolve([{ id: 4, reference: 'CI-2026-0004', title: 'pg-prod', ciType: 'Database', services: 2,
        highestCriticality: 'High', shortestRtoHours: 4, touches: ['SVC-2026-0001 Sinistres'], complete: false, missing: ['rebuild duration', 'procedure', 'restoration test successful within the last 12 months'] }]),
      restorationDue: () => Promise.resolve([{ id: 5, reference: 'CI-2026-0005', title: 'vm', lastSuccess: null }]),
    },
    services: {
      continuity: () => Promise.resolve([{ id: 1, reference: 'SVC-2026-0001', title: 'Sinistres', criticality: 'High', rtoHours: 4, rpoHours: 1,
        estimatedHours: 6, components: 3, missingDurations: 0, cycle: false, exceedsRto: true,
        issues: [{ kind: 'reconstruction', key: null, message: 'Estimated duration de reconstruction de 6 h, au-delà du RTO cible du service (4 h).' }] }]),
    },
  },
}))
afterEach(cleanup)

it('CAR-13, CAR-14, CAR-17 : composants critiques, tests à refaire, continuité des services', async () => {
  render(<MemoryRouter initialEntries={['/configuration/resilience']}><Resilience /></MemoryRouter>)
  const critical = await screen.findByRole('table', { name: 'Critical components' })
  // Ce qui manque, en mots courts : l'API le dit en anglais (« rebuild duration », « procedure », « restoration test … »).
  const missing = [...within(critical).getAllByRole('row')[1].querySelectorAll('.missing-item')].map(b => b.firstChild.textContent)
  expect(missing).toEqual(['Duration', 'Procedure', 'Test'])
  fireEvent.click(screen.getByRole('tab', { name: 'Restoration tests to redo' }))
  expect(within(await screen.findByRole('table', { name: 'Restoration tests to redo' })).getByText('Never tested')).toBeTruthy()
  fireEvent.click(screen.getByRole('tab', { name: 'Service continuity' }))
  const services = await screen.findByRole('table', { name: 'Service continuity' })
  expect(within(services).getByText(/au-delà du RTO cible du service \(4 h\)/)).toBeTruthy()
})
