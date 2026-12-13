import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import DiscoverySettings from './DiscoverySettings'
import { resetFeatures } from '../../../core/features'

let role = 'Admin'
let stagingHelp = true
const importOui = vi.fn(() => Promise.resolve({ imported: 2, skipped: 1 }))
const createCredential = vi.fn(() => Promise.resolve({}))
const acceptKey = vi.fn(() => Promise.resolve({}))
const createJob = vi.fn(() => Promise.resolve({}))
const updateJob = vi.fn(() => Promise.resolve({}))
let jobs = []
let credentialItems = []
vi.mock('../../../api', () => ({
  getUser: () => ({ role }),
  api: {
    features: () => Promise.resolve(['assisted-cmdb']),
    assistedCmdb: { settings: () => Promise.resolve({ tasks: ['rename'], maxItems: 500, stagingHelp }) },
    perimeters: { mine: () => Promise.resolve([{ id: 1, name: 'Siège' }]), list: () => Promise.resolve([{ id: 1, name: 'Siège' }]) },
    discovery: {
      jobs: { list: () => Promise.resolve(jobs), create: (...a) => createJob(...a), update: (...a) => updateJob(...a) },
      macVendors: { get: () => Promise.resolve({ count: 0, lastImport: null }), import: (...a) => importOui(...a) },
      credentials: { list: () => Promise.resolve({ vaultConfigured: true, items: credentialItems }), create: (...a) => createCredential(...a) },
      sshHostKeys: {
        list: () => Promise.resolve([{ id: 7, host: '10.0.0.5', port: 22, algorithm: 'ssh-ed25519', fingerprint: 'AAAA', changed: true,
          pendingAlgorithm: 'ssh-ed25519', pendingFingerprint: 'BBBB', pendingSeenAt: '2026-10-19T08:00:00Z', lastSeenAt: '2026-10-18T08:00:00Z' }]),
        accept: (...a) => acceptKey(...a), forget: () => Promise.resolve(null)
      }
    }
  }
}))
afterEach(() => { cleanup(); vi.clearAllMocks(); role = 'Admin'; stagingHelp = true; jobs = []; credentialItems = [] })

const page = () => render(<MemoryRouter initialEntries={['/settings/discovery?tab=oui']}><DiscoverySettings /></MemoryRouter>)

it('CFG-50 : l’Admin importe le registre OUI de l’IEEE', async () => {
  page()
  expect(await screen.findByText(/No prefix imported/)).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Import oui.csv' })).toBeTruthy()
  const file = new File(['Registry,Assignment,Organization Name\nMA-L,001A2B,Fabricant\n'], 'oui.csv', { type: 'text/csv' })
  fireEvent.change(screen.getByLabelText('oui.csv file'), { target: { files: [file] } })
  await waitFor(() => expect(importOui).toHaveBeenCalledWith(expect.stringContaining('MA-L,001A2B,Fabricant')))
  expect(await screen.findByRole('status')).toHaveProperty('textContent', expect.stringContaining('2 prefix(es), 1 line(s) discarded'))
})

it('CFG-50 : le gestionnaire voit l’état de la base sans pouvoir importer', async () => {
  role = 'Manager'
  page()
  expect(await screen.findByText('Import is reserved for administrators.')).toBeTruthy()
  expect(screen.queryByLabelText('oui.csv file')).toBeNull()
})

