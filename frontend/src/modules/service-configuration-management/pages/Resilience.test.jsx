import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Resilience from './Resilience'

vi.mock('../../../api', () => ({
  api: {
    configurationItems: {
      critical: () => Promise.resolve([{ id: 4, reference: 'CI-2026-0004', title: 'pg-prod', ciType: 'Base de données', services: 2,
        highestCriticality: 'Élevée', shortestRtoHours: 4, touches: ['SVC-2026-0001 Sinistres'], complete: false, missing: ['procédure'] }]),
      restorationDue: () => Promise.resolve([{ id: 5, reference: 'CI-2026-0005', title: 'vm', lastSuccess: null }]),
    },
    services: {
      continuity: () => Promise.resolve([{ id: 1, reference: 'SVC-2026-0001', title: 'Sinistres', criticality: 'Élevée', rtoHours: 4, rpoHours: 1,
        estimatedHours: 6, components: 3, missingDurations: 0, cycle: false, exceedsRto: true,
        issues: [{ kind: 'reconstruction', key: null, message: 'Durée estimée de reconstruction de 6 h, au-delà du RTO cible du service (4 h).' }] }]),
    },
  },
}))
afterEach(cleanup)

it('CAR-13, CAR-14, CAR-17 : composants critiques, tests à refaire, continuité des services', async () => {
  render(<MemoryRouter initialEntries={['/configuration/resilience']}><Resilience /></MemoryRouter>)
  const critical = await screen.findByRole('table', { name: 'Composants critiques' })
  expect(within(critical).getAllByRole('row')[1].textContent).toContain('Il manque : Procédure')
  fireEvent.click(screen.getByRole('tab', { name: 'Tests de restauration à refaire' }))
  expect(within(await screen.findByRole('table', { name: 'Tests de restauration à refaire' })).getByText('Jamais testé')).toBeTruthy()
  fireEvent.click(screen.getByRole('tab', { name: 'Continuité des services' }))
  const services = await screen.findByRole('table', { name: 'Continuité des services' })
  expect(within(services).getByText(/au-delà du RTO cible du service \(4 h\)/)).toBeTruthy()
})
