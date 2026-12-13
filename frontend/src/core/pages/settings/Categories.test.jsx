import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Categories from './Categories'

const list = vi.fn(practice => Promise.resolve(practice === 'incident'
  ? [{ id: 1, practice, name: 'Network', active: true, usage: 3 }, { id: 2, practice, name: 'Imprimantes', active: false, usage: 0 }]
  : []))
const create = vi.fn(() => Promise.resolve({}))
const update = vi.fn(() => Promise.resolve({}))
vi.mock('../../../api', () => ({
  api: { categories: { list: (...a) => list(...a), create: (...a) => create(...a), update: (...a) => update(...a), remove: () => Promise.resolve(null) } }
}))
afterEach(() => { cleanup(); vi.clearAllMocks() })

it('ADM-50: add a category to the displayed practice', async () => {
  render(<MemoryRouter><Categories /></MemoryRouter>)
  expect(await screen.findByText('1 active category(ies): the category is chosen from the list.')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('New category'), { target: { value: 'Server' } })
  fireEvent.click(screen.getByRole('button', { name: 'Add' }))
  await waitFor(() => expect(create).toHaveBeenCalledWith({ practice: 'incident', name: 'Server' }))
})

it('ADM-53: a used category is disabled but not deleted', async () => {
  render(<MemoryRouter><Categories /></MemoryRouter>)
  await screen.findByLabelText('Category name Network')
  expect(screen.getAllByRole('button', { name: 'Delete' })).toHaveLength(1)   // only "Imprimantes", unused
  fireEvent.click(screen.getByRole('button', { name: 'Switch off' }))
  await waitFor(() => expect(update).toHaveBeenCalledWith(1, { practice: 'incident', name: 'Network', active: false }))
})

it('ADM-51: without an active category, entry is free', async () => {
  render(<MemoryRouter initialEntries={['/settings/categories?practice=problem']}><Categories /></MemoryRouter>)
  expect(await screen.findByText('No active category: the category is entered freely.')).toBeTruthy()
  expect(list).toHaveBeenCalledWith('problem')
})
