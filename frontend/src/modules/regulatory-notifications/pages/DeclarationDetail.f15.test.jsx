import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// F15 work, step 6c (page content audit, findings 63 to 66): record of a notification —
// time remaining in the header, timeline of the legal steps, "Mark as sent" with the offered
// date and the preview of the frozen content, sections to complete that lead to their field.
const NOW = new Date('2026-12-01T09:00:00Z')
const hours = h => new Date(NOW.getTime() + h * 3600e3).toISOString()
let record
const update = vi.fn()
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'gest', displayName: 'Manager', role: 'Manager' }),
  api: {
    regulatoryNotifications: {
      get: () => Promise.resolve({ ...record }),
      update: (...a) => { update(...a); return Promise.resolve({ ...record, ...a[1] }) },
      transitions: () => Promise.resolve({ 'To declare': ['Early warning sent', 'Not required'], 'Early warning sent': ['Notification sent'], 'Notification sent': ['Final report sent'] }),
    },
    links: { list: () => Promise.resolve([]) },
    comments: { list: () => Promise.resolve({ comments: [] }) },
    attachments: { list: () => Promise.resolve({ enabled: false, items: [] }) },
  },
}))
vi.mock('../../../core/usePerimeters', () => ({ default: () => [], perimeterName: () => '' }))

const { default: DeclarationDetail, Countdown } = await import('./DeclarationDetail')
const nis2 = () => ({
  id: 3, reference: 'DRG-2026-0003', title: 'NIS 2 — INC-2026-0040', status: 'To declare', regime: 'NIS 2', authority: 'ANSSI',
  incidentId: 40, incidentReference: 'INC-2026-0040', incidentTitle: 'Rançongiciel', perimeterId: 1, createdByDisplayName: 'S-Aloha',
  createdAt: hours(-10), awareAt: hours(-10), summary: 'Encryption de serveurs', impact: null, measuresTaken: null,
  suspectedMalicious: null, crossBorderImpact: null, severity: null, missingRubrics: ['Suspected malicious act', 'Severity'],
  steps: [
    { step: 'Early warning', dueAt: hours(14), sentAt: null, late: false },
    { step: 'Notification', dueAt: hours(62), sentAt: null, late: false },
    { step: 'Final report', dueAt: hours(62 + 720), sentAt: null, late: false },
  ],
  sentVersions: [], nextStep: 'Early warning', nextDueAt: hours(14),
})
beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(NOW)
  record = nis2()
  Element.prototype.scrollIntoView = vi.fn()
})
afterEach(() => { cleanup(); vi.useRealTimers(); vi.clearAllMocks() })
const page = () => render(<MemoryRouter initialEntries={['/regulatory-notifications/3']}>
  <Routes><Route path="/regulatory-notifications/:id" element={<DeclarationDetail />} /></Routes>
</MemoryRouter>)

it('finding 65: the time remaining before the deadline, in amber under 6 h, in red once passed', () => {
  const r = { nextStep: 'Notification', authority: 'ANSSI' }
  const { container, rerender } = render(<Countdown r={{ ...r, nextDueAt: hours(21 + 14 / 60) }} />)
  expect(container.textContent).toContain('Notification to ANSSI: remaining 21 h 14')
  expect(container.firstChild.className.trim()).toBe('countdown')
  rerender(<Countdown r={{ ...r, nextDueAt: hours(5) }} />)
  expect(container.firstChild.className).toBe('countdown is-soon')
  rerender(<Countdown r={{ ...r, nextDueAt: hours(-2) }} />)
  expect(container.textContent).toContain('deadline passed by 2 h 00')
  expect(container.firstChild.className).toBe('countdown is-late')
  rerender(<Countdown r={{ ...r, nextDueAt: hours(50) }} />)
  expect(container.textContent).toContain('remaining 2 d 2 h')
})

