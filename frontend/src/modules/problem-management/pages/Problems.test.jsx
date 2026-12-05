import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

const page = vi.fn(() => Promise.resolve({
  items: [
    { id: 4, reference: 'PRB-2026-0004', title: 'Latence de l’ERP', status: 'En analyse', priority: 'P2', category: 'Application',
      ownerDisplayName: 'Gestionnaire', actionsCount: 3, overdueActionsCount: 2 },
    { id: 5, reference: 'PRB-2026-0005', title: 'Sans action', status: 'Nouveau', priority: 'P4', category: '',
      ownerDisplayName: null, actionsCount: 0, overdueActionsCount: 0 },
  ], total: 2,
}))
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'gest', role: 'Manager' }),
  api: {
    problems: { page: (...a) => page(...a) },
    services: { list: () => Promise.resolve([]) },
    categories: { list: () => Promise.resolve([]) },
    perimeters: { mine: () => Promise.resolve([]) },
  },
}))
vi.mock('../../../core/usePerimeters', () => ({ default: () => [], perimeterName: () => '' }))
const { default: Problems } = await import('./Problems')

afterEach(() => { cleanup(); page.mockClear() })
const at = url => render(<MemoryRouter initialEntries={[url]}><Routes><Route path="/problems" element={<Problems />} /></Routes></MemoryRouter>)

// L'entrée « Erreurs connues » de la navigation est ce registre filtré par l'adresse.
it('lit le filtre de statut dans l’adresse', async () => {
  at('/problems?' + new URLSearchParams({ status: 'Erreur connue' }))
  await waitFor(() => expect(page).toHaveBeenCalledWith(expect.objectContaining({ status: 'Erreur connue', page: 1, size: 25 })))
  expect(screen.getByRole('heading', { name: 'Erreurs connues' })).toBeTruthy()
  expect(screen.getByLabelText('Statut').value).toBe('Erreur connue')
})

it('F15, constats 18 et 19 : le registre commun, lignes en liens, gestionnaire et actions en retard', async () => {
  at('/problems')
  const row = (await screen.findByRole('link', { name: 'Latence de l’ERP' })).closest('tr')
  expect(screen.getByRole('link', { name: 'PRB-2026-0004' }).getAttribute('href')).toBe('/problems/4')
  expect(within(row).getByText('Gestionnaire')).toBeTruthy()
  expect(within(row).getByText('dont 2 en retard')).toBeTruthy()
  // Recherche et statut libellés, « Dont je suis gestionnaire » comme les autres registres.
  expect(screen.getByLabelText('Rechercher')).toBeTruthy()
  expect(screen.getByLabelText('Dont je suis gestionnaire')).toBeTruthy()
  const empty = screen.getByRole('link', { name: 'Sans action' }).closest('tr')
  expect(within(empty).queryByText(/en retard/)).toBeNull()
})
