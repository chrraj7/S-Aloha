import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, useLocation, useNavigate } from 'react-router-dom'
import RecordList from './RecordList'

// NAV-05: "+ New" and Assistance open the register's form through the address.
let role = 'User'
vi.mock('../../api', () => ({ api: {}, getUser: () => ({ username: 'u', displayName: 'U', role }) }))
afterEach(cleanup)

const config = (extra = {}) => ({
  title: 'Incidents', sub: '', statuses: [], columns: [], fields: [], basePath: '/incidents', empty: 'Aucun incident.',
  createLabel: '+ Report an incident', createTitle: 'Report an incident',
  api: { list: () => Promise.resolve([]), create: vi.fn() }, ...extra,
})
const renderAt = (url, c) => render(<MemoryRouter initialEntries={[url]}><RecordList config={c} /></MemoryRouter>)

it('`?new=1` opens the creation form', async () => {
  renderAt('/incidents?new=1', config())
  expect(await screen.findByRole('heading', { name: 'Report an incident' })).toBeTruthy()
  expect(screen.getByRole('button', { name: '← Back to the register' })).toBeTruthy()
})

it('while typing, the form takes the place of the list and its filters', async () => {
  renderAt('/incidents?new=1', config())
  await screen.findByRole('heading', { name: 'Report an incident' })
  expect(screen.queryByRole('table')).toBeNull()
  expect(screen.queryByRole('search')).toBeNull()
  expect(screen.getByRole('heading', { level: 1, name: 'Incidents' })).toBeTruthy()
})

it('without the parameter, the form stays closed', () => {
  renderAt('/incidents', config())
  expect(screen.queryByRole('heading', { name: 'Report an incident' })).toBeNull()
})

it('a restricted register does not open for someone who manages no perimeter', () => {
  role = 'User'
  renderAt('/assessments?new=1', config({ managerOnly: true, createTitle: 'New NIS 2 assessment' }))
  expect(screen.queryByRole('heading', { name: 'New NIS 2 assessment' })).toBeNull()
})

// The form follows the address: it does not stay open above the list when going back to the register.
function Nav() { const go = useNavigate(); const l = useLocation(); return <><button onClick={() => go('/incidents')}>Register</button><output data-testid="where">{l.pathname + l.search}</output></> }
const renderWithNav = (url) => render(<MemoryRouter initialEntries={[url]}><Nav /><RecordList config={config()} /></MemoryRouter>)

it('going back to the register through the menu closes the form', async () => {
  renderWithNav('/incidents?new=1')
  expect(await screen.findByRole('heading', { name: 'Report an incident' })).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Register' }))
  await waitFor(() => expect(screen.queryByRole('heading', { name: 'Report an incident' })).toBeNull())
})

it('"Back to the register" removes the request from the address: the list comes back, the form does not come back on reload', async () => {
  renderWithNav('/incidents?new=1')
  fireEvent.click(await screen.findByRole('button', { name: '← Back to the register' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/incidents'))
  expect(screen.queryByRole('heading', { name: 'Report an incident' })).toBeNull()
  // This test's register is empty: the list comes back in the form of its empty state.
  expect(await screen.findByRole('heading', { name: 'Aucun incident' })).toBeTruthy()
  // The register's button opens the form without touching the address; going back closes it.
  fireEvent.click(screen.getByRole('button', { name: '+ Report an incident' }))
  expect(screen.getByRole('heading', { name: 'Report an incident' })).toBeTruthy()
  expect(screen.queryByRole('heading', { name: 'Aucun incident' })).toBeNull()
  expect(screen.getByTestId('where').textContent).toBe('/incidents')
  fireEvent.click(screen.getByRole('button', { name: '← Back to the register' }))
  expect(await screen.findByRole('heading', { name: 'Aucun incident' })).toBeTruthy()
})
