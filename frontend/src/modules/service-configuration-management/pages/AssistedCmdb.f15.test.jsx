import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

// Chantier F15, étape 4a (audit du contenu des pages, constats 22 à 24, 26) : la file d'abord,
// filtres par tâche (pastilles comptées), périmètre et CI ; tout sélectionner ; une décision par
// lot verrouille les boutons et montre sa progression ; la mesure de l'Admin en une ligne.
const proposal = (id, ciId, ref, title, task, field, extra = {}) => ({
  id, ciId, ciReference: ref, ciTitle: title, perimeterId: 7, task, field, before: 'avant', after: 'après',
  reasons: `Motif ${id}`, createdAt: '2026-11-24T09:00:00Z', stale: false, ...extra,
})
const queue = [
  proposal(1, 12, 'CI-2026-0012', 'srvpaie1', 'rename', 'title'),
  proposal(2, 12, 'CI-2026-0012', 'srvpaie1', 'normalize', 'operatingSystem'),
  proposal(3, 20, 'CI-2026-0020', 'srvmail', 'rename', 'title'),
  proposal(4, 21, 'CI-2026-0021', 'appli', 'reclassify', 'ciType', { stale: true }),
]
let role = 'Manager'
let perimeters = [{ id: 7, name: 'Siège', role: 'Manager' }]
let pending = []
const proposals = vi.fn(() => Promise.resolve(queue))
const apply = vi.fn(() => new Promise(resolve => pending.push(resolve)))
const metrics = vi.fn(() => Promise.resolve({ windows: [{ days: 30, tasks: [{ task: 'rename', decided: 8, accepted: 6 }, { task: 'normalize', decided: 2, accepted: 1 }] }] }))
vi.mock('../../../api', () => ({
  api: {
    assistedCmdb: {
      analyses: () => Promise.resolve([]),
      settings: () => Promise.resolve({ tasks: ['rename', 'normalize', 'reclassify'], maxItems: 500, stagingHelp: true }),
      proposals: p => proposals(p),
    },
    configurationItems: {
      get: id => Promise.resolve({ id, title: 'x', ciType: 'Serveur', status: 'En service', perimeterId: 7 }),
      applyProposal: (...a) => apply(...a),
      rejectProposal: () => Promise.resolve(),
    },
    admin: { assistedCmdbMetrics: () => metrics() },
  },
  getUser: () => ({ role }),
}))
vi.mock('../../../core/usePerimeters', () => ({ default: () => perimeters, perimeterName: () => '' }))

const { default: AssistedCmdb } = await import('./AssistedCmdb')
beforeEach(() => { role = 'Manager'; perimeters = [{ id: 7, name: 'Siège', role: 'Manager' }]; pending = [] })
afterEach(() => { cleanup(); vi.clearAllMocks() })
const page = () => render(<MemoryRouter><AssistedCmdb /></MemoryRouter>)
const chip = name => screen.getByRole('button', { name })

it('constats 22, 23 : la file vient d’abord, le lancement s’ouvre à la demande, l’historique est replié', async () => {
  const { container } = page()
  expect(await screen.findByRole('heading', { name: /Propositions à décider/ })).toBeTruthy()
  expect(screen.queryByRole('heading', { name: 'Lancer une analyse' })).toBeNull()
  const launch = screen.getByRole('button', { name: 'Lancer une analyse…' })
  expect(launch.getAttribute('aria-expanded')).toBe('false')
  fireEvent.click(launch)
  expect(await screen.findByRole('heading', { name: 'Lancer une analyse' })).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Fermer' }).getAttribute('aria-expanded')).toBe('true')
  expect(container.querySelector('details > summary').textContent).toBe('Analyses (0)')
  expect(container.querySelector('details').open).toBe(false)
})

