import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

const page = vi.fn(() => Promise.resolve({
  items: [
    { id: 4, reference: 'PRB-2026-0004', title: 'Latence de l’ERP', status: 'Under analysis', priority: 'P2', category: 'Application',
      ownerDisplayName: 'Manager', actionsCount: 3, overdueActionsCount: 2 },
    { id: 5, reference: 'PRB-2026-0005', title: 'Sans action', status: 'New', priority: 'P4', category: '',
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
  at('/problems?' + new URLSearchParams({ status: 'Known error' }))
  await waitFor(() => expect(page).toHaveBeenCalledWith(expect.objectContaining({ status: 'Known error', page: 1, size: 25 })))
  expect(screen.getByRole('heading', { name: 'Known errors' })).toBeTruthy()
  expect(screen.getByLabelText('Status').value).toBe('Known error')
})

it('F15, constats 18 et 19 : le registre commun, lignes en liens, gestionnaire et actions en retard', async () => {
  at('/problems')
  const row = (await screen.findByRole('link', { name: 'Latence de l’ERP' })).closest('tr')
  expect(screen.getByRole('link', { name: 'PRB-2026-0004' }).getAttribute('href')).toBe('/problems/4')
  expect(within(row).getByText('Manager')).toBeTruthy()
  expect(within(row).getByText('of which 2 late')).toBeTruthy()
  // Recherche et statut libellés, « Dont je suis gestionnaire » comme les autres registres.
  expect(screen.getByLabelText('Search')).toBeTruthy()
  expect(screen.getByLabelText('That I manage')).toBeTruthy()
  const empty = screen.getByRole('link', { name: 'Sans action' }).closest('tr')
  expect(within(empty).queryByText(/late/)).toBeNull()
})
