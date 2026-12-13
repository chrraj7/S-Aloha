import React from 'react'
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { setOrganisationTimeZone } from '../fields'

// F15 work, step 6 (page content audit, findings 38, 41, 47, 48, 50, 58, 60, 70): target
// record — steps as named buttons whose dialog asks only for their fields, "⋯ More", information
// in reading mode by blocks with "Edit", context column, tab opened first. Real configuration
// of the incidents.
let record
let role = 'Manager'
let perimeters = []
const update = vi.fn()
const remove = vi.fn(() => Promise.resolve())
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'gest', displayName: 'Manager', role }),
  api: {
    incidents: {
      get: () => Promise.resolve({ ...record }),
      update: (...a) => { update(...a); return Promise.resolve({ ...record, ...a[1] }) },
      transitions: () => Promise.resolve({ New: ['In progress'], 'In progress': ['On hold', 'Resolved'], 'On hold': ['In progress'], Resolved: ['In progress', 'Closed'], Closed: [] }),
      deletion: () => Promise.resolve({ reference: 'INC-2026-0009', title: 'VPN injoignable', impacts: [] }),
      remove: (...a) => remove(...a),
    },
    links: { list: () => Promise.resolve([]) },
    comments: { list: () => Promise.resolve({ comments: [] }) },
    attachments: { list: () => Promise.resolve({ enabled: false, items: [] }) },
  },
}))
vi.mock('../usePerimeters', () => ({ default: () => perimeters, perimeterName: () => '' }))

const { default: RecordDetail } = await import('./RecordDetail')
const { incidentConfig } = await import('../../modules/incident-management/config')

const base = { id: 9, reference: 'INC-2026-0009', title: 'VPN injoignable', description: 'Nothing ne passe', impact: 'Medium', urgency: 'Medium',
  ownerType: 'User', ownerId: 'gest', ownerDisplayName: 'Manager', perimeterId: 1, createdByDisplayName: 'U',
  createdAt: '2026-11-30T08:00:00Z', priority: 'P3', occurredAt: '2026-11-30T07:00:00Z' }
beforeEach(() => { record = { ...base, status: 'In progress' }; role = 'Manager'; perimeters = [] })
afterEach(() => { cleanup(); vi.clearAllMocks() })

const renderAt = (config = incidentConfig, props = {}) => render(<MemoryRouter initialEntries={['/incidents/9']}>
  <Routes><Route path="/incidents/:id" element={<RecordDetail config={config} {...props} />} />
    <Route path="/incidents" element={<p>Register</p>} /></Routes>
</MemoryRouter>)
const dialog = name => screen.findByRole('dialog', { name })

it('findings 38, 47: "Resolve…" asks only for the resolution and its code, and blocks as long as they are missing', async () => {
  renderAt()
  const actions = await screen.findByRole('group', { name: 'Record actions' })
  expect(within(actions).getAllByRole('button').map(b => b.textContent)).toEqual(['Resolve…', 'Put on hold…', 'Escalate…'])
  // The first step that moves forward is the main action, placed first; putting on hold, which stops, stays
  // outlined; nothing more for the manager of a single perimeter.
  expect(within(actions).getByRole('button', { name: 'Resolve…' }).className).toBe('btn small')
  expect(within(actions).getByRole('button', { name: 'Put on hold…' }).className).toBe('btn small ghost')
  expect(within(actions).queryByText('⋯ More')).toBeNull()
  fireEvent.click(within(actions).getByRole('button', { name: 'Resolve…' }))
  const box = await dialog('Resolve: INC-2026-0009')
  expect(within(box).getByText('In progress → Resolved')).toBeTruthy()
  expect(within(box).queryByLabelText(/^Impact/)).toBeNull()
  expect(within(box).getByText('To fill in: Resolution, Resolution code.')).toBeTruthy()
  expect(within(box).getByRole('button', { name: 'Resolve' }).disabled).toBe(true)
  fireEvent.change(within(box).getByLabelText(/^Resolution(?! code)/), { target: { value: 'Redémarrage du concentrateur' } })
  fireEvent.change(within(box).getByLabelText(/^Resolution code/), { target: { value: 'Fix applied' } })
  fireEvent.click(within(box).getByRole('button', { name: 'Resolve' }))
  await waitFor(() => expect(update).toHaveBeenCalled())
  const [id, dto, opts] = update.mock.calls[0]
  expect(id).toBe(9)
  expect(dto).toMatchObject({ status: 'Resolved', resolution: 'Redémarrage du concentrateur', resolutionCode: 'Fix applied',
    title: 'VPN injoignable', description: 'Nothing ne passe', occurredAt: '2026-11-30T07:00:00Z', perimeterId: null })
  expect(opts).toBeUndefined()
  expect(await screen.findByText('Status: Resolved.')).toBeTruthy()
})

