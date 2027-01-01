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
  expect(await screen.findByText(/Aucun préfixe importé/)).toBeTruthy()
  const file = new File(['Registry,Assignment,Organization Name\nMA-L,001A2B,Fabricant\n'], 'oui.csv', { type: 'text/csv' })
  fireEvent.change(screen.getByLabelText('Fichier oui.csv'), { target: { files: [file] } })
  await waitFor(() => expect(importOui).toHaveBeenCalledWith(expect.stringContaining('MA-L,001A2B,Fabricant')))
  expect(await screen.findByRole('status')).toHaveProperty('textContent', expect.stringContaining('2 préfixe(s), 1 ligne(s) écartée(s)'))
})

it('CFG-50 : le gestionnaire voit l’état de la base sans pouvoir importer', async () => {
  role = 'Manager'
  page()
  expect(await screen.findByText('L’import est réservé aux administrateurs.')).toBeTruthy()
  expect(screen.queryByLabelText('Fichier oui.csv')).toBeNull()
})

it('CFG-51 : un utilisateur SNMP v3 porte ses protocoles et ses deux phrases', async () => {
  render(<MemoryRouter initialEntries={['/settings/discovery?tab=credentials']}><DiscoverySettings /></MemoryRouter>)
  fireEvent.click(await screen.findByRole('button', { name: '+ Nouvel identifiant' }))
  fireEvent.change(screen.getByPlaceholderText('Ex. : Communauté SNMP du siège'), { target: { value: 'Utilisateur v3' } })
  fireEvent.change(screen.getByDisplayValue('Communauté SNMP v2c'), { target: { value: 'SnmpV3' } })
  expect(screen.queryByRole('option', { name: /MD5/ })).toBeNull()
  fireEvent.change(screen.getByPlaceholderText('svc-snmp'), { target: { value: 'svc-snmp' } })
  const [auth, priv] = document.querySelectorAll('input[type=password]')
  fireEvent.change(auth, { target: { value: 'phrase-auth' } })
  fireEvent.change(priv, { target: { value: 'phrase-priv' } })
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
  await waitFor(() => expect(createCredential).toHaveBeenCalledWith(expect.objectContaining({
    credentialType: 'SnmpV3', username: 'svc-snmp', authProtocol: 'SHA256', privProtocol: 'AES', secret: 'phrase-auth', privacySecret: 'phrase-priv' })))
})

it('CFG-52 : un compte SSH par clé privée n’envoie pas de mot de passe', async () => {
  render(<MemoryRouter initialEntries={['/settings/discovery?tab=credentials']}><DiscoverySettings /></MemoryRouter>)
  fireEvent.click(await screen.findByRole('button', { name: '+ Nouvel identifiant' }))
  fireEvent.change(screen.getByPlaceholderText('Ex. : Communauté SNMP du siège'), { target: { value: 'Inventaire' } })
  fireEvent.change(screen.getByDisplayValue('Communauté SNMP v2c'), { target: { value: 'Ssh' } })
  fireEvent.change(screen.getByPlaceholderText('svc-inventaire'), { target: { value: 'svc-inventaire' } })
  fireEvent.change(screen.getByLabelText('Authentification SSH'), { target: { value: 'key' } })
  fireEvent.change(screen.getByLabelText('Clé privée'), { target: { value: '-----BEGIN OPENSSH PRIVATE KEY-----\nx' } })
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
  await waitFor(() => expect(createCredential).toHaveBeenCalledWith(expect.objectContaining({
    credentialType: 'Ssh', username: 'svc-inventaire', secret: null, privateKey: expect.stringContaining('OPENSSH') })))
})

it('CFG-53 : l’Admin accepte une clé d’hôte changée', async () => {
  render(<MemoryRouter initialEntries={['/settings/discovery?tab=ssh']}><DiscoverySettings /></MemoryRouter>)
  expect(await screen.findByText('Clé changée')).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Accepter la nouvelle clé' }))
  // F15, constat 92 : la boîte commune rappelle de vérifier l'empreinte avant d'accepter.
  const dialog = await screen.findByRole('alertdialog', { name: /^Accepter la nouvelle clé de / })
  expect(dialog.textContent).toContain('Vérifiez d’abord son empreinte sur le serveur (ssh-keygen -lf).')
  fireEvent.click(within(dialog).getByRole('button', { name: 'Accepter' }))
  await waitFor(() => expect(acceptKey).toHaveBeenCalledWith(7))
})

it('CMA-08 : une tâche de scan porte l’option « Analyser avec la CMDB assistée » quand elle est activée', async () => {
  resetFeatures()
  render(<MemoryRouter initialEntries={['/settings/discovery']}><DiscoverySettings /></MemoryRouter>)
  fireEvent.click(await screen.findByText('Créer une première tâche'))
  fireEvent.change(screen.getByPlaceholderText('Ex. : Réseau du siège'), { target: { value: 'Réseau du siège' } })
  fireEvent.click(await screen.findByLabelText('Analyser avec la CMDB assistée'))
  fireEvent.click(screen.getByText('Enregistrer'))
  await waitFor(() => expect(createJob).toHaveBeenCalled())
  expect(createJob.mock.calls[0][0]).toMatchObject({ name: 'Réseau du siège', assistedCmdb: true })
})

