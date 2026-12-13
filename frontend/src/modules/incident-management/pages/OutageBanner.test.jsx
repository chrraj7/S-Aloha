import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { OutageBanner } from './IncidentDetail'

let outage = null
const setParent = vi.fn(() => Promise.resolve({}))
const update = vi.fn(() => Promise.resolve({}))
const parentRecord = { id: 4, title: 'Messagerie coupée', status: 'In progress', impact: 'High', isMajor: false, occurredAt: null }
vi.mock('../../../api', () => ({
  getUser: () => ({ role: 'Manager' }),
  api: {
    incidents: {
      triage: () => Promise.resolve({ outage }),
      setParent: (...a) => setParent(...a),
      get: () => Promise.resolve(parentRecord),
      update: (...a) => update(...a),
    },
  },
}))
afterEach(() => { cleanup(); vi.clearAllMocks(); outage = null })

const config = {
  fields: [{ key: 'title', label: 'Title' }, { key: 'impact', label: 'Impact', type: 'select', options: ['Low', 'Medium', 'High'] },
    { key: 'isMajor', label: 'Severity', type: 'checkbox' }],
  keep: r => ({ occurredAt: r.occurredAt }),
}
const page = (incident = { id: 7, parentId: null, updatedAt: 'x' }, reload = () => {}) =>
  render(<MemoryRouter><OutageBanner incident={incident} config={config} reload={reload} /></MemoryRouter>)

const group = (extra = {}) => ({
  id: 1, since: new Date().toISOString(), count: 4, basis: 'service', service: { id: 2, title: 'Messagerie' }, reasons: '4 open incidents sur the service Messagerie',
  members: [{ id: 4, reference: 'INC-2026-0004', title: 'Messagerie coupée', status: 'In progress' }, { id: 7, reference: 'INC-2026-0007', title: 'Outlook muet', status: 'New' }],
  parent: { id: 4, reference: 'INC-2026-0004', title: 'Messagerie coupée', isMajor: false }, canDeclareMajor: false, ...extra,
})

it('TRI-07: "4 open incidents on Messagerie since…" banner, members, attach to the parent (INC-16)', async () => {
  outage = group()
  const reload = vi.fn()
  page(undefined, reload)
  expect(await screen.findByText(/4 open incidents on Messagerie since \d\d:\d\d/)).toBeTruthy()
  expect(screen.getByText('INC-2026-0004').closest('a').getAttribute('href')).toBe('/incidents/4')
  expect(screen.queryByText(/major incident/)).toBeNull()   // not a manager
  fireEvent.click(screen.getByText('Attach to INC-2026-0004'))
  await waitFor(() => expect(reload).toHaveBeenCalled())
  expect(setParent).toHaveBeenCalledWith(7, 'INC-2026-0004')
})

it('TRI-07: a manager declares the parent major (INC-13); the parent itself is not attached', async () => {
  outage = group({ canDeclareMajor: true })
  page({ id: 4, parentId: null, updatedAt: 'x' })
  fireEvent.click(await screen.findByText('Declare INC-2026-0004 major incident'))
  await waitFor(() => expect(update).toHaveBeenCalled())
  expect(update.mock.calls[0][0]).toBe(4)
  expect(update.mock.calls[0][1]).toMatchObject({ isMajor: true, title: 'Messagerie coupée', status: 'In progress', impact: 'High' })
  expect(screen.queryByText(/Attach to/)).toBeNull()
})

it('TRI-07: without a probable outage, no banner; a link by meaning is worded differently', async () => {
  page()
  await waitFor(() => expect(screen.queryByLabelText('Probable outage')).toBeNull())
  cleanup()
  outage = group({ basis: 'meaning', service: null, count: 3 })
  page()
  expect(await screen.findByText(/3 open incidents with close descriptions since/)).toBeTruthy()
})

it('the banner carries an alert tone: red as long as the parent is not major, amber afterwards; the statuses are badges', async () => {
  outage = group()
  page()
  const banner = await screen.findByLabelText('Probable outage')
  // The tone reads in the class (the margin above goes through `gap-above`).
  expect([...banner.classList].sort()).toEqual(['bad', 'card', 'gap-above', 'notice'])
  // A status unknown to the configuration keeps a tone (StatusBadge), no more bare badge.
  expect(within(banner).getByText('In progress').className).toMatch(/^badge t-/)
  cleanup()
  outage = group({ parent: { id: 4, reference: 'INC-2026-0004', title: 'Messagerie coupée', isMajor: true } })
  page()
  expect([...(await screen.findByLabelText('Probable outage')).classList].sort()).toEqual(['card', 'gap-above', 'notice', 'warn'])
})