it('finding 38: "Take on" requires an owner; "Reopen" requires its reason', async () => {
  record = { ...base, status: 'New', ownerId: null, ownerType: null, ownerDisplayName: null }
  renderAt()
  fireEvent.click(await screen.findByRole('button', { name: 'Take on…' }))
  const take = await dialog('Take on: INC-2026-0009')
  expect(within(take).getByText('To fill in: Assigned to.')).toBeTruthy()
  fireEvent.keyDown(window, { key: 'Escape' })
  await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull())
  cleanup()
  record = { ...base, status: 'Resolved', resolution: 'Redémarrage', resolutionCode: 'Fix applied' }
  renderAt()
  fireEvent.click(await screen.findByRole('button', { name: 'Reopen…' }))
  const reopen = await dialog('Reopen: INC-2026-0009')
  expect(within(reopen).getByText('To fill in: Reopening reason.')).toBeTruthy()
  expect(within(reopen).queryByLabelText(/^Resolution/)).toBeNull()
})

it('finding 41: the information reads by blocks; "Edit" sends only the block, onto the most recent record', async () => {
  renderAt()
  const description = (await screen.findByRole('heading', { name: 'Description' })).closest('section')
  expect(within(description).getByText('Nothing ne passe')).toBeTruthy()
  // The title is the page's: it is not repeated in the block.
  expect(within(description).queryByText('VPN injoignable')).toBeNull()
  expect(screen.queryByRole('heading', { name: 'Resolution' })).toBeNull()
  expect(screen.queryByLabelText(/^Impact/)).toBeNull()
  fireEvent.click(screen.getByRole('button', { name: 'Edit: Classification' }))
  fireEvent.change(screen.getByLabelText(/^Category/), { target: { value: 'Network' } })
  expect(screen.getByText('Unsaved changes.')).toBeTruthy()
  // One block at a time: the others offer "Edit" again only after confirmation.
  record = { ...record, description: 'Nothing ne passe since 9 h' }
  fireEvent.click(screen.getByRole('button', { name: 'Save' }))
  await waitFor(() => expect(update).toHaveBeenCalled())
  expect(update.mock.calls[0][1]).toMatchObject({ category: 'Network', status: 'In progress', description: 'Nothing ne passe' })
  expect(await screen.findByText('Changes saved.')).toBeTruthy()
})

it('finding 39: leaving a changed block asks for confirmation; cancelling keeps the input', async () => {
  renderAt()
  fireEvent.click(await screen.findByRole('button', { name: 'Edit: Classification' }))
  fireEvent.change(screen.getByLabelText(/^Category/), { target: { value: 'Network' } })
  fireEvent.click(screen.getByRole('button', { name: 'Edit: Description' }))
  let box = await screen.findByRole('alertdialog', { name: 'Discard the changes of this block?' })
  fireEvent.click(within(box).getByRole('button', { name: 'Cancel' }))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
  expect(screen.getByLabelText(/^Category/).value).toBe('Network')
  fireEvent.click(screen.getByRole('button', { name: 'Cancel' }))
  box = await screen.findByRole('alertdialog', { name: 'Discard the changes of this block?' })
  fireEvent.click(within(box).getByRole('button', { name: 'Discard' }))
  await waitFor(() => expect(screen.queryByLabelText(/^Category/)).toBeNull())
  expect(update).not.toHaveBeenCalled()
})

it('finding 48: the forced transition is in "⋯ More", for the Admin, with a mandatory reason', async () => {
  role = 'Admin'
  renderAt()
  fireEvent.click(await screen.findByText('⋯ More'))
  fireEvent.click(screen.getByRole('button', { name: 'Force a transition…' }))
  const box = await dialog('Force a transition: INC-2026-0009')
  const confirm = within(box).getByRole('button', { name: 'Force the transition' })
  expect(confirm.className).toBe('btn danger')
  expect(within(box).getAllByRole('option').map(o => o.textContent)).toEqual(['—', 'New', 'Closed'])
  fireEvent.change(within(box).getByLabelText('Target status'), { target: { value: 'New' } })
  expect(confirm.disabled).toBe(true)
  fireEvent.change(within(box).getByLabelText(/^Reason for the forced transition/), { target: { value: 'Erreur de saisie' } })
  fireEvent.click(confirm)
  await waitFor(() => expect(update).toHaveBeenCalled())
  expect(update.mock.calls[0][1].status).toBe('New')
  expect(update.mock.calls[0][2]).toEqual({ force: true, reason: 'Erreur de saisie' })
})

it('finding 48: a manager has neither forced transition nor deletion; one with several perimeters changes the perimeter', async () => {
  perimeters = [{ id: 1, name: 'Siège', role: 'Manager' }, { id: 2, name: 'Usine', role: 'Manager' }]
  renderAt()
  fireEvent.click(await screen.findByText('⋯ More'))
  const more = screen.getByRole('group', { name: 'Other actions' })
  expect(within(more).getAllByRole('button').map(b => b.textContent)).toEqual(['Change perimeter…'])
  fireEvent.click(within(more).getByRole('button', { name: 'Change perimeter…' }))
  const box = await dialog('Change INC-2026-0009 to another perimeter')
  fireEvent.change(within(box).getByRole('combobox'), { target: { value: '2' } })
  fireEvent.click(within(box).getByRole('button', { name: 'Move' }))
  await waitFor(() => expect(update.mock.calls[0][1]).toMatchObject({ perimeterId: 2, status: 'In progress' }))
})