it('findings 64, 66: the timeline below the header; only the allowed step offers "Mark as sent…"', async () => {
  page()
  const steps = (await screen.findByRole('heading', { name: 'Legal steps' })).closest('section')
  const items = within(steps).getAllByRole('listitem')
  expect(items.map(li => li.querySelector('b').textContent)).toEqual(['Early warning', 'Notification', 'Final report'])
  expect(within(items[0]).getByText('To send')).toBeTruthy()
  expect(items[0].textContent).toContain('remaining 14 h 00')
  expect(within(steps).getAllByRole('button', { name: 'Mark as sent…' })).toHaveLength(1)
  expect(within(items[0]).getByRole('button', { name: 'Mark as sent…' })).toBeTruthy()
  // The time remaining, in the record's header.
  expect(document.querySelector('.countdown').textContent).toContain('Early warning to ANSSI: remaining 14 h 00')
  // Finding 63: no more pointer to a "Details tab" that does not exist.
  expect(document.body.textContent).not.toContain('onglet Detailss')
})

it('English edition: the API\'s "Final report" step also offers "Mark as sent…"', async () => {
  record = { ...nis2(), status: 'Notification sent', nextStep: 'Final report', nextDueAt: hours(62 + 720),
    steps: [
      { step: 'Early warning', dueAt: hours(-4), sentAt: hours(-6), late: false },
      { step: 'Notification', dueAt: hours(-2), sentAt: hours(-3), late: false },
      { step: 'Final report', dueAt: hours(62 + 720), sentAt: null, late: false },
    ] }
  page()
  const steps = (await screen.findByRole('heading', { name: 'Legal steps' })).closest('section')
  const items = within(steps).getAllByRole('listitem')
  expect(within(items[2]).getByRole('button', { name: 'Mark as sent…' })).toBeTruthy()
})

it('finding 66: "Mark as sent" offers the date, shows the frozen content and what is still missing', async () => {
  page()
  fireEvent.click(await screen.findByRole('button', { name: 'Mark as sent…' }))
  const box = await screen.findByRole('dialog', { name: 'Mark the early warning sent: DRG-2026-0003' })
  const sent = within(box).getByLabelText(/^Early warning sent on/)
  const d = new Date(NOW)
  expect(sent.value).toBe(`${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}T${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`)
  // A single input: the date; the content reads, frozen on sending.
  expect(within(box).queryByLabelText(/^Summary/)).toBeNull()
  expect(within(box).getByText(/Content that will be frozen at this submission/)).toBeTruthy()
  expect(within(box).getByText('Encryption de serveurs')).toBeTruthy()
  expect(within(box).getByText('To complete first in the record: Suspected malicious cause, Cross-border effects.')).toBeTruthy()
  expect(within(box).getByRole('button', { name: 'Mark the early warning sent' }).disabled).toBe(true)
})

it('finding 66: with the content complete, the submission is marked with its date and moves the step forward', async () => {
  record = { ...nis2(), suspectedMalicious: true, crossBorderImpact: false }
  page()
  fireEvent.click(await screen.findByRole('button', { name: 'Mark as sent…' }))
  const box = await screen.findByRole('dialog', { name: 'Mark the early warning sent: DRG-2026-0003' })
  fireEvent.click(within(box).getByRole('button', { name: 'Mark the early warning sent' }))
  await waitFor(() => expect(update).toHaveBeenCalled())
  const dto = update.mock.calls[0][1]
  expect(dto.status).toBe('Early warning sent')
  expect(new Date(dto.earlyWarningSentAt).getTime()).toBe(Math.floor(NOW.getTime() / 60000) * 60000)
  expect(dto).toMatchObject({ incidentId: 40, regime: 'NIS 2', summary: 'Encryption de serveurs', suspectedMalicious: true })
})

it('finding 63: each missing section opens the Content block on its field', async () => {
  page()
  const rubrics = (await screen.findByText(/Expected content \(NIS 2\)/)).closest('section')
  fireEvent.click(within(rubrics).getByRole('button', { name: 'Severity' }))
  const field = await screen.findByLabelText(/^Severity/)
  await waitFor(() => expect(document.activeElement).toBe(field))
  expect(screen.getByRole('button', { name: 'Save' })).toBeTruthy()
})
