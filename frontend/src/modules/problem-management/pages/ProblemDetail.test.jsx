import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import ProblemDetail from './ProblemDetail'

// A problem without analysis or action: the case where starting the FIRST
// analysis crashed the tab (B1, review of 2026-10-06).
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'hery.rakoto', displayName: 'Hery Rakoto', role: 'Admin' }),
  api: {
    problems: {
      get: () => Promise.resolve({
        id: 1, reference: 'PRB-2026-0001', title: 'Lenteurs messagerie', description: '',
        status: 'New', impact: 'Medium', urgency: 'Medium', priority: 'P3', category: '',
        affectedService: '', createdByDisplayName: 'Hery Rakoto', createdAt: '2026-10-06T08:00:00Z',
        analyses: [], actions: []
      })
    },
    analyses: { create: vi.fn(), update: vi.fn() },
    links: { list: () => Promise.resolve([]), create: vi.fn(), remove: vi.fn() },
    search: { similar: () => Promise.resolve([]) }
  }
}))

const renderDetail = () => render(
  <MemoryRouter initialEntries={['/problems/1']}>
    <Routes><Route path="/problems/:id" element={<ProblemDetail />} /></Routes>
  </MemoryRouter>
)

afterEach(cleanup)

describe('Root cause analysis — starting an analysis (B1)', () => {
  it.each([
    ['+ 5 Whys', 'Problem statement'],
    ['+ Ishikawa (6M)', 'Method'],
    ['+ Fault tree analysis (FTA)', 'Root cause identified'],
  ])('“%s” ouvre l\'éditeur sans planter', async (button, expected) => {
    renderDetail()
    fireEvent.click(await screen.findByText('Root-cause analysis'))
    fireEvent.click(screen.getByText(button))
    expect(await screen.findByText(expected)).toBeTruthy()
    expect(screen.getByText("Save the analysis")).toBeTruthy()
  })
})

// Design audit, A16: without a corrective action, the tab shows an empty state that carries the only creation button.
describe('Corrective actions — empty state (A16)', () => {
  it('says what is missing and offers to create the first action, without a second button above', async () => {
    renderDetail()
    fireEvent.click(await screen.findByRole('tab', { name: /^Corrective actions/ }))
    const empty = (await screen.findByRole('heading', { name: 'No corrective action yet' })).closest('.empty-state')
    expect(empty.className).toBe('empty-state plain')
    expect(screen.getAllByRole('button', { name: '+ New corrective action' })).toHaveLength(1)
    fireEvent.click(screen.getByRole('button', { name: '+ New corrective action' }))
    // With the form open, the empty state disappears and the top button closes it.
    expect(screen.queryByRole('heading', { name: 'No corrective action yet' })).toBeNull()
    expect(screen.getByRole('button', { name: 'Close' })).toBeTruthy()
  })
})
