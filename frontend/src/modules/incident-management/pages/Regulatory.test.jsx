import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { Regulatory } from './IncidentDetail'

let role = 'Manager'
let mine = []
const major = { id: 7, title: 'Rançongiciel', description: '', impact: 'High', urgency: 'High', status: 'In progress', isSecurity: true, isMajor: false,
  occurredAt: '2026-12-01T06:00:00Z', perimeterId: 1 }
const updateIncident = vi.fn(() => Promise.resolve({}))
const qualify = vi.fn(() => Promise.resolve({ created: ['DRG-2026-0001'], proposeMajor: true }))
vi.mock('../../../api', () => ({
  getUser: () => ({ role }),
  api: {
    incidents: { qualify: (...a) => qualify(...a), get: id => Promise.resolve({ ...major, id }), update: (...a) => updateIncident(...a) },
    regulatoryNotifications: { list: () => Promise.resolve([]) },
    perimeters: { mine: () => Promise.resolve(mine) },
  }
}))
afterEach(() => { cleanup(); vi.clearAllMocks(); role = 'Manager'; mine = [] })

const incident = { id: 7, isSecurity: true, qualifiedAt: null }
const page = (i = incident) => render(<MemoryRouter><Regulatory incident={i} reload={() => {}} /></MemoryRouter>)

it('INC-41, INC-44: a manager qualifies the security incident, major proposed if significant', async () => {
  page()
  const button = await screen.findByRole('button', { name: 'Qualify' })
  expect(button.disabled).toBe(true)
  fireEvent.change(screen.getByLabelText('NIS 2'), { target: { value: 'true' } })
  fireEvent.change(screen.getByLabelText('GDPR'), { target: { value: 'false' } })
  fireEvent.change(screen.getByPlaceholderText('E.g.: no personal data concerned'), { target: { value: 'Aucune donnée' } })
  fireEvent.click(button)
  await waitFor(() => expect(qualify).toHaveBeenCalledWith(7, expect.objectContaining({
    nis2Important: true, personalDataBreach: false, personalDataBreachReason: 'Aucune donnée', awareAt: null })))
  expect((await screen.findByRole('status')).textContent).toContain('DRG-2026-0001')
  expect(screen.getByRole('status').textContent).toContain('major incident')
})

it('INC-40: nothing for an ordinary incident; a User does not qualify', async () => {
  const { container } = page({ id: 8, isSecurity: false })
  expect(container.textContent).toBe('')
  cleanup()
  role = 'User'
  page()
  expect(await screen.findByText(/To be qualified by a manager/)).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Qualify' })).toBeNull()
})

it("PER-06: the role on the incident's perimeter takes precedence over the AD role", async () => {
  // usePerimeters keeps its list for the page session: a fresh module reads it again.
  vi.resetModules()
  const { Regulatory: Fresh } = await import('./IncidentDetail')
  role = 'User'
  mine = [{ id: 2, name: 'Siège', role: 'Manager' }, { id: 3, name: 'Usine', role: 'User' }]
  render(<MemoryRouter><Fresh incident={{ ...incident, perimeterId: 2 }} reload={() => {}} /></MemoryRouter>)
  expect(await screen.findByRole('button', { name: 'Qualify' })).toBeTruthy()
  cleanup()
  role = 'Manager'
  render(<MemoryRouter><Fresh incident={{ ...incident, perimeterId: 3 }} reload={() => {}} /></MemoryRouter>)
  expect(await screen.findByText(/To be qualified by a manager/)).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Qualify' })).toBeNull()
})

it('F15, finding 52: an incident significant in the NIS 2 sense is declared major with a button, without going through the form', async () => {
  const { incidentConfig } = await import('../config')
  const reload = vi.fn()
  const qualified = { id: 7, isSecurity: true, isMajor: false, qualifiedAt: '2026-12-01T08:00:00Z', qualifiedBy: 'Chef', nis2Important: true,
    personalDataBreach: false, personalDataBreachReason: 'Aucune donnée' }
  render(<MemoryRouter><Regulatory incident={qualified} config={incidentConfig} reload={reload} /></MemoryRouter>)
  fireEvent.click(await screen.findByRole('button', { name: 'Declare a major incident' }))
  await waitFor(() => expect(updateIncident).toHaveBeenCalled())
  expect(updateIncident.mock.calls[0][1]).toMatchObject({ isMajor: true, status: 'In progress', title: 'Rançongiciel', occurredAt: '2026-12-01T06:00:00Z' })
  expect(await screen.findByText('Incident declared major.')).toBeTruthy()
  expect(reload).toHaveBeenCalled()
  cleanup()
  // Already major, or for a user: no button.
  render(<MemoryRouter><Regulatory incident={{ ...qualified, isMajor: true }} config={incidentConfig} reload={reload} /></MemoryRouter>)
  await screen.findByText(/Qualified by Chef/)
  expect(screen.queryByRole('button', { name: 'Declare a major incident' })).toBeNull()
})
