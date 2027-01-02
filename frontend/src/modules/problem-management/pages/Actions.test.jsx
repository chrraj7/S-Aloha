import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

const rows = [
  { id: 12, title: 'Remplacer le disque', status: 'En cours', dueDate: '2020-01-10T00:00:00Z', raci: [],
    problem: { id: 4, reference: 'PRB-2026-0004', title: 'Latence de l’ERP' } },
  { id: 13, title: 'Documenter', status: 'Terminée', dueDate: '2020-01-10T00:00:00Z', raci: [],
    problem: { id: 4, reference: 'PRB-2026-0004', title: 'Latence de l’ERP' } },
]
let total = 2
const page = vi.fn(() => Promise.resolve({ items: rows, total }))
vi.mock('../../../api', () => ({ getUser: () => ({ username: 'gest' }), api: { actions: { page: (...a) => page(...a) } } }))
const { default: Actions } = await import('./Actions')
afterEach(() => { cleanup(); page.mockClear(); total = 2 })

it('F15, constats 20 et 21 : chaque action mène à sa fiche, le retard est écrit, le filtre libellé', async () => {
  render(<MemoryRouter><Actions /></MemoryRouter>)
  const link = await screen.findByRole('link', { name: 'Remplacer le disque' })
  expect(link.getAttribute('href')).toBe('/problems/4#action-12')
  expect(within(link.closest('tr')).getByText('en retard')).toBeTruthy()
  // Une action terminée n'est pas en retard, même échue.
  expect(within(screen.getByRole('link', { name: 'Documenter' }).closest('tr')).queryByText('en retard')).toBeNull()
  expect(screen.getByLabelText('Statut')).toBeTruthy()
})

it('#959 : le suivi se lit par pages, le total venant de l’API ; un filtre changé repart de la première page', async () => {
  total = 120
  render(<MemoryRouter><Actions /></MemoryRouter>)
  await waitFor(() => expect(page).toHaveBeenCalledWith({ page: 1, size: 50 }))
  const pages = await screen.findByRole('navigation', { name: 'Pages des actions' })
  expect(within(pages).getByText('1–50 sur 120')).toBeTruthy()
  fireEvent.click(within(pages).getByRole('button', { name: 'Suivant ›' }))
  await waitFor(() => expect(page).toHaveBeenLastCalledWith({ page: 2, size: 50 }))
  fireEvent.change(screen.getByLabelText('Statut'), { target: { value: 'En cours' } })
  await waitFor(() => expect(page).toHaveBeenLastCalledWith({ status: 'En cours', page: 1, size: 50 }))
  fireEvent.click(screen.getByRole('checkbox', { name: 'Mes affectations' }))
  await waitFor(() => expect(page).toHaveBeenLastCalledWith({ status: 'En cours', assignee: 'gest', page: 1, size: 50 }))
})
