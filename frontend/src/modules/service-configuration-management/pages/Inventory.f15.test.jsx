import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// F15, constats 30 et 31 (audit du 2026-11-30) et la colonne RTO / RPO : la gouvernance incomplète
// écrite, les tuiles qui filtrent, la valeur RTO / RPO d'un seul tenant.
const data = {
  summary: { applications: 2, governed: 1, hardware: 2, missingSerial: 0, supportPassed: 1, supportNear: 0, warrantyExpired: 1 },
  applications: [
    { id: 1, reference: 'CI-2026-0001', title: 'Paie', appCode: 'PAIE', status: 'En service', environment: 'Production', governed: true,
      criticality: 'Élevée', rtoHours: 4, rpoHours: 1 },
    { id: 2, reference: 'CI-2026-0002', title: 'Intranet', appCode: null, status: 'En service', environment: 'Production', governed: false,
      criticality: null, rtoHours: null, rpoHours: null },
  ],
  hardware: [
    { id: 3, reference: 'CI-2026-0003', title: 'srv-ancien', ciType: 'Serveur', status: 'En service', supportState: 'Fin de support dépassée',
      warranty: 'Expirée', supportSource: 'Fiche du CI' },
    { id: 4, reference: 'CI-2026-0004', title: 'srv-neuf', ciType: 'Serveur', status: 'En service', supportState: 'Supporté',
      warranty: 'Sous garantie', supportSource: 'Fiche du CI' },
  ],
}
vi.mock('../../../api', () => ({ api: { configurationItems: { inventory: () => Promise.resolve(data) } } }))
const { default: Inventory } = await import('./Inventory')
afterEach(cleanup)
const page = () => render(<MemoryRouter initialEntries={['/configuration/inventory']}>
  <Routes><Route path="/configuration/inventory" element={<Inventory />} /></Routes></MemoryRouter>)

it('constat 30 : la gouvernance incomplète est écrite dans la ligne ; RTO / RPO ne se coupe pas', async () => {
  page()
  const row = (await screen.findByText('Intranet')).closest('tr')
  expect(within(row).getByText('Gouvernance incomplète')).toBeTruthy()
  const paie = screen.getByText('Paie').closest('tr')
  expect(within(paie).queryByText('Gouvernance incomplète')).toBeNull()
  expect(within(paie).getByText('4 h / 1 h').className).toContain('nowrap')
})

it('constat 31 : une tuile filtre la liste qu’elle compte, et se défait au second clic', async () => {
  page()
  const tile = await screen.findByRole('button', { name: /Fin de support dépassée/ })
  expect(tile.getAttribute('aria-pressed')).toBe('false')
  fireEvent.click(tile)
  expect(screen.getByRole('tab', { name: 'Actifs matériels' }).getAttribute('aria-selected')).toBe('true')
  expect(screen.getByText('srv-ancien')).toBeTruthy()
  expect(screen.queryByText('srv-neuf')).toBeNull()
  expect(screen.getByRole('button', { name: /Fin de support dépassée/ }).getAttribute('aria-pressed')).toBe('true')
  fireEvent.click(screen.getByRole('button', { name: /Fin de support dépassée/ }))
  expect(screen.getByText('srv-neuf')).toBeTruthy()
  // « Applications » ouvre celles à compléter.
  fireEvent.click(screen.getByRole('button', { name: /^Applications/ }))
  expect(screen.getByText('Intranet')).toBeTruthy()
  expect(screen.queryByText('Paie')).toBeNull()
})
