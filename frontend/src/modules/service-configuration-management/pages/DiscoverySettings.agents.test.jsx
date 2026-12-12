import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import DiscoverySettings from './DiscoverySettings'

const createToken = vi.fn(() => Promise.resolve({ token: 'sae_secret-unique', detail: { id: 3 } }))
const revoke = vi.fn(() => Promise.resolve(null))
const setInterval = vi.fn(() => Promise.resolve({ id: 1, intervalHours: 12 }))

vi.mock('../../../api', () => ({
  getUser: () => ({ role: 'User' }),
  api: {
    features: () => Promise.resolve([]),
    perimeters: { mine: () => Promise.resolve([{ id: 1, name: 'Siège', role: 'Manager' }]) },
    discovery: {
      jobs: { list: () => Promise.resolve([]) },
      agents: {
        tokens: () => Promise.resolve([{ id: 2, perimeterId: 1, name: 'Workstations du siège', expiresAt: '2026-12-12T10:00:00Z', maxUses: 100, uses: 4,
          createdBy: 'Chef', state: 'Active' }]),
        list: () => Promise.resolve({ apiVersion: '1.1.0', perimeters: [{ id: 1, name: 'Siège', intervalHours: 24 }], agents: [
          { id: 9, perimeterId: 1, hostname: 'pc-compta.corp.local', operatingSystem: 'Windows 11 Pro', agentVersion: '1.0.0',
            lastReportAt: '2026-10-01T08:00:00Z', asset: { id: 41, status: 'To reconcile', hostname: 'pc-compta.corp.local' },
            followUp: 'Silencieux since 65 days', revokedAt: null }] }),
        createToken: (...a) => createToken(...a),
        revokeToken: () => Promise.resolve({}),
        revoke: (...a) => revoke(...a),
        setInterval: (...a) => setInterval(...a),
      },
    },
  },
}))
vi.mock('../../../core/useManagesPerimeter', () => ({ default: () => true }))
afterEach(() => { cleanup(); vi.clearAllMocks() })

const page = () => render(<MemoryRouter initialEntries={['/settings/discovery?tab=agents']}><DiscoverySettings /></MemoryRouter>)

it('CFG-58 : le gestionnaire crée un jeton, affiché une seule fois', async () => {
  page()
  expect(await screen.findByText('Workstations du siège')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Token name'), { target: { value: 'Portables' } })
  fireEvent.click(screen.getByRole('button', { name: 'Create a token' }))
  await waitFor(() => expect(createToken).toHaveBeenCalledWith({ name: 'Portables', validityDays: 7, maxUses: 100, perimeterId: 1 }))
  expect((await screen.findByTestId('agent-token')).textContent).toBe('sae_secret-unique')
  fireEvent.click(screen.getByRole('button', { name: 'I have copied the token' }))
  expect(screen.queryByTestId('agent-token')).toBeNull()
})

it('CFG-62 : un agent silencieux est signalé et se révoque après confirmation', async () => {
  page()
  const row = (await screen.findByText('pc-compta.corp.local', { selector: 'b' })).closest('tr')
  expect(within(row).getByText('Silencieux since 65 days')).toBeTruthy()
  fireEvent.click(within(row).getByRole('button', { name: 'Revoke' }))
  fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Revoke' }))
  await waitFor(() => expect(revoke).toHaveBeenCalledWith(9))
})

it('CFG-61 : la fréquence d’envoi se règle par périmètre', async () => {
  page()
  const field = await screen.findByLabelText('Interval (hours)')
  fireEvent.change(field, { target: { value: '12' } })
  fireEvent.blur(field)
  await waitFor(() => expect(setInterval).toHaveBeenCalledWith(1, 12))
})
