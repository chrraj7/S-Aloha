import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'

// F15 work, step 5g (page content audit, findings 32 and 33): schedule navigable
// by weeks, freezes placed on the weeks they cover, change in a freeze flagged.
let manager = false
let changes = []
let freezes = []
const schedule = vi.fn(() => Promise.resolve(changes))
const listFreezes = vi.fn(() => Promise.resolve(freezes))
vi.mock('../../../api', () => ({
  getUser: () => ({ role: 'User' }),
  api: { changes: { schedule: (...a) => schedule(...a) }, changeFreezes: { list: (...a) => listFreezes(...a) } },
}))
vi.mock('../../../core/useManagesPerimeter', () => ({ default: () => manager }))

const { default: ChangeSchedule } = await import('./ChangeSchedule')
const local = (y, m, d, h = 0) => new Date(y, m - 1, d, h)
const change = (id, start, extra = {}) => ({ id, reference: `CHG-2026-${String(id).padStart(4, '0')}`, title: `Change ${id}`, status: 'Scheduled',
  changeType: 'Normal', risk: 'Low', plannedStart: start.toISOString(), plannedEnd: new Date(start.getTime() + 2 * 3600e3).toISOString(),
  ownerDisplayName: 'Owner', conflicts: [], ...extra })

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(local(2026, 12, 2, 10))   // Wednesday 2 December: the current week starts on Monday 30 November
  manager = false
  changes = []
  freezes = []
})
afterEach(() => { cleanup(); vi.useRealTimers(); vi.clearAllMocks() })

function Where() { const l = useLocation(); return <output data-testid="where">{l.search}</output> }
const at = url => render(<MemoryRouter initialEntries={[url]}><Routes>
  <Route path="/changes/schedule" element={<><ChangeSchedule /><Where /></>} />
</Routes></MemoryRouter>)
const week = label => screen.getByRole('heading', { name: new RegExp('^Week of ' + label) }).closest('section')

it('finding 32: five weeks from last week, read by window; the current week is marked', async () => {
  at('/changes/schedule')
  await screen.findByRole('heading', { name: /^Week of 23 November 2026/ })
  expect(screen.getAllByRole('heading', { name: /^Week of / })).toHaveLength(5)
  expect(schedule).toHaveBeenCalledWith(local(2026, 11, 23).toISOString(), local(2026, 12, 28).toISOString())
  expect(listFreezes).toHaveBeenCalledWith(local(2026, 11, 23).toISOString(), local(2026, 12, 28).toISOString())
  expect(within(week('30 November 2026')).getByText('In progress')).toBeTruthy()
  expect(screen.getByText('From 23 November 2026 to 27 December 2026')).toBeTruthy()
  expect(within(week('7 December 2026')).getByText('No change scheduled.')).toBeTruthy()
})

it('finding 32: moving forward and back by five weeks; "Current week" goes back to the start', async () => {
  at('/changes/schedule')
  fireEvent.click(await screen.findByRole('button', { name: '5 weeks later →' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('?du=2026-12-28'))
  await waitFor(() => expect(schedule).toHaveBeenLastCalledWith(local(2026, 12, 28).toISOString(), local(2027, 2, 1).toISOString()))
  fireEvent.click(screen.getByRole('button', { name: '← 5 weeks earlier' }))
  await waitFor(() => expect(schedule).toHaveBeenLastCalledWith(local(2026, 11, 23).toISOString(), local(2026, 12, 28).toISOString()))
  fireEvent.click(screen.getByRole('button', { name: '5 weeks later →' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('?du=2026-12-28'))
  fireEvent.click(screen.getByRole('button', { name: 'Current week' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe(''))
})

it('finding 33: a freeze is placed on the weeks it covers; a non-emergency change that falls in it is flagged, the emergency one is not', async () => {
  freezes = [{ id: 1, reason: 'Closure comptable', start: local(2026, 12, 1).toISOString(), end: local(2026, 12, 3).toISOString() }]
  changes = [
    change(1, local(2026, 12, 2, 9)),
    change(2, local(2026, 12, 2, 14), { changeType: 'Emergency' }),
    change(3, local(2026, 12, 9, 9)),
    // Started before the window, finished within it: filed in the first week.
    change(4, local(2026, 11, 20, 9), { plannedEnd: local(2026, 11, 24, 9).toISOString() }),
  ]
  at('/changes/schedule')
  const current = (await screen.findByRole('link', { name: 'CHG-2026-0001' })).closest('section')
  expect(within(current).getByText(/Gel: Closure comptable/)).toBeTruthy()
  const frozen = within(current).getByRole('link', { name: 'CHG-2026-0001' }).closest('tr')
  expect(within(frozen).getByText('In the freeze “Closure comptable”')).toBeTruthy()
  expect(frozen.className).toBe('is-flagged')
  expect(within(current).getByRole('link', { name: 'CHG-2026-0002' }).closest('tr').textContent).not.toContain('Dans le gel')
  expect(within(week('7 December 2026')).queryByText(/Gel:/)).toBeNull()
  expect(within(week('7 December 2026')).getByRole('link', { name: 'CHG-2026-0003' }).getAttribute('href')).toBe('/changes/3')
  expect(within(week('23 November 2026')).getByRole('link', { name: 'CHG-2026-0004' })).toBeTruthy()
})

it('finding 33: freeze management is collapsed, for the managers only', async () => {
  at('/changes/schedule')
  await screen.findByRole('heading', { name: /^Week of 23 November 2026/ })
  expect(screen.queryByText('Manage freeze periods')).toBeNull()
  cleanup()
  manager = true
  const { container } = at('/changes/schedule')
  await screen.findByRole('heading', { name: /^Week of 23 November 2026/ })
  const details = container.querySelector('details.schedule-freezes')
  expect(details.querySelector('summary').textContent).toBe('Manage freeze periods')
  expect(details.open).toBe(false)
})

it("ORG-12: the weeks are the organisation's, with the workstation elsewhere (Nouméa, UTC+11)", async () => {
  const { setOrganisationTimeZone } = await import('../../../core/fields')
  setOrganisationTimeZone('Pacific/Noumea')
  try {
    // Monday 30 November, 23:30 in Nouméa: still Sunday 29 in UTC.
    vi.setSystemTime(new Date('2026-11-30T12:30:00Z'))
    changes = [change(9, new Date('2026-11-29T22:00:00Z'))]   // Monday 30 November, 09:00 in Nouméa
    at('/changes/schedule')
    await screen.findByRole('heading', { name: /^Week of 23 November 2026/ })
    expect(schedule).toHaveBeenCalledWith('2026-11-22T13:00:00.000Z', '2026-12-27T13:00:00.000Z')
    expect(within(week('30 November 2026')).getByText('In progress')).toBeTruthy()
    expect(within(week('30 November 2026')).getByText('CHG-2026-0009')).toBeTruthy()
  } finally { setOrganisationTimeZone(null) }
})