it('CMA-12 : l’aide au sas coupée par l’Admin, l’option n’est plus offerte', async () => {
  resetFeatures()
  stagingHelp = false
  render(<MemoryRouter initialEntries={['/settings/discovery']}><DiscoverySettings /></MemoryRouter>)
  fireEvent.click(await screen.findByText('+ Nouvelle tâche de scan'))
  await waitFor(() => expect(screen.queryByLabelText('Analyser avec la CMDB assistée')).toBeNull())
  // Le temps que les réglages arrivent : l'option ne revient pas.
  await new Promise(r => setTimeout(r, 50))
  expect(screen.queryByLabelText('Analyser avec la CMDB assistée')).toBeNull()
})

it('CFG-46 : le gestionnaire ne crée que des scans sans identifiant du coffre', async () => {
  role = 'Manager'
  credentialItems = [{ id: 3, name: 'SSH du siège', credentialType: 'Ssh', perimeterId: 1 }]
  render(<MemoryRouter initialEntries={['/settings/discovery']}><DiscoverySettings /></MemoryRouter>)
  fireEvent.click(await screen.findByText('Créer une première tâche'))
  const types = within(screen.getByLabelText('Type de scan *')).getAllByRole('option').map(o => o.value)
  expect(types).toEqual(['IpSweep', 'ActiveDirectory'])
  expect(screen.getByText(/sont créés par l’Admin/)).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Type de scan *'), { target: { value: 'ActiveDirectory' } })
  // L'annuaire passe par le compte de service de l'API : pas de choix d'identifiant.
  expect(screen.queryByLabelText(/Identifiant du coffre/)).toBeNull()
})

it('CFG-46 : une tâche avec identifiant du coffre garde sa cible, son port et son identifiant pour le gestionnaire', async () => {
  role = 'Manager'
  credentialItems = [{ id: 3, name: 'SSH du siège', credentialType: 'Ssh', perimeterId: 1 }]
  jobs = [{ id: 9, perimeterId: 1, name: 'Inventaire SSH', scanType: 'Ssh', targetRange: '10.0.0.0/24', portList: '', credentialId: 3,
    credential: { id: 3, name: 'SSH du siège', credentialType: 'Ssh' }, frequencyHours: 24, isActive: true, lastStatus: 'Réussie' }]
  render(<MemoryRouter initialEntries={['/settings/discovery']}><DiscoverySettings /></MemoryRouter>)
  fireEvent.click(await screen.findByRole('button', { name: /Modifier/ }))
  expect(screen.getByLabelText('Type de scan *').disabled).toBe(true)
  expect(screen.getByLabelText('Cible *').disabled).toBe(true)
  expect(screen.getByLabelText('Port SSH').disabled).toBe(true)
  expect(screen.getByLabelText(/Identifiant du coffre/).disabled).toBe(true)
  expect(screen.getByText(/fixés par l’Admin/)).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Fréquence (heures)'), { target: { value: '0' } })
  fireEvent.click(screen.getByText('Enregistrer'))
  await waitFor(() => expect(updateJob).toHaveBeenCalled())
  expect(updateJob.mock.calls[0]).toEqual([9, expect.objectContaining({ targetRange: '10.0.0.0/24', credentialId: 3, frequencyHours: 0 })])
})

// Audit de design, A49 : liste vide, un seul bouton plein pour créer — celui de l'état vide.
it('A49 : sans tâche, seul l’état vide propose de créer ; avec des tâches, le bouton de la barre revient', async () => {
  jobs = []
  const { unmount } = render(<MemoryRouter initialEntries={['/settings/discovery']}><DiscoverySettings /></MemoryRouter>)
  expect(await screen.findByRole('button', { name: 'Créer une première tâche' })).toBeTruthy()
  expect(screen.queryByText('+ Nouvelle tâche de scan')).toBeNull()
  unmount()
  jobs = [{ id: 1, name: 'Siège', type: 'IpSweep', target: '10.0.0.0/24', enabled: true, lastStatus: 'Jamais lancée', perimeterId: 1 }]
  try {
    render(<MemoryRouter initialEntries={['/settings/discovery']}><DiscoverySettings /></MemoryRouter>)
    expect(await screen.findByText('+ Nouvelle tâche de scan')).toBeTruthy()
    expect(screen.queryByRole('button', { name: 'Créer une première tâche' })).toBeNull()
  } finally { jobs = [] }
})

it('CFG-57 : l’aide de l’inventaire WinRM dit les droits du compte', async () => {
  render(<MemoryRouter initialEntries={['/settings/discovery']}><DiscoverySettings /></MemoryRouter>)
  fireEvent.click(await screen.findByText('Créer une première tâche'))
  fireEvent.change(screen.getByDisplayValue('Balayage IP'), { target: { value: 'WinRm' } })
  const help = screen.getByText(/WS-Management sur HTTPS/).textContent
  expect(help).toContain('« Remote Management Users » et autorisé à lire WMI')
  expect(help).toContain('Logiciels et services actifs : en général, compte administrateur de l’hôte.')
})

it('CFG-57 : une tâche réussie dit que l’inventaire est partiel', async () => {
  jobs = [{ id: 4, name: 'Windows du siège', scanType: 'WinRm', targetRange: '10.0.0.0/24', perimeterId: 1, isActive: true, frequencyHours: 24,
    lastStatus: 'Réussie', lastRunAt: '2027-01-01T08:00:00Z', lastFoundCount: 3, lastError: 'Inventaire partiel de 2 hôte(s) WinRM.' }]
  render(<MemoryRouter initialEntries={['/settings/discovery']}><DiscoverySettings /></MemoryRouter>)
  expect(await screen.findByText('Inventaire partiel de 2 hôte(s) WinRM.')).toBeTruthy()
  expect(screen.getByText('Réussie')).toBeTruthy()
})
