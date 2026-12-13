import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// F15 work, step 1c, on the target record (step 6): lightened record — step fields according to the
// status (finding 47), rules collapsed (42), tabs counted (43), steps as buttons (38).
// Real configuration of the incidents.
let record
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'gest', displayName: 'Manager', role: 'Manager' }),
  api: {
    incidents: {
      get: () => Promise.resolve({ ...record }),
      update: () => Promise.resolve({ ...record }),
      transitions: () => Promise.resolve({ New: ['In progress'], 'In progress': ['On hold', 'Resolved'], 'On hold': ['In progress'], Resolved: ['In progress', 'Closed'], Closed: [] }),
    },
    links: { list: () => Promise.resolve([{ linkId: 1 }, { linkId: 2 }]) },
    comments: { list: () => Promise.resolve({ comments: [{ id: 1 }], canWriteNotes: true }) },
    attachments: { list: () => Promise.resolve({ enabled: true, items: [] }) },
  },
}))

const { default: RecordDetail } = await import('./RecordDetail')
const { incidentConfig } = await import('../../modules/incident-management/config')

const base = { id: 9, reference: 'INC-2026-0009', title: 'VPN injoignable', description: '', impact: 'Medium', urgency: 'Medium',
  ownerType: 'User', ownerId: 'gest', ownerDisplayName: 'Manager', perimeterId: 1, createdByDisplayName: 'U',
  createdAt: '2026-11-30T08:00:00Z', priority: 'P3' }
beforeEach(() => { record = { ...base, status: 'In progress' } })
afterEach(() => { cleanup(); vi.restoreAllMocks() })

const renderDetail = () => render(
  <MemoryRouter initialEntries={['/incidents/9']}>
    <Routes><Route path="/incidents/:id" element={<RecordDetail config={incidentConfig} />} /></Routes>
  </MemoryRouter>
)
const champ = (nom) => screen.queryByLabelText(new RegExp('^' + nom))

const lu = (nom) => screen.queryByText(nom, { selector: 'dt' })
const boite = (nom) => screen.findByRole('dialog', { name: nom })

it('finding 47: an incident in progress does not show the fields of the other steps', async () => {
  renderDetail()
  await screen.findByRole('heading', { name: 'Classification' })
  for (const nom of ['Resolution', 'Resolution code', 'Hold reason', 'Reopening reason', 'Escalation reason']) {
    expect(lu(nom) ?? champ(nom), nom).toBeNull()
  }
  // The resolution block, empty at this stage, does not appear.
  expect(screen.queryByRole('heading', { name: 'Resolution' })).toBeNull()
})

it('finding 38: "Resolve…" reveals the fields of the step, mandatory, and says what must be filled in', async () => {
  renderDetail()
  const etapes = await screen.findByRole('group', { name: 'Record actions' })
  await waitFor(() => expect(within(etapes).getByRole('button', { name: 'Resolve…' })).toBeTruthy())
  fireEvent.click(within(etapes).getByRole('button', { name: 'Resolve…' }))
  const box = await boite('Resolve: INC-2026-0009')
  expect(within(box).getByLabelText(/^Resolution(?! code)/).getAttribute('aria-required')).toBe('true')
  expect(within(box).getByText('To fill in: Resolution, Resolution code.')).toBeTruthy()
  fireEvent.change(within(box).getByLabelText(/^Resolution(?! code)/), { target: { value: 'Concentrateur VPN redémarré.' } })
  fireEvent.change(within(box).getByLabelText(/^Resolution code/), { target: { value: 'Fix applied' } })
  expect(within(box).queryByText(/À renseigner/)).toBeNull()
  // Cancel: the status does not change.
  fireEvent.click(within(box).getByRole('button', { name: 'Cancel' }))
  await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull())
  expect(screen.getByText('In progress', { selector: '.badge' })).toBeTruthy()
})

it('finding 47: reopening a resolved incident reveals the reopening reason', async () => {
  record = { ...base, status: 'Resolved', resolution: 'Redémarré', resolutionCode: 'Fix applied' }
  renderDetail()
  await screen.findByRole('heading', { name: 'Resolution' })
  expect(lu('Reopening reason')).toBeNull()
  fireEvent.click(await screen.findByRole('button', { name: 'Reopen…' }))
  const box = await boite('Reopen: INC-2026-0009')
  expect(within(box).getByLabelText(/^Reopening reason/)).toBeTruthy()
  // The entered resolution stays readable.
  expect(screen.getByText('Redémarré')).toBeTruthy()
})

it('findings 42 and 43: rules collapsed, tabs counted', async () => {
  renderDetail()
  const regles = (await screen.findByText('Practice rules')).closest('details')
  expect(regles.open).toBe(false)
  await waitFor(() => expect(screen.getByRole('tab', { name: 'Links 2' })).toBeTruthy())
  expect(screen.getByRole('tab', { name: 'Comments 1' })).toBeTruthy()
  // Nothing to count: no badge.
  expect(screen.getByRole('tab', { name: 'Attachments' })).toBeTruthy()
})