it('CFG-51 : un utilisateur SNMP v3 porte ses protocoles et ses deux phrases', async () => {
  render(<MemoryRouter initialEntries={['/settings/discovery?tab=credentials']}><DiscoverySettings /></MemoryRouter>)
  fireEvent.click(await screen.findByRole('button', { name: '+ New credential' }))
  fireEvent.change(screen.getByPlaceholderText('E.g.: Head office SNMP community'), { target: { value: 'User v3' } })
  fireEvent.change(screen.getByDisplayValue('SNMP v2c community'), { target: { value: 'SnmpV3' } })
  expect(screen.queryByRole('option', { name: /MD5/ })).toBeNull()
  fireEvent.change(screen.getByPlaceholderText('svc-snmp'), { target: { value: 'svc-snmp' } })
  const [auth, priv] = document.querySelectorAll('input[type=password]')
  fireEvent.change(auth, { target: { value: 'phrase-auth' } })
  fireEvent.change(priv, { target: { value: 'phrase-priv' } })
  fireEvent.click(screen.getByRole('button', { name: 'Save' }))
  await waitFor(() => expect(createCredential).toHaveBeenCalledWith(expect.objectContaining({
    credentialType: 'SnmpV3', username: 'svc-snmp', authProtocol: 'SHA256', privProtocol: 'AES', secret: 'phrase-auth', privacySecret: 'phrase-priv' })))
})

it('CFG-52 : un compte SSH par clé privée n’envoie pas de mot de passe', async () => {
  render(<MemoryRouter initialEntries={['/settings/discovery?tab=credentials']}><DiscoverySettings /></MemoryRouter>)
  fireEvent.click(await screen.findByRole('button', { name: '+ New credential' }))
  fireEvent.change(screen.getByPlaceholderText('E.g.: Head office SNMP community'), { target: { value: 'Inventory' } })
  fireEvent.change(screen.getByDisplayValue('SNMP v2c community'), { target: { value: 'Ssh' } })
  fireEvent.change(screen.getByPlaceholderText('svc-inventory'), { target: { value: 'svc-inventory' } })
  fireEvent.change(screen.getByLabelText('SSH authentication'), { target: { value: 'key' } })
  fireEvent.change(screen.getByLabelText('Private key'), { target: { value: '-----BEGIN OPENSSH PRIVATE KEY-----\nx' } })
  fireEvent.click(screen.getByRole('button', { name: 'Save' }))
  await waitFor(() => expect(createCredential).toHaveBeenCalledWith(expect.objectContaining({
    credentialType: 'Ssh', username: 'svc-inventory', secret: null, privateKey: expect.stringContaining('OPENSSH') })))
})

it('CFG-53 : l’Admin accepte une clé d’hôte changée', async () => {
  render(<MemoryRouter initialEntries={['/settings/discovery?tab=ssh']}><DiscoverySettings /></MemoryRouter>)
  expect(await screen.findByText('Key changed')).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Accept the new key' }))
  // F15, constat 92 : la boîte commune rappelle de vérifier l'empreinte avant d'accepter.
  const dialog = await screen.findByRole('alertdialog', { name: /^Accept the new key of / })
  expect(dialog.textContent).toContain('First check its fingerprint on the server (ssh-keygen -lf).')
  fireEvent.click(within(dialog).getByRole('button', { name: 'Accept' }))
  await waitFor(() => expect(acceptKey).toHaveBeenCalledWith(7))
})

it('CMA-08 : une tâche de scan porte l’option « Analyser avec la Assisted CMDB » quand elle est activée', async () => {
  resetFeatures()
  render(<MemoryRouter initialEntries={['/settings/discovery']}><DiscoverySettings /></MemoryRouter>)
  fireEvent.click(await screen.findByText('Create a first job'))
  fireEvent.change(screen.getByPlaceholderText('E.g.: Head office network'), { target: { value: 'Réseau du siège' } })
  fireEvent.click(await screen.findByLabelText('Analyse with the Assisted CMDB'))
  fireEvent.click(screen.getByText('Save'))
  await waitFor(() => expect(createJob).toHaveBeenCalled())
  expect(createJob.mock.calls[0][0]).toMatchObject({ name: 'Réseau du siège', assistedCmdb: true })
})

