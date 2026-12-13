import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import ServiceReconstruction from './ServiceReconstruction'

let plan
const csv = vi.fn(() => Promise.resolve())
vi.mock('../../../api', () => ({
  api: { services: { reconstruction: () => Promise.resolve(plan), reconstructionCsv: (...a) => csv(...a) } },
}))
afterEach(() => { cleanup(); vi.clearAllMocks() })
const item = (key, id, reference, title, ciType, rebuildHours, earliestFinish, critical, extra = {}) =>
  ({ key, id, reference, title, ciType, hidden: false, rebuildHours, recoverySite: null, procedure: null, earliestFinish, critical, ...extra })
const show = () => render(<MemoryRouter><ServiceReconstruction service={{ id: 3 }} /></MemoryRouter>)

it('CAR-16, CAR-18: waves, critical path and estimated duration beyond the target RTO', async () => {
  plan = {
    count: 3, cycle: [], missingDurations: [], estimatedHours: 6, rtoHours: 4, exceedsRto: true, criticalPath: ['ci:1', 'ci:2'],
    waves: [
      { number: 1, items: [item('ci:1', 1, 'CI-2026-0001', 'hote', 'Server', 2, 2, true, { recoverySite: 'Site B' })] },
      { number: 2, items: [item('ci:2', 2, 'CI-2026-0002', 'portail', 'Application', 4, 6, true,
        { procedure: { id: 12, reference: 'KB-2026-0012', title: 'Reconstruire', hidden: false } })] },
    ],
  }
  show()
  const summary = (await screen.findByText(/Estimated duration/)).textContent
  expect(summary).toBe('Estimated duration: 6 h · service\'s target RTO: 4 h')
  expect(screen.getByText('The estimated duration exceeds the service\'s target RTO.')).toBeTruthy()
  const rows = within(screen.getByRole('table', { name: 'Rebuild waves' })).getAllByRole('row').slice(1)
  expect(rows[0].textContent).toContain('★ CI-2026-0001 hote')
  expect(rows[0].textContent).toContain('Site B')
  expect(within(rows[1]).getByRole('link', { name: 'KB-2026-0012' })).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Export (CSV / Excel)' }))
  expect(csv).toHaveBeenCalledWith(3)
})

it('CAR-16: a cycle prevents any order', async () => {
  plan = { count: 2, cycle: ['CI-2026-0001 a', 'CI-2026-0002 b'], missingDurations: [], estimatedHours: null, rtoHours: null, exceedsRto: false, criticalPath: [], waves: [] }
  show()
  expect(await screen.findByText(/Dependency cycle: no rebuild order is possible/)).toBeTruthy()
  expect(screen.queryByRole('table')).toBeNull()
})