it('SOC-14: the Admin deletes from "⋯ More", after the deletion dialog', async () => {
  role = 'Admin'
  renderAt()
  fireEvent.click(await screen.findByText('⋯ More'))
  fireEvent.click(screen.getByRole('button', { name: 'Delete…' }))
  fireEvent.click(await screen.findByRole('button', { name: 'Delete permanently' }))
  await waitFor(() => expect(remove).toHaveBeenCalledWith(9))
  expect(await screen.findByText('Register')).toBeTruthy()
})

it('SOC-15: a user reads a closed incident without being able to edit it', async () => {
  role = 'User'
  record = { ...base, status: 'Closed', resolution: 'Redémarrage', resolutionCode: 'Fix applied' }
  renderAt()
  expect(await screen.findByText('Record closed: only a manager changes it.')).toBeTruthy()
  expect(screen.queryByRole('button', { name: /^Modifier/ })).toBeNull()
  expect(screen.getByText('Redémarrage')).toBeTruthy()
})

it('finding 50: the context column goes with the information', async () => {
  renderAt(incidentConfig, { aside: r => <p>Similar cases à {r.reference}</p> })
  const aside = await screen.findByRole('complementary', { name: 'Context' })
  expect(within(aside).getByText('Similar cases à INC-2026-0009')).toBeTruthy()
  expect(aside.parentElement.className).toBe('record-layout has-aside')
})

it('finding 50: with the context column, the information is hidden on another tab', async () => {
  renderAt(incidentConfig, { aside: () => <p>Similar cases</p>, tab: { label: 'Analyse', render: () => <p>L’analyse</p> } })
  const layout = (await screen.findByRole('complementary', { name: 'Context' })).parentElement
  expect(layout.hidden).toBe(false)
  fireEvent.click(screen.getByRole('tab', { name: 'Analyse' }))
  expect(await screen.findByText('L’analyse')).toBeTruthy()
  expect(layout.hidden).toBe(true)
  // In a browser, the grid of .record-layout.has-aside won over hidden: the information stayed
  // displayed above the tab. jsdom hides any hidden element whatever the CSS: the sheet must therefore
  // carry the rule that makes hidden take precedence.
  const css = readFileSync(resolve(process.cwd(), 'src/styles.css'), 'utf8')
  expect(css).toMatch(/^\[hidden\] \{ display: none !important; \}$/m)
})

it('findings 58, 60, 70: the record opens on the useful tab, the first present in the list of preferences', async () => {
  const tabs = [{ label: 'Backlog', render: () => <p>Le backlog</p> }, { label: 'Risks', render: () => <p>Les risques</p> }]
  renderAt({ ...incidentConfig, defaultTab: ['Tableau', 'Backlog'] }, { tab: tabs })
  expect(await screen.findByText('Le backlog')).toBeTruthy()
  expect(screen.getByRole('tab', { name: 'Backlog' }).getAttribute('aria-selected')).toBe('true')
  fireEvent.click(screen.getByRole('tab', { name: 'Information' }))
  expect(screen.queryByText('Le backlog')).toBeNull()
  cleanup()
  // Without a preferred tab present: Information.
  renderAt({ ...incidentConfig, defaultTab: 'Tableau' }, { tab: tabs })
  await screen.findByRole('tab', { name: 'Information' })
  expect(screen.getByRole('tab', { name: 'Information' }).getAttribute('aria-selected')).toBe('true')
})

it('finding 59: each header item stays in one piece', async () => {
  // Organisation time zone set: without it, the creation day would follow the machine's (#530).
  setOrganisationTimeZone('Europe/Paris')
  try {
    renderAt({ ...incidentConfig, meta: () => ['Validated by Chef on 01/12/2026 10:00', 'Budget 60,000 €'] })
    await screen.findByRole('heading', { name: 'INC-2026-0009 — VPN injoignable' })
    const items = [...document.querySelectorAll('.page-sub .meta-item')].map(e => e.textContent)
    expect(items).toEqual(['Created by U on 30/11/2026', 'Validated by Chef on 01/12/2026 10:00', 'Budget 60,000 €'])
  } finally {
    setOrganisationTimeZone(null)
  }
})

it("finding 90: the record's tabs follow the ARIA pattern, linked panel, arrow keys", async () => {
  renderAt()
  const infos = await screen.findByRole('tab', { name: 'Information' })
  expect(screen.getByRole('tabpanel', { name: 'Information' }).id).toBe(infos.getAttribute('aria-controls'))
  fireEvent.keyDown(infos, { key: 'ArrowRight' })
  const links = screen.getByRole('tab', { name: 'Links' })
  expect(links.getAttribute('aria-selected')).toBe('true')
  expect(document.activeElement).toBe(links)
  expect(screen.getByRole('tabpanel', { name: 'Links' })).toBeTruthy()
})

