import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'

// F15 work, steps 4b and 4c (page content audit, findings 22, 25, 27, 28, 67, 68):
// staging area filtered and paginated by the API, batch decisions with progress, Assisted
// CMDB proposal in the list; asset record: "Next asset", evidence next to the decision.
const asset = (id, extra = {}) => ({
  id, status: 'To reconcile', hostname: `srv-${id}`, ipAddress: `10.0.0.${id}`, detectedType: 'Server', sources: 'IpSweep',
  confidenceScore: 40, matchRule: 'Hostname', unknown: false, lastSeenAt: '2026-11-30T08:00:00Z', matchedCi: null, ...extra,
})
let items
let total
let pending = []
let held = null // asset whose record is slow to arrive (the page still shows the previous one)
const page = vi.fn(() => Promise.resolve({ items, total }))
const reconcile = vi.fn(() => new Promise(resolve => pending.push(resolve)))
const ignore = vi.fn(() => Promise.resolve())
vi.mock('../../../api', () => ({
  getUser: () => ({ role: 'Manager' }),
  api: {
    features: () => Promise.resolve([]),
    configurationItems: { list: () => Promise.resolve([]) },
    directory: { search: () => Promise.resolve([]) },
    discovery: { staging: {
      summary: () => Promise.resolve({ toReconcile: 3, conflicts: 1, unknown: 0, reconciled: 2, ignored: 0 }),
      page: (...a) => page(...a),
      reconcile: (...a) => reconcile(...a),
      ignore: (...a) => ignore(...a),
      get: id => Number(id) === held ? new Promise(() => {}) : Promise.resolve({ asset: asset(Number(id), { perimeterId: 7, inDirectory: true, firstSeenAt: '2026-11-30T08:00:00Z' }),
        suggestion: null, targetCi: null, proposal: { title: `srv-${id}`, ciType: 'Server' }, software: [] }),
      proposals: () => Promise.resolve([]),
    } },
  },
}))

const { default: Staging } = await import('./Staging')
const { default: StagingAsset } = await import('./StagingAsset')
beforeEach(() => {
  pending = []
  held = null
  items = [
    asset(1, { confidenceScore: 100, matchedCi: { id: 31, reference: 'CI-2026-0031', title: 'srv-1' } }),
    asset(2, { confidenceScore: 100, matchedCi: { id: 32, reference: 'CI-2026-0032', title: 'srv-2' } }),
    asset(3, { status: 'In conflict', confidenceScore: 100, matchedCi: { id: 33, reference: 'CI-2026-0033', title: 'srv-3' } }),
    asset(4, { assisted: { field: 'matchedCiId', ci: { id: 34, reference: 'CI-2026-0034', title: 'SRV-PAIE' } } }),
    asset(5, { assisted: { field: 'ciType', ciType: 'Workstation' } }),
  ]
  total = 5
})
afterEach(() => { cleanup(); vi.clearAllMocks() })

function Where() { const l = useLocation(); return <output data-testid="where">{l.pathname + l.search}</output> }
const render_ = url => render(<MemoryRouter initialEntries={[url]}><Routes>
  <Route path="/configuration/staging" element={<><Staging /><Where /></>} />
  <Route path="/configuration/staging/:id" element={<><StagingAsset /><Where /></>} />
</Routes></MemoryRouter>)

it('findings 27, 25: the "To handle" view is filtered and paginated by the API; the rows lead to the record', async () => {
  render_('/configuration/staging?page=2')
  await screen.findByText('srv-1')
  expect(page).toHaveBeenCalledWith({ open: true, page: 2, size: 25 })
  expect(screen.getByRole('link', { name: 'srv-4' }).getAttribute('href')).toBe('/configuration/staging/4')
  expect(document.body.textContent).not.toMatch(/\(CFG-\d+\)/)
  // Changing view brings back the first page.
  fireEvent.click(screen.getByRole('tab', { name: /In conflict/ }))
  await waitFor(() => expect(page).toHaveBeenLastCalledWith({ status: 'In conflict', page: 1, size: 25 }))
})

