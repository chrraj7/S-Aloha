import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import DiscoverySettings from './DiscoverySettings'

const createToken = vi.fn(() => Promise.resolve({ token: 'sae_secret-unique', detail: { id: 3 } }))
const revoke = vi.fn(() => Promise.resolve(null))
const approve = vi.fn(() => Promise.resolve([]))
const setInterval = vi.fn(() => Promise.resolve({ id: 1, intervalHours: 12 }))

vi.mock('../../../api', () => ({
  getUser: () => ({ role: 'User' }),
  api: {
    features: () => Promise.resolve([]),
    perimeters: { mine: () => Promise.resolve([{ id: 1, name: 'Siège', role: 'Manager' }]) },
    discovery: {
      jobs: { list: () => Promise.resolve([]) },
      agents: {
        tokens: () => Promise.resolve([{ id: 2, perimeterId: 1, name: 'Postes du siège', expiresAt: '2026-12-12T10:00:00Z', maxUses: 100, uses: 4,
          createdBy: 'Chef', state: 'Actif' }]),
        list: () => Promise.resolve({ apiVersion: '1.1.0', perimeters: [{ id: 1, name: 'Siège', intervalHours: 24 }], agents: [
          { id: 9, perimeterId: 1, hostname: 'pc-compta.corp.local', operatingSystem: 'Windows 11 Pro', agentVersion: '1.0.0',
            lastReportAt: '2026-10-01T08:00:00Z', asset: { id: 41, status: 'À rapprocher', hostname: 'pc-compta.corp.local' },
            followUp: 'Silencieux depuis 65 jours', revokedAt: null },
          { id: 10, perimeterId: 1, hostname: 'srv-fichiers', operatingSystem: 'Windows Server 2025', agentVersion: '1.1.0', lastReportAt: null,
            asset: null, pendingSince: '2026-12-31T10:00:00Z', followUp: 'En attente d’accord : nom déjà connu du périmètre', revokedAt: null },
          { id: 11, perimeterId: 1, hostname: 'srv-impression', operatingSystem: 'Windows Server 2025', agentVersion: '1.1.0', lastReportAt: null,
            asset: null, pendingSince: '2026-12-31T10:05:00Z', followUp: 'En attente d’accord : nom déjà connu du périmètre', revokedAt: null }] }),
        createToken: (...a) => createToken(...a),
        revokeToken: () => Promise.resolve({}),
        revoke: (...a) => revoke(...a),
        approve: (...a) => approve(...a),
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
  expect(await screen.findByText('Postes du siège')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Nom du jeton'), { target: { value: 'Portables' } })
  fireEvent.click(screen.getByRole('button', { name: 'Créer un jeton' }))
  await waitFor(() => expect(createToken).toHaveBeenCalledWith({ name: 'Portables', validityDays: 7, maxUses: 100, perimeterId: 1 }))
  expect((await screen.findByTestId('agent-token')).textContent).toBe('sae_secret-unique')
  fireEvent.click(screen.getByRole('button', { name: 'J’ai copié le jeton' }))
  expect(screen.queryByTestId('agent-token')).toBeNull()
})

it('CFG-62 : un agent silencieux est signalé et se révoque après confirmation', async () => {
  page()
  const row = (await screen.findByText('pc-compta.corp.local', { selector: 'b' })).closest('tr')
  expect(within(row).getByText('Silencieux depuis 65 jours')).toBeTruthy()
  fireEvent.click(within(row).getByRole('button', { name: 'Révoquer' }))
  fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Révoquer' }))
  await waitFor(() => expect(revoke).toHaveBeenCalledWith(9))
})

it('CFG-61 : la fréquence d’envoi se règle par périmètre', async () => {
  page()
  const field = await screen.findByLabelText('Intervalle (heures)')
  fireEvent.change(field, { target: { value: '12' } })
  fireEvent.blur(field)
  await waitFor(() => expect(setInterval).toHaveBeenCalledWith(1, 12))
})

it('CFG-59 : une identité en attente s’accorde ou se refuse après confirmation, une à une ou toutes ensemble', async () => {
  page()
  const row = (await screen.findByText('srv-fichiers', { selector: 'b' })).closest('tr')
  expect(within(row).getByText('En attente d’accord')).toBeTruthy()
  expect(within(row).queryByRole('button', { name: 'Révoquer' })).toBeNull()

  fireEvent.click(within(row).getByRole('button', { name: 'Accorder' }))
  fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Accorder' }))
  await waitFor(() => expect(approve).toHaveBeenCalledWith([10]))

  fireEvent.click(within((await screen.findByText('srv-impression', { selector: 'b' })).closest('tr')).getByRole('button', { name: 'Refuser' }))
  fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Refuser' }))
  await waitFor(() => expect(revoke).toHaveBeenCalledWith(11))

  fireEvent.click(await screen.findByRole('button', { name: 'Accorder les 2 agents en attente' }))
  fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Accorder' }))
  await waitFor(() => expect(approve).toHaveBeenCalledWith([10, 11]))
})
