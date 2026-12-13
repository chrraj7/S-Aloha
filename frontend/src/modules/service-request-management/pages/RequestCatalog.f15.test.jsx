import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import RequestCatalog from './RequestCatalog'

// F15 work, step 5f (page content audit, findings 34 and 35): the catalogue, front
// door of self-service, as "Request" cards; management reserved for managers.
let role = 'User'
let items
vi.mock('../../../api', () => ({
  getUser: () => ({ role }),
  api: {
    services: { list: () => Promise.resolve([{ id: 1, title: 'Workstations de travail', status: 'In service' }]) },
    requestCatalog: { list: () => Promise.resolve(items), create: vi.fn(), update: vi.fn() },
  },
}))
const model = (id, name, extra = {}) => ({ id, name, description: '', serviceId: null, requiresApproval: true, targetHours: null,
  fulfillmentGroup: 'GRP-SUPPORT', active: true, ...extra })
afterEach(() => { cleanup(); role = 'User' })
const renderCatalog = () => render(<MemoryRouter><RequestCatalog /></MemoryRouter>)

it('finding 34: one card per offered template, with its conditions and "Request" which opens the prefilled request', async () => {
  items = [model(3, 'Clavier', { description: 'Clavier filaire ou sans fil.', serviceId: 1, requiresApproval: false, targetHours: 24 }),
    model(5, 'Access VPN'), model(4, 'Fax', { active: false })]
  renderCatalog()
  const card = (await screen.findByRole('heading', { name: 'Clavier' })).closest('li')
  expect(within(card).getByText('Clavier filaire ou sans fil.')).toBeTruthy()
  expect(within(card).getByText('Workstations de travail')).toBeTruthy()
  expect(within(card).getByText('Pre-approved')).toBeTruthy()
  expect(within(card).getByText('Target time: 24 h')).toBeTruthy()
  expect(within(card).getByRole('link', { name: 'Request: Clavier' }).getAttribute('href')).toBe('/requests?new=1&catalogItemId=3')
  expect(within(screen.getByRole('heading', { name: 'Access VPN' }).closest('li')).getByText('Approval required')).toBeTruthy()
  // Finding 35: neither disabled template nor fulfilment group for the user.
  expect(screen.queryByText('Fax')).toBeNull()
  expect(screen.queryByText('GRP-SUPPORT')).toBeNull()
})

it('finding 34: the search filters the cards; without a result, a free request stays possible', async () => {
  items = [model(3, 'Clavier'), model(5, 'Access VPN', { description: 'Pour le télétravail.' })]
  renderCatalog()
  await screen.findByRole('heading', { name: 'Clavier' })
  fireEvent.change(screen.getByLabelText('Search the catalogue'), { target: { value: 'télétravail' } })
  expect(screen.queryByRole('heading', { name: 'Clavier' })).toBeNull()
  expect(screen.getByRole('heading', { name: 'Access VPN' })).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Search the catalogue'), { target: { value: 'imprimante' } })
  expect(screen.getByText(/No template matches/)).toBeTruthy()
  expect(screen.getByRole('link', { name: 'Make a free request' }).getAttribute('href')).toBe('/requests?new=1')
})

it('finding 35: the manager switches to the management table and back', async () => {
  role = 'Manager'
  items = [model(3, 'Clavier'), model(4, 'Fax', { active: false })]
  renderCatalog()
  fireEvent.click(await screen.findByRole('button', { name: 'Manage the catalogue' }))
  expect(screen.getByRole('heading', { name: 'Manage the request catalogue' })).toBeTruthy()
  const table = screen.getByRole('table')
  expect(within(table).getByText('Fax')).toBeTruthy()
  expect(within(table).getAllByText('GRP-SUPPORT')).toHaveLength(2)
  fireEvent.click(screen.getByRole('button', { name: 'See the catalogue' }))
  expect(screen.getByRole('heading', { name: 'Request catalogue' })).toBeTruthy()
  expect(screen.queryByRole('table')).toBeNull()
})

// Design audit, A16: an empty catalogue leads the manager to its management; the others, to a free request.
it('A16: empty catalogue — "Manage the catalogue" for the manager, a free request for everyone', async () => {
  items = [model(4, 'Fax', { active: false })]
  renderCatalog()
  expect(await screen.findByRole('heading', { name: 'No template offered yet' })).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Manage the catalogue' })).toBeNull()
  expect(screen.getByRole('link', { name: 'Make a free request' }).className).toBe('btn')
  cleanup()
  role = 'Manager'
  renderCatalog()
  await screen.findByRole('heading', { name: 'No template offered yet' })
  // A single "Manage the catalogue", the empty state's, as a filled button; the free request outlined.
  const manage = screen.getAllByRole('button', { name: 'Manage the catalogue' })
  expect(manage).toHaveLength(1)
  expect(manage[0].className).toBe('btn')
  expect(manage[0].closest('.empty-state')).toBeTruthy()
  expect(screen.getByRole('link', { name: 'Make a free request' }).className).toBe('btn ghost')
})
