import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

// F15 work, step 4a (page content audit, findings 22 to 24, 26): the queue first,
// filters by task (counted chips), perimeter and CI; select all; a batch decision
// locks the buttons and shows its progress; the Admin's measurement in one line.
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
      get: id => Promise.resolve({ id, title: 'x', ciType: 'Server', status: 'In service', perimeterId: 7 }),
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

it('findings 22, 23: the queue comes first, running opens on demand, the history is collapsed', async () => {
  const { container } = page()
  expect(await screen.findByRole('heading', { name: /Proposals to decide/ })).toBeTruthy()
  expect(screen.queryByRole('heading', { name: 'Start an analysis' })).toBeNull()
  const launch = screen.getByRole('button', { name: 'Start an analysis…' })
  expect(launch.getAttribute('aria-expanded')).toBe('false')
  fireEvent.click(launch)
  expect(await screen.findByRole('heading', { name: 'Start an analysis' })).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Close' }).getAttribute('aria-expanded')).toBe('true')
  expect(container.querySelector('details > summary').textContent).toBe('Analyses (0)')
  expect(container.querySelector('details').open).toBe(false)
})

it('finding 24: chips counted per task; the CI filter recounts, the task filter keeps only its rows', async () => {
  page()
  expect(await screen.findByRole('button', { name: 'All 4' })).toBeTruthy()
  expect(chip('Rename 2')).toBeTruthy()
  expect(chip('Normalise 1')).toBeTruthy()
  expect(chip('Reclassify 1')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('CI'), { target: { value: 'paie' } })
  expect(chip('All 2')).toBeTruthy()
  expect(chip('Rename 1')).toBeTruthy()
  expect(screen.queryByRole('button', { name: /^Reclassify/ })).toBeNull()
  fireEvent.change(screen.getByLabelText('CI'), { target: { value: '' } })
  fireEvent.click(chip('Rename 2'))
  expect(chip('Rename 2').getAttribute('aria-pressed')).toBe('true')
  expect(screen.getByText('Motif 1')).toBeTruthy()
  expect(screen.getByText('Motif 3')).toBeTruthy()
  expect(screen.queryByText('Motif 2')).toBeNull()
  // The task filter does not read the API again.
  expect(proposals).toHaveBeenCalledTimes(1)
})

it('finding 24: the perimeter filter appears for someone who manages several, and reads the queue again', async () => {
  perimeters = [{ id: 7, name: 'Siège', role: 'Manager' }, { id: 8, name: 'Usine', role: 'Manager' }]
  page()
  const select = await screen.findByLabelText('Perimeter')
  expect(proposals).toHaveBeenLastCalledWith({})
  fireEvent.change(select, { target: { value: '8' } })
  await waitFor(() => expect(proposals).toHaveBeenLastCalledWith({ perimeter: '8' }))
})

it('findings 24, 26: select all takes the decidable proposals of the filtered list, and goes into a mixed state', async () => {
  page()
  const all = await screen.findByLabelText('Select all (filtered list)')
  fireEvent.click(all)
  // Three decidable ones: the outdated proposal cannot be chosen.
  expect(screen.getByText('3 selecteds')).toBeTruthy()
  expect(screen.getByLabelText('Choose CI-2026-0021 Type').checked).toBe(false)
  fireEvent.click(screen.getByLabelText('Choose CI-2026-0020 Name'))
  expect(screen.getByText('2 selecteds')).toBeTruthy()
  expect(all.indeterminate).toBe(true)
  expect(all.checked).toBe(false)
  fireEvent.click(all)
  expect(screen.getByText('3 selecteds')).toBeTruthy()
  fireEvent.click(all)
  expect(screen.queryByRole('region', { name: 'Batch decision' })).toBeNull()
})

it('finding 26: a batch decision locks the buttons and shows its progress, then reads the queue again', async () => {
  page()
  fireEvent.click(await screen.findByLabelText('Choose CI-2026-0012 Name'))
  fireEvent.click(screen.getByLabelText('Choose CI-2026-0020 Name'))
  const bar = screen.getByRole('region', { name: 'Batch decision' })
  fireEvent.click(within(bar).getByRole('button', { name: 'Apply the selection' }))
  await waitFor(() => expect(within(bar).getByRole('status').textContent).toBe('Application… 0 / 2'))
  expect(within(bar).getByRole('button', { name: 'Apply the selection' }).disabled).toBe(true)
  expect(screen.getAllByRole('button', { name: 'Reject' }).every(b => b.disabled)).toBe(true)
  expect(screen.getByLabelText('Select all (filtered list)').disabled).toBe(true)
  await waitFor(() => expect(pending).toHaveLength(1))
  pending[0]({})
  await waitFor(() => expect(within(bar).getByRole('status').textContent).toBe('Application… 1 / 2'))
  await waitFor(() => expect(pending).toHaveLength(2))
  pending[1]({})
  await waitFor(() => expect(screen.queryByRole('region', { name: 'Batch decision' })).toBeNull())
  expect(apply).toHaveBeenCalledTimes(2)
  expect(proposals).toHaveBeenCalledTimes(2)
})

it('CMA-10, finding 26: the Admin reads the accepted share in one line; a manager does not request it', async () => {
  role = 'Admin'
  page()
  expect(await screen.findByText(/Over 30 days: 70 % accepted/)).toBeTruthy()
  cleanup()
  metrics.mockClear()
  role = 'Manager'
  page()
  await screen.findByRole('heading', { name: /Proposals to decide/ })
  expect(metrics).not.toHaveBeenCalled()
  expect(screen.queryByText(/acceptées/)).toBeNull()
})
