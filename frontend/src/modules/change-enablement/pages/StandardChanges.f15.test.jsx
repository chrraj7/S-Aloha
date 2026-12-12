import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// F15, constats 36 et 37 (audit du 2026-11-30) : un modèle proposé crée son changement Standard ;
// un modèle suspendu est signalé en tête de page.
let role = 'User'
let models = [
  { id: 2, name: 'Redémarrage serveur', description: '', risk: 'Faible', active: true },
  { id: 3, name: 'Correctifs mensuels', description: '', risk: 'Faible', active: true,
    suspendedAt: '2026-10-23T08:00:00Z', suspendedByChangeId: 12, suspendedByChange: 'CHG-2026-0012' },
  { id: 4, name: 'Ancien modèle', description: '', risk: 'Faible', active: false },
]
const page = vi.fn(() => Promise.resolve({ items: [], total: 0 }))
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'agent', role }),
  api: {
    standardChanges: { list: () => Promise.resolve(models), create: vi.fn(), update: vi.fn(), review: vi.fn() },
    changes: { page: (...a) => page(...a), create: vi.fn() },
    services: { list: () => Promise.resolve([]) },
    perimeters: { mine: () => Promise.resolve([]) },
  },
}))
vi.mock('../../../core/usePerimeters', () => ({ default: () => [], perimeterName: () => '' }))
const { default: StandardChanges } = await import('./StandardChanges')
const { default: Changes } = await import('./Changes')
afterEach(() => { cleanup(); role = 'User'; page.mockClear() })

it('constat 36 : chaque modèle proposé crée son changement Standard, pas un modèle suspendu ni désactivé', async () => {
  render(<MemoryRouter><StandardChanges /></MemoryRouter>)
  const link = await screen.findByRole('link', { name: 'Créer un changement depuis « Redémarrage serveur »' })
  expect(link.getAttribute('href')).toBe('/changes?nouveau=1&changeType=Standard&standardModelId=2')
  expect(screen.getAllByRole('link', { name: /^Créer un changement/ })).toHaveLength(1)
})

it('constat 37 : un modèle suspendu est signalé en tête de page, avec sa revue pour un gestionnaire', async () => {
  render(<MemoryRouter><StandardChanges /></MemoryRouter>)
  const notice = (await screen.findByText(/Un modèle est suspendu/)).closest('.notice')
  expect(notice.textContent).toContain('« Correctifs mensuels »')
  expect(within(notice).queryByRole('button')).toBeNull()
  cleanup()
  role = 'Manager'
  render(<MemoryRouter><StandardChanges /></MemoryRouter>)
  const managed = (await screen.findByText(/Un modèle est suspendu/)).closest('.notice')
  expect(within(managed).getByRole('button', { name: 'Revoir « Correctifs mensuels »' })).toBeTruthy()
})

it('constat 36 : la déclaration s’ouvre en Standard, le modèle choisi', async () => {
  render(<MemoryRouter initialEntries={['/changes?nouveau=1&changeType=Standard&standardModelId=2']}>
    <Routes><Route path="/changes" element={<Changes />} /></Routes></MemoryRouter>)
  await waitFor(() => expect(screen.getByLabelText(/^Type/).value).toBe('Standard'))
  expect(screen.getByLabelText(/^Modèle standard/).value).toBe('2')
  // Les champs préremplis ne filtrent pas le registre.
  expect(page).toHaveBeenCalledWith(expect.not.objectContaining({ changeType: 'Standard' }))
})

// Audit de design, A16 : sans modèle, un état vide explique et propose au gestionnaire le premier modèle.
it('A16 : sans modèle, l’état vide porte le seul « + Nouveau modèle » (gestionnaire), aucun bouton sinon', async () => {
  const before = models
  models = []
  try {
    render(<MemoryRouter><StandardChanges /></MemoryRouter>)
    expect(await screen.findByRole('heading', { name: 'Aucun modèle de changement standard' })).toBeTruthy()
    expect(screen.queryByRole('button', { name: '+ Nouveau modèle' })).toBeNull()
    expect(screen.queryByRole('table')).toBeNull()
    cleanup()
    role = 'Manager'
    render(<MemoryRouter><StandardChanges /></MemoryRouter>)
    await screen.findByRole('heading', { name: 'Aucun modèle de changement standard' })
    const create = screen.getAllByRole('button', { name: '+ Nouveau modèle' })
    expect(create).toHaveLength(1)
    expect(create[0].closest('.empty-state')).toBeTruthy()
  } finally { models = before }
})