it('CMA-12 : l’aide au sas coupée par l’Admin, l’option n’est plus offerte', async () => {
  resetFeatures()
  stagingHelp = false
  render(<MemoryRouter initialEntries={['/settings/discovery']}><DiscoverySettings /></MemoryRouter>)
  fireEvent.click(await screen.findByText('+ New scan job'))
  await waitFor(() => expect(screen.queryByLabelText('Analyse with the Assisted CMDB')).toBeNull())
  // Le temps que les réglages arrivent : l'option ne revient pas.
  await new Promise(r => setTimeout(r, 50))
  expect(screen.queryByLabelText('Analyse with the Assisted CMDB')).toBeNull()
})

it('CFG-46 : le gestionnaire ne crée que des scans sans identifiant du coffre', async () => {
  role = 'Manager'
  credentialItems = [{ id: 3, name: 'SSH du siège', credentialType: 'Ssh', perimeterId: 1 }]
  render(<MemoryRouter initialEntries={['/settings/discovery']}><DiscoverySettings /></MemoryRouter>)
  fireEvent.click(await screen.findByText('Create a first job'))
  const types = within(screen.getByLabelText('Scan type *')).getAllByRole('option').map(o => o.value)
  expect(types).toEqual(['IpSweep', 'ActiveDirectory'])
  expect(screen.getByText(/are created by the Admin/)).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Scan type *'), { target: { value: 'ActiveDirectory' } })
  // L'annuaire passe par le compte de service de l'API : pas de choix d'identifiant.
  expect(screen.queryByLabelText(/Vault credential/)).toBeNull()
})

it('CFG-46 : une tâche avec identifiant du coffre garde sa cible, son port et son identifiant pour le gestionnaire', async () => {
  role = 'Manager'
  credentialItems = [{ id: 3, name: 'SSH du siège', credentialType: 'Ssh', perimeterId: 1 }]
  jobs = [{ id: 9, perimeterId: 1, name: 'Inventory SSH', scanType: 'Ssh', targetRange: '10.0.0.0/24', portList: '', credentialId: 3,
    credential: { id: 3, name: 'SSH du siège', credentialType: 'Ssh' }, frequencyHours: 24, isActive: true, lastStatus: 'Succeeded' }]
  render(<MemoryRouter initialEntries={['/settings/discovery']}><DiscoverySettings /></MemoryRouter>)
  fireEvent.click(await screen.findByRole('button', { name: /Edit/ }))
  expect(screen.getByLabelText('Scan type *').disabled).toBe(true)
  expect(screen.getByLabelText('Target *').disabled).toBe(true)
  expect(screen.getByLabelText('SSH port').disabled).toBe(true)
  expect(screen.getByLabelText(/Vault credential/).disabled).toBe(true)
  expect(screen.getByText(/set by the Admin/)).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Frequency (hours)'), { target: { value: '0' } })
  fireEvent.click(screen.getByText('Save'))
  await waitFor(() => expect(updateJob).toHaveBeenCalled())
  expect(updateJob.mock.calls[0]).toEqual([9, expect.objectContaining({ targetRange: '10.0.0.0/24', credentialId: 3, frequencyHours: 0 })])
})

// Audit de design, A49 : liste vide, un seul bouton plein pour créer — celui de l'état vide.
it('A49 : sans tâche, seul l’état vide propose de créer ; avec des tâches, le bouton de la barre revient', async () => {
  jobs = []
  const { unmount } = render(<MemoryRouter initialEntries={['/settings/discovery']}><DiscoverySettings /></MemoryRouter>)
  expect(await screen.findByRole('button', { name: 'Create a first job' })).toBeTruthy()
  expect(screen.queryByText('+ New scan job')).toBeNull()
  unmount()
  jobs = [{ id: 1, name: 'Siège', type: 'IpSweep', target: '10.0.0.0/24', enabled: true, lastStatus: 'Never run', perimeterId: 1 }]
  try {
    render(<MemoryRouter initialEntries={['/settings/discovery']}><DiscoverySettings /></MemoryRouter>)
    expect(await screen.findByText('+ New scan job')).toBeTruthy()
    expect(screen.queryByRole('button', { name: 'Create a first job' })).toBeNull()
  } finally { jobs = [] }
})
