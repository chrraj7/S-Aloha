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
      // Dans l'ordre de l'API : ceux qui ont un écart d'abord, puis par titre.
      continuity: () => Promise.resolve([
        { id: 1, reference: 'SVC-2026-0001', title: 'Sinistres', criticality: 'Élevée', rtoHours: 4, rpoHours: 1,
          estimatedHours: 6, components: 3, missingDurations: 0, cycle: false, exceedsRto: true,
          issues: [{ kind: 'reconstruction', key: null, message: 'Durée estimée de reconstruction de 6 h, au-delà du RTO cible du service (4 h).' }] },
        { id: 2, reference: 'SVC-2026-0002', title: 'Intranet', criticality: 'Faible', rtoHours: 48, rpoHours: 24,
          estimatedHours: 2, components: 1, missingDurations: 0, cycle: false, exceedsRto: false, issues: [] },
        { id: 3, reference: 'SVC-2026-0003', title: 'Paie', criticality: 'Élevée', rtoHours: 2, rpoHours: 1,
          estimatedHours: null, components: 2, missingDurations: 1, cycle: false, exceedsRto: false, issues: [] },
      ]),
      reconstruction: id => Promise.resolve({ count: 1, cycle: [], estimatedHours: id === 3 ? null : 6, rtoHours: 4, exceedsRto: id === 1,
        missingDurations: [], waves: [{ number: 1, items: [{ key: 'ci-' + id, id: 10 + id, reference: 'CI-2026-00' + (10 + id), title: 'vm-' + id,
          ciType: 'Serveur', rebuildHours: 6, earliestFinish: 6, critical: true, procedure: null, recoverySite: null }] }] }),
      reconstructionCsv: () => Promise.resolve(),
    },
  },
}))
afterEach(cleanup)

// #948 (décision du mainteneur du 2026-12-30, option A) : la page tient ce que le menu annonce.
it('#948 : la page s’appelle « Ordre de reconstruction » et ouvre sur les services à remonter en premier, avec leurs vagues', async () => {
  render(<MemoryRouter initialEntries={['/configuration/resilience']}><Resilience /></MemoryRouter>)
  expect(screen.getByRole('heading', { level: 1 }).textContent).toBe('Ordre de reconstruction')
  const order = await screen.findByRole('table', { name: 'Ordre de reconstruction des services' })
  // Criticité la plus haute, puis RTO cible le plus court : Paie (Élevée, 2 h), Sinistres (Élevée, 4 h), Intranet (Faible).
  const rows = within(order).getAllByRole('row').slice(1).map(r => r.textContent)
  expect(rows.map(r => r.match(/SVC-2026-000\d/)[0])).toEqual(['SVC-2026-0003', 'SVC-2026-0001', 'SVC-2026-0002'])
  expect(rows[0]).toContain('Incomplète')
  expect(rows[1]).toContain('Au-delà du RTO')
  // Le premier service est ouvert : ses vagues, sa durée face au RTO.
  const waves = await screen.findByRole('table', { name: 'Vagues de reconstruction' })
  expect(within(waves).getByText('vm-3', { exact: false })).toBeTruthy()
  fireEvent.click(within(order).getByRole('button', { name: /Sinistres/ }))
  expect(await screen.findByText('vm-1', { exact: false })).toBeTruthy()
  expect(screen.getByText('La durée estimée dépasse le RTO cible du service.')).toBeTruthy()
  expect(within(order).getByRole('button', { name: /Sinistres/ }).getAttribute('aria-pressed')).toBe('true')
})

it('CAR-13, CAR-14, CAR-17 : composants critiques, tests à refaire, continuité des services', async () => {
  render(<MemoryRouter initialEntries={['/configuration/resilience']}><Resilience /></MemoryRouter>)
  fireEvent.click(screen.getByRole('tab', { name: 'Composants critiques' }))
  const critical = await screen.findByRole('table', { name: 'Composants critiques' })
  expect(within(critical).getAllByRole('row')[1].textContent).toContain('Il manque : Procédure')
  fireEvent.click(screen.getByRole('tab', { name: 'Tests de restauration à refaire' }))
  expect(within(await screen.findByRole('table', { name: 'Tests de restauration à refaire' })).getByText('Jamais testé')).toBeTruthy()
  fireEvent.click(screen.getByRole('tab', { name: 'Continuité des services' }))
  const services = await screen.findByRole('table', { name: 'Continuité des services' })
  expect(within(services).getByText(/au-delà du RTO cible du service \(4 h\)/)).toBeTruthy()
})