it('constat 24 : pastilles comptées par tâche ; le filtre de CI recompte, le filtre de tâche ne garde que ses lignes', async () => {
  page()
  expect(await screen.findByRole('button', { name: 'Toutes 4' })).toBeTruthy()
  expect(chip('Renommer 2')).toBeTruthy()
  expect(chip('Normaliser 1')).toBeTruthy()
  expect(chip('Reclasser 1')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('CI'), { target: { value: 'paie' } })
  expect(chip('Toutes 2')).toBeTruthy()
  expect(chip('Renommer 1')).toBeTruthy()
  expect(screen.queryByRole('button', { name: /^Reclasser/ })).toBeNull()
  fireEvent.change(screen.getByLabelText('CI'), { target: { value: '' } })
  fireEvent.click(chip('Renommer 2'))
  expect(chip('Renommer 2').getAttribute('aria-pressed')).toBe('true')
  expect(screen.getByText('Motif 1')).toBeTruthy()
  expect(screen.getByText('Motif 3')).toBeTruthy()
  expect(screen.queryByText('Motif 2')).toBeNull()
  // Le filtre de tâche ne relit pas l'API.
  expect(proposals).toHaveBeenCalledTimes(1)
})

it('constat 24 : le filtre de périmètre paraît pour qui en gère plusieurs, et relit la file', async () => {
  perimeters = [{ id: 7, name: 'Siège', role: 'Manager' }, { id: 8, name: 'Usine', role: 'Manager' }]
  page()
  const select = await screen.findByLabelText('Périmètre')
  expect(proposals).toHaveBeenLastCalledWith({})
  fireEvent.change(select, { target: { value: '8' } })
  await waitFor(() => expect(proposals).toHaveBeenLastCalledWith({ perimeter: '8' }))
})

it('constats 24, 26 : tout sélectionner prend les propositions décidables de la liste filtrée, et se met en état mixte', async () => {
  page()
  const all = await screen.findByLabelText('Tout sélectionner (liste filtrée)')
  fireEvent.click(all)
  // Trois décidables : la proposition périmée ne se choisit pas.
  expect(screen.getByText('3 sélectionnées')).toBeTruthy()
  expect(screen.getByLabelText('Choisir CI-2026-0021 Type').checked).toBe(false)
  fireEvent.click(screen.getByLabelText('Choisir CI-2026-0020 Nom'))
  expect(screen.getByText('2 sélectionnées')).toBeTruthy()
  expect(all.indeterminate).toBe(true)
  expect(all.checked).toBe(false)
  fireEvent.click(all)
  expect(screen.getByText('3 sélectionnées')).toBeTruthy()
  fireEvent.click(all)
  expect(screen.queryByRole('region', { name: 'Décision par lot' })).toBeNull()
})

it('constat 26 : une décision par lot verrouille les boutons et montre sa progression, puis relit la file', async () => {
  page()
  fireEvent.click(await screen.findByLabelText('Choisir CI-2026-0012 Nom'))
  fireEvent.click(screen.getByLabelText('Choisir CI-2026-0020 Nom'))
  const bar = screen.getByRole('region', { name: 'Décision par lot' })
  fireEvent.click(within(bar).getByRole('button', { name: 'Appliquer la sélection' }))
  await waitFor(() => expect(within(bar).getByRole('status').textContent).toBe('Application… 0 / 2'))
  expect(within(bar).getByRole('button', { name: 'Appliquer la sélection' }).disabled).toBe(true)
  expect(screen.getAllByRole('button', { name: 'Rejeter' }).every(b => b.disabled)).toBe(true)
  expect(screen.getByLabelText('Tout sélectionner (liste filtrée)').disabled).toBe(true)
  await waitFor(() => expect(pending).toHaveLength(1))
  pending[0]({})
  await waitFor(() => expect(within(bar).getByRole('status').textContent).toBe('Application… 1 / 2'))
  await waitFor(() => expect(pending).toHaveLength(2))
  pending[1]({})
  await waitFor(() => expect(screen.queryByRole('region', { name: 'Décision par lot' })).toBeNull())
  expect(apply).toHaveBeenCalledTimes(2)
  expect(proposals).toHaveBeenCalledTimes(2)
})

it('CMA-10, constat 26 : l’Admin lit la part acceptée en une ligne ; un gestionnaire ne la demande pas', async () => {
  role = 'Admin'
  page()
  expect(await screen.findByText(/Sur 30 jours : 70 % acceptées/)).toBeTruthy()
  cleanup()
  metrics.mockClear()
  role = 'Manager'
  page()
  await screen.findByRole('heading', { name: /Propositions à décider/ })
  expect(metrics).not.toHaveBeenCalled()
  expect(screen.queryByText(/acceptées/)).toBeNull()
})
