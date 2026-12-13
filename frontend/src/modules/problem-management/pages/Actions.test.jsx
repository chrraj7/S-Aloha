import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

const all = vi.fn(() => Promise.resolve([
  { id: 12, title: 'Remplacer le disque', status: 'In progress', dueDate: '2020-01-10T00:00:00Z', raci: [],
    problem: { id: 4, reference: 'PRB-2026-0004', title: 'Latence de l’ERP' } },
  { id: 13, title: 'Documenter', status: 'Done', dueDate: '2020-01-10T00:00:00Z', raci: [],
    problem: { id: 4, reference: 'PRB-2026-0004', title: 'Latence de l’ERP' } },
]))
vi.mock('../../../api', () => ({ getUser: () => ({ username: 'gest' }), api: { actions: { all: (...a) => all(...a) } } }))
const { default: Actions } = await import('./Actions')
afterEach(() => { cleanup(); all.mockClear() })

it('F15, findings 20 and 21: each action leads to its record, the delay is written, the filter labelled', async () => {
  render(<MemoryRouter><Actions /></MemoryRouter>)
  const link = await screen.findByRole('link', { name: 'Remplacer le disque' })
  expect(link.getAttribute('href')).toBe('/problems/4#action-12')
  expect(within(link.closest('tr')).getByText('late')).toBeTruthy()
  // A completed action is not overdue, even past its due date.
  expect(within(screen.getByRole('link', { name: 'Documenter' }).closest('tr')).queryByText('late')).toBeNull()
  expect(screen.getByLabelText('Status')).toBeTruthy()
})
