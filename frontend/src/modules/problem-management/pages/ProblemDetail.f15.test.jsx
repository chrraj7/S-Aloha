import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// F15 work, step 6e (page content audit, finding 53): the problem record joins the shared
// record page — shared tabs, attachments included, named steps, blocks in reading mode.
let role = 'Manager'
const problem = {
  id: 1, reference: 'PRB-2026-0001', title: 'Fuite mémoire', description: 'Le service redémarre chaque nuit', status: 'Under analysis',
  impact: 'Medium', urgency: 'Medium', priority: 'P3', category: 'Network', source: 'Reactive', affectedService: 'Messagerie', serviceId: null,
  rootCause: null, knownErrorWorkaround: null, ownerType: 'User', ownerId: 'gest', ownerDisplayName: 'Manager',
  createdByDisplayName: 'Hery Rakoto', createdAt: '2026-10-06T08:00:00Z', analyses: [], actions: [], perimeterId: 3,
}
const update = vi.fn((id, dto) => Promise.resolve({ ...problem, ...dto }))
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'gest', displayName: 'Manager', role }),
  api: {
    problems: {
      get: () => Promise.resolve({ ...problem }), update: (...a) => update(...a),
      transitions: () => Promise.resolve({ 'Under analysis': ['Known error', 'Resolved'] }),
    },
    services: { list: () => Promise.resolve([]) },
    categories: { list: () => Promise.resolve([]) },
    links: { list: () => Promise.resolve([]) },
    comments: { list: () => Promise.resolve({ comments: [] }) },
    attachments: { list: () => Promise.resolve({ enabled: true, items: [] }) },
    search: { similar: () => Promise.resolve([]) },
  },
}))
vi.mock('../../../core/usePerimeters', () => ({ default: () => [], perimeterName: () => '' }))
const { default: ProblemDetail } = await import('./ProblemDetail')
afterEach(() => { cleanup(); vi.clearAllMocks(); role = 'Manager' })
const page = () => render(<MemoryRouter initialEntries={['/problems/1']}>
  <Routes><Route path="/problems/:id" element={<ProblemDetail />} /></Routes>
</MemoryRouter>)

it("finding 53: the shared tabs, attachments included, and the problem's own tabs", async () => {
  page()
  await screen.findByRole('heading', { name: 'PRB-2026-0001 — Fuite mémoire' })
  expect(screen.getAllByRole('tab').map(t => t.textContent)).toEqual(['Information', 'Root-cause analysis', 'Corrective actions',
    'Links', 'Comments', 'Attachments', 'History'])
  const classification = screen.getByRole('heading', { name: 'Classification' }).closest('section')
  expect(within(classification).getByText('Reactive — from incidents')).toBeTruthy()
  expect(screen.getByRole('complementary', { name: 'Context' })).toBeTruthy()
})

it('finding 53: "Resolve…" asks for the root cause; the old service entered as text is sent back as it is', async () => {
  page()
  fireEvent.click(await screen.findByRole('button', { name: 'Resolve…' }))
  const box = await screen.findByRole('dialog', { name: 'Resolve: PRB-2026-0001' })
  expect(within(box).getByText('To fill in: Validated root cause.')).toBeTruthy()
  fireEvent.change(within(box).getByLabelText(/^Validated root cause/), { target: { value: 'Fuite du pilote réseau' } })
  fireEvent.click(within(box).getByRole('button', { name: 'Resolve' }))
  await waitFor(() => expect(update).toHaveBeenCalled())
  expect(update.mock.calls[0][1]).toMatchObject({ status: 'Resolved', rootCause: 'Fuite du pilote réseau', affectedService: 'Messagerie', source: 'Reactive' })
})

it('PER-06: a user reads the problem without editing it or moving it forward', async () => {
  role = 'User'
  page()
  await screen.findByRole('heading', { name: 'Description' })
  expect(screen.queryByRole('button', { name: /^Modifier/ })).toBeNull()
  expect(screen.queryByRole('button', { name: 'Resolve…' })).toBeNull()
  expect(screen.getByText('Le service redémarre chaque nuit')).toBeTruthy()
})
