import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import DiscoverySettings from './DiscoverySettings'
import { dateTimeFr } from '../../../core/fields'

const createToken = vi.fn(() => Promise.resolve({ token: 'sae_secret-unique', detail: { id: 3 } }))
const revoke = vi.fn(() => Promise.resolve(null))
const approve = vi.fn(() => Promise.resolve([]))
let agents = null   // liste d'agents propre au test, sinon celle par défaut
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
        list: () => Promise.resolve({ apiVersion: '1.1.0', perimeters: [{ id: 1, name: 'Siège', intervalHours: 24 }], agents: agents ?? [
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
afterEach(() => { cleanup(); vi.clearAllMocks(); agents = null })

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

const waiting = (id, hostname, perimeterId = 1) => ({ id, perimeterId, hostname, operatingSystem: 'Windows 11 Pro', agentVersion: '1.1.0',
  lastReportAt: null, asset: null, pendingSince: '2026-12-31T10:00:00Z', followUp: 'En attente d’accord : nom déjà connu du périmètre', revokedAt: null })
const approveAll = async name => {
  fireEvent.click(await screen.findByRole('button', { name }))
  fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Accorder' }))
}

it('CFG-59 : l’accord groupé laisse à l’accord une à une les identités en attente sous un même nom court d’un périmètre', async () => {
  agents = [waiting(20, 'srv-a'), waiting(21, 'SRV-A.corp.local'), waiting(22, 'srv-b'), waiting(23, 'srv-c'), waiting(24, 'srv-a', 2)]
  page()
  expect((await screen.findByRole('note')).textContent).toContain('2 identités en attente partagent un même nom dans leur périmètre (srv-a, SRV-A.corp.local)')
  await approveAll('Accorder les 3 agents en attente')
  await waitFor(() => expect(approve).toHaveBeenCalledWith([22, 23, 24]))
  expect(approve).toHaveBeenCalledTimes(1)
})

it('CFG-59 : des noms tous différents s’accordent ensemble, sans avertissement', async () => {
  agents = [waiting(30, 'pc-1'), waiting(31, 'pc-2'), waiting(32, 'pc-3')]
  page()
  await approveAll('Accorder les 3 agents en attente')
  await waitFor(() => expect(approve).toHaveBeenCalledWith([30, 31, 32]))
  expect(screen.queryByRole('note')).toBeNull()
})

it('CFG-59 : plus de 500 identités en attente s’accordent par lots de 500 au plus', async () => {
  agents = Array.from({ length: 1201 }, (_, i) => waiting(1000 + i, `pc-${i}`))
  page()
  await approveAll('Accorder les 1201 agents en attente')
  await waitFor(() => expect(approve).toHaveBeenCalledTimes(3))
  expect(approve.mock.calls.map(c => c[0].length)).toEqual([500, 500, 201])
  expect(approve.mock.calls.flatMap(c => c[0])).toEqual(agents.map(a => a.id))
})

// #990 : l'avis de sécurité demande de relire les révocations ; la liste rendait déjà leur date et leur cause, l'écran
// n'affichait que « Révoqué ».
it('CFG-62 : le suivi dit quand et par qui un agent a été révoqué, remplacé ou accordé, et quand il s’est enrôlé', async () => {
  const base = { perimeterId: 1, operatingSystem: 'Windows 11 Pro', agentVersion: '1.1.0', lastReportAt: null, asset: null, pendingSince: null }
  agents = [
    { ...base, id: 21, hostname: 'pc-revoque', enrolledAt: '2026-12-01T08:00:00Z', revokedAt: '2027-01-01T05:39:00Z', revokedBy: 'Alice Admin' },
    { ...base, id: 22, hostname: 'pc-remplace', enrolledAt: '2026-12-02T08:00:00Z', revokedAt: '2027-01-01T06:10:00Z', revokedBy: 'Réenrôlement' },
    { ...base, id: 23, hostname: 'pc-accorde', enrolledAt: '2027-01-01T06:05:00Z', revokedAt: null, approvedAt: '2027-01-01T06:10:00Z', approvedBy: 'Chef' },
    { ...base, id: 24, hostname: 'pc-actif', enrolledAt: '2026-11-20T08:00:00Z', revokedAt: null },
  ]
  page()
  const row = async name => (await screen.findByText(name, { selector: 'b' })).closest('tr')

  const revoked = await row('pc-revoque')
  expect(within(revoked).getByText('Révoqué')).toBeTruthy()
  expect(within(revoked).getByText(`Révoqué le ${dateTimeFr('2027-01-01T05:39:00Z')}, par Alice Admin`)).toBeTruthy()
  expect(within(revoked).getByText(`Enrôlé le ${dateTimeFr('2026-12-01T08:00:00Z')}`)).toBeTruthy()

  const replaced = await row('pc-remplace')
  expect(within(replaced).getByText(`Révoqué le ${dateTimeFr('2027-01-01T06:10:00Z')}, remplacé par un réenrôlement`)).toBeTruthy()
  expect(within(replaced).queryByText(/par Réenrôlement/)).toBeNull()

  const approved = await row('pc-accorde')
  expect(within(approved).getByText('Actif')).toBeTruthy()
  expect(within(approved).getByText(`Accordé le ${dateTimeFr('2027-01-01T06:10:00Z')}, par Chef`)).toBeTruthy()

  // Témoin : un agent actif jamais soumis à accord ne porte ni accord ni révocation, seulement son enrôlement.
  const active = await row('pc-actif')
  expect(within(active).queryByText(/Accordé|Révoqué/)).toBeNull()
  expect(within(active).getByText(`Enrôlé le ${dateTimeFr('2026-11-20T08:00:00Z')}`)).toBeTruthy()
})
