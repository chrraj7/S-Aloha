import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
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
// #959 : l'API filtre (`only`) et pagine la liste demandée (`list`, `page`) ; le simulacre fait de même.
const inventory = vi.fn(({ list, only, page } = {}) => {
  const apps = data.applications.filter(a => !only || (only === 'ungoverned' ? !a.governed : a.criticality === only))
  const hardware = data.hardware.filter(h => !only || h.supportState === only || h.warranty === only)
  if (!page) return Promise.resolve({ ...data, applications: apps, hardware, total: 0 })
  return Promise.resolve({ summary: data.summary, applications: list === 'applications' ? apps : null,
    hardware: list === 'hardware' ? hardware : null, total: (list === 'applications' ? apps : hardware).length })
})
const downloadCsv = vi.fn()
vi.mock('../../../api', () => ({ api: { configurationItems: { inventory: (...a) => inventory(...a) } } }))
vi.mock('../../../core/pages/reporting/exportCsv', () => ({ downloadCsv: (...a) => downloadCsv(...a), day: d => d ?? '' }))
const { default: Inventory } = await import('./Inventory')
afterEach(() => { cleanup(); inventory.mockClear(); downloadCsv.mockClear() })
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
  // #959 : le filtre passe par l'API, la liste arrive à la réponse.
  expect(await screen.findByText('srv-ancien')).toBeTruthy()
  await waitFor(() => expect(screen.queryByText('srv-neuf')).toBeNull())
  expect(screen.getByRole('button', { name: /Fin de support dépassée/ }).getAttribute('aria-pressed')).toBe('true')
  fireEvent.click(screen.getByRole('button', { name: /Fin de support dépassée/ }))
  expect(await screen.findByText('srv-neuf')).toBeTruthy()
  // « Applications » ouvre celles à compléter.
  fireEvent.click(screen.getByRole('button', { name: /^Applications/ }))
  expect(await screen.findByText('Intranet')).toBeTruthy()
  await waitFor(() => expect(screen.queryByText('Paie')).toBeNull())
})

// Audit de design, A40 : aucune tuile enfoncée à l'ouverture ; « Non renseigné » n'est pas un badge.
it('A40 : à l’ouverture aucune tuile n’est enfoncée, et une tuile sans filtre ne le devient jamais', async () => {
  page()
  await screen.findByText('Intranet')
  for (const tile of screen.getAllByRole('button', { pressed: false })) expect(tile.getAttribute('aria-pressed')).toBe('false')
  expect(screen.queryByRole('button', { pressed: true })).toBeNull()
  fireEvent.click(screen.getByRole('button', { name: /^Actifs matériels/ }))
  expect(screen.getByRole('tab', { name: 'Actifs matériels' }).getAttribute('aria-selected')).toBe('true')
  expect(screen.getByRole('button', { name: /^Actifs matériels/ }).getAttribute('aria-pressed')).toBe('false')
})

it('A40 : une garantie ou un support non renseigné s’écrit en gris, sans badge', async () => {
  data.hardware.push({ id: 5, reference: 'CI-2026-0005', title: 'sw-etage', ciType: 'Réseau', status: 'En service',
    supportState: 'Non renseigné', warranty: 'Non renseigné', supportSource: 'Fiche du CI' })
  try {
    page()
    fireEvent.click(await screen.findByRole('tab', { name: 'Actifs matériels' }))
    const row = (await screen.findByText('sw-etage')).closest('tr')
    const marks = within(row).getAllByText('Non renseigné')
    expect(marks).toHaveLength(2)
    for (const m of marks) expect(m.className).not.toContain('badge')
    // Un état qui demande une action garde son badge.
    expect(within(screen.getByText('srv-ancien').closest('tr')).getByText('Expirée').className).toContain('badge')
  } finally { data.hardware.pop() }
})

it('#959 : la liste se lit par pages filtrées côté API ; l’export reçoit la liste entière, sans page', async () => {
  page()
  await screen.findByText('Intranet')
  expect(inventory).toHaveBeenLastCalledWith({ retired: false, list: 'applications', q: '', only: '', page: 1, size: 50 })
  fireEvent.click(screen.getByRole('tab', { name: 'Actifs matériels' }))
  await waitFor(() => expect(inventory).toHaveBeenLastCalledWith({ retired: false, list: 'hardware', q: '', only: '', page: 1, size: 50 }))
  fireEvent.change(screen.getByLabelText('Rechercher dans l’inventaire'), { target: { value: ' srv ' } })
  await waitFor(() => expect(inventory).toHaveBeenLastCalledWith({ retired: false, list: 'hardware', q: 'srv', only: '', page: 1, size: 50 }))
  fireEvent.click(screen.getByRole('button', { name: 'Exporter (CSV / Excel)' }))
  await waitFor(() => expect(downloadCsv).toHaveBeenCalled())
  expect(inventory).toHaveBeenLastCalledWith({ retired: false, list: 'hardware', q: 'srv', only: '' })
  const [[, sheets]] = downloadCsv.mock.calls
  expect(sheets[0].rows.map(r => r[1])).toEqual(['srv-ancien', 'srv-neuf'])
})
