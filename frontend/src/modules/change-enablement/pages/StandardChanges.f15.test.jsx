import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// F15, findings 36 and 37 (2026-11-30 audit): an offered model creates its Standard change;
// a suspended model is flagged at the top of the page.
let role = 'User'
let models = [
  { id: 2, name: 'Redémarrage serveur', description: '', risk: 'Low', active: true },
  { id: 3, name: 'Fixs mensuels', description: '', risk: 'Low', active: true,
    suspendedAt: '2026-10-23T08:00:00Z', suspendedByChangeId: 12, suspendedByChange: 'CHG-2026-0012' },
  { id: 4, name: 'Ancien modèle', description: '', risk: 'Low', active: false },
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

it('finding 36: each offered model creates its Standard change, not a suspended or disabled model', async () => {
  render(<MemoryRouter><StandardChanges /></MemoryRouter>)
  const link = await screen.findByRole('link', { name: 'Create a change from “Redémarrage serveur”' })
  expect(link.getAttribute('href')).toBe('/changes?new=1&changeType=Standard&standardModelId=2')
  expect(screen.getAllByRole('link', { name: /^Create a change/ })).toHaveLength(1)
})

it('finding 37: a suspended model is flagged at the top of the page, with its review for a manager', async () => {
  render(<MemoryRouter><StandardChanges /></MemoryRouter>)
  const notice = (await screen.findByText(/A model is suspended/)).closest('.notice')
  expect(notice.textContent).toContain('“Fixs mensuels”')
  expect(within(notice).queryByRole('button')).toBeNull()
  cleanup()
  role = 'Manager'
  render(<MemoryRouter><StandardChanges /></MemoryRouter>)
  const managed = (await screen.findByText(/A model is suspended/)).closest('.notice')
  expect(within(managed).getByRole('button', { name: 'Review “Fixs mensuels”' })).toBeTruthy()
})

it('finding 36: the creation opens as Standard, with the chosen model', async () => {
  render(<MemoryRouter initialEntries={['/changes?new=1&changeType=Standard&standardModelId=2']}>
    <Routes><Route path="/changes" element={<Changes />} /></Routes></MemoryRouter>)
  await waitFor(() => expect(screen.getByLabelText(/^Type/).value).toBe('Standard'))
  expect(screen.getByLabelText(/^Standard model/).value).toBe('2')
  // The prefilled fields do not filter the register.
  expect(page).toHaveBeenCalledWith(expect.not.objectContaining({ changeType: 'Standard' }))
})

// Design audit, A16: without a model, an empty state explains and offers the manager the first model.
it('A16: without a model, the empty state carries the only "+ New model" (manager), no button otherwise', async () => {
  const before = models
  models = []
  try {
    render(<MemoryRouter><StandardChanges /></MemoryRouter>)
    expect(await screen.findByRole('heading', { name: 'No standard change model' })).toBeTruthy()
    expect(screen.queryByRole('button', { name: '+ New model' })).toBeNull()
    expect(screen.queryByRole('table')).toBeNull()
    cleanup()
    role = 'Manager'
    render(<MemoryRouter><StandardChanges /></MemoryRouter>)
    await screen.findByRole('heading', { name: 'No standard change model' })
    const create = screen.getAllByRole('button', { name: '+ New model' })
    expect(create).toHaveLength(1)
    expect(create[0].closest('.empty-state')).toBeTruthy()
  } finally { models = before }
})