it('finding 27: beyond one page, the page navigation appears and follows the address', async () => {
  total = 60
  render_('/configuration/staging')
  const pager = await screen.findByRole('navigation', { name: 'Staging area pages' })
  expect(within(pager).getByText('1–25 of 60')).toBeTruthy()
  fireEvent.click(within(pager).getByRole('button', { name: 'Next ›' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/configuration/staging?page=2'))
  await waitFor(() => expect(page).toHaveBeenLastCalledWith({ open: true, page: 2, size: 25 }))
})

it('finding 23: the Assisted CMDB proposal can be read in the list', async () => {
  render_('/configuration/staging')
  const row4 = (await screen.findByRole('link', { name: 'srv-4' })).closest('tr')
  expect(within(row4).getByText('Assisted')).toBeTruthy()
  expect(row4.textContent).toContain('reconcile with CI-2026-0034 SRV-PAIE')
  expect(screen.getByRole('link', { name: 'srv-5' }).closest('tr').textContent).toContain('create as Workstation')
})

it('finding 22: "Reconcile the sure matches" takes only the 100 % reconciliations, locks and shows its progress', async () => {
  render_('/configuration/staging')
  const bar = await screen.findByRole('region', { name: 'Batch decision' })
  // Sure ones: to reconcile, 100 %, proposed CI; the conflict is not one.
  const sure = within(bar).getByRole('button', { name: 'Reconcile the sure matches (2)' })
  fireEvent.click(sure)
  await waitFor(() => expect(within(bar).getByRole('status').textContent).toBe('Reconciliation… 0 / 2'))
  expect(sure.disabled).toBe(true)
  expect(screen.getByLabelText('Choose srv-4').disabled).toBe(true)
  pending[0]({})
  await waitFor(() => expect(pending).toHaveLength(2))
  pending[1]({})
  await waitFor(() => expect(page).toHaveBeenCalledTimes(2))
  expect(reconcile.mock.calls).toEqual([[1, { action: 'update', targetCiId: 31 }], [2, { action: 'update', targetCiId: 32 }]])
})

it('findings 22, 92: "Ignore the selection" goes through the shared dialog; cancelling ignores nothing', async () => {
  render_('/configuration/staging')
  fireEvent.click(await screen.findByLabelText('Choose srv-4'))
  fireEvent.click(screen.getByLabelText('Choose srv-5'))
  const bar = screen.getByRole('region', { name: 'Batch decision' })
  expect(within(bar).getByText('2 selected')).toBeTruthy()
  // A selection without a sure match: nothing to reconcile by batch.
  expect(within(bar).getByRole('button', { name: 'Reconcile the sure matches (0)' }).disabled).toBe(true)
  fireEvent.click(within(bar).getByRole('button', { name: 'Ignore the selection' }))
  let dialog = await screen.findByRole('alertdialog', { name: 'Ignore 2 asset(s)?' })
  fireEvent.click(within(dialog).getByRole('button', { name: 'Cancel' }))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
  expect(ignore).not.toHaveBeenCalled()
  fireEvent.click(within(bar).getByRole('button', { name: 'Ignore the selection' }))
  dialog = await screen.findByRole('alertdialog', { name: 'Ignore 2 asset(s)?' })
  fireEvent.click(within(dialog).getByRole('button', { name: 'Ignore' }))
  await waitFor(() => expect(ignore.mock.calls).toEqual([[4], [5]]))
})

it('finding 67: "Next asset →" opens the first other asset of the queue to handle', async () => {
  render_('/configuration/staging/1')
  fireEvent.click(await screen.findByRole('button', { name: 'Next asset →' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/configuration/staging/2'))
  expect(page).toHaveBeenCalledWith({ open: true, page: 1, size: 2 })
  // The empty queue: back to the staging area.
  items = [asset(2)]
  fireEvent.click(await screen.findByRole('button', { name: 'Next asset →' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/configuration/staging'))
})

it('finding 67: a second click while the next asset loads does not go back', async () => {
  render_('/configuration/staging/1')
  held = 2
  fireEvent.click(await screen.findByRole('button', { name: 'Next asset →' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/configuration/staging/2'))
  // The record of asset 2 has not arrived: the page still shows asset 1. The queue now holds only asset 2.
  items = [asset(2)]
  fireEvent.click(screen.getByRole('button', { name: 'Next asset →' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/configuration/staging'))
})

it('finding 68: the decision and its evidence side by side', async () => {
  const { container } = render_('/configuration/staging/1')
  await screen.findByRole('button', { name: 'Next asset →' })
  const layout = container.querySelector('.decision-layout')
  expect(layout).toBeTruthy()
  expect(layout.children).toHaveLength(2)
  expect(layout.querySelector('.decision-evidence')).toBeTruthy()
})
