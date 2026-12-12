import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import RequestCatalog from './RequestCatalog'

const create = vi.fn(() => Promise.resolve({}))
let role = 'Manager'
vi.mock('../../../api', () => ({
  getUser: () => ({ role }),
  api: {
    services: { list: () => Promise.resolve([{ id: 1, title: 'Workstations de travail', status: 'In service' }]) },
    requestCatalog: {
      list: () => Promise.resolve([
        { id: 3, name: 'Clavier', description: '', serviceId: 1, requiresApproval: false, targetHours: 24, fulfillmentGroup: 'GRP-SUPPORT', active: true },
        { id: 4, name: 'Fax', description: '', serviceId: null, requiresApproval: true, targetHours: null, fulfillmentGroup: null, active: false }]),
      create: (...a) => create(...a), update: vi.fn()
    }
  }
}))

afterEach(() => { cleanup(); create.mockClear(); role = 'Manager' })
// F15, constats 34, 35 : le catalogue est fait de cartes « Demander » ; son tableau de gestion est derrière « Gérer le catalogue ».
const renderCatalog = () => render(<MemoryRouter><RequestCatalog /></MemoryRouter>)

describe('Catalogue de demandes (REQ-20)', () => {
  it('liste les modèles et en crée un', async () => {
    renderCatalog()
    fireEvent.click(await screen.findByRole('button', { name: 'Manage the catalogue' }))
    const table = screen.getByRole('table')
    expect(within(table).getByText('Clavier')).toBeTruthy()
    expect(within(table).getByText('Pre-approved')).toBeTruthy()
    expect(within(table).getByText('Switched off')).toBeTruthy()
    fireEvent.click(screen.getByText('+ New model'))
    fireEvent.change(screen.getByLabelText('Requested item *'), { target: { value: 'Access VPN' } })
    fireEvent.change(screen.getByLabelText('Target time (service hours)'), { target: { value: '8' } })
    fireEvent.click(screen.getByText('Save'))
    await waitFor(() => expect(create).toHaveBeenCalled())
    expect(create.mock.calls[0][0]).toMatchObject({ name: 'Access VPN', targetHours: 8, serviceId: null, requiresApproval: true })
  })

  it('un utilisateur consulte sans modifier', async () => {
    role = 'User'
    renderCatalog()
    expect(await screen.findByText('Clavier')).toBeTruthy()
    expect(screen.queryByText('+ New model')).toBeNull()
    expect(screen.queryByRole('button', { name: 'Manage the catalogue' })).toBeNull()
  })
})
