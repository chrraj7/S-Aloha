import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { resetFeatures } from '../features'

// Chantier F15, étape 2b : la console de l'audit du contenu des pages (constats 1 à 6).
const item = (type, id, reference, title, status) => ({ type, id, reference, title, status })
const empty = {
  role: 'User', username: 'u', myProblems: [], myActions: [], mySlaIncidents: [], myAssignments: [], management: null,
}
const many = (n) => Array.from({ length: n }, (_, i) => item('ci', i + 1, `CI-2026-${String(i + 1).padStart(4, '0')}`, `srv-${i + 1}`, 'Dernière vérification : 01/01/2025'))
const manager = {
  role: 'Manager', username: 'chef', myProblems: [], myActions: [], mySlaIncidents: [], myAssignments: [],
  management: {
    toQualify: [], inAnalysisNoRootCause: [], knownErrorsNoAction: [], overdueActions: [], majorIncidents: [], slaIncidents: [],
    decisions: [], reviewsDue: [], regulatory: [],
    probableOutages: [item('incident', 38, 'INC-2026-0038', '4 incidents ouverts sur Accès distant (VPN)', 'Panne probable depuis 1 h 10')],
    assistedCmdb: { total: 10, tasks: [{ task: 'rename', label: 'Renommer', count: 7 }, { task: 'relate', label: 'Relier', count: 3 }] },
    cisToVerify: many(5),
  },
  totals: { cisToVerify: 214, probableOutages: 1 },
}

let features = []
const get = vi.fn()
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'chef', displayName: 'Chef Projet', role: 'Manager' }),
  api: { console: { get: (...a) => get(...a) }, features: () => Promise.resolve(features) },
}))
vi.mock('../usePerimeters', () => ({ default: () => [] }))

const { default: Console } = await import('./Console')

beforeEach(() => { resetFeatures(); features = []; get.mockReset() })
afterEach(cleanup)
const renderConsole = () => render(<MemoryRouter><Console /></MemoryRouter>)
const tile = label => screen.getByText(label, { selector: '.c-tile-l' }).parentElement.querySelector('.c-tile-n').textContent

it('constat 2 : la console demande cinq lignes par liste, compte les totaux, et « Voir les N » charge tout', async () => {
  get.mockResolvedValue(manager)
  renderConsole()
  await screen.findByText('Relances', { selector: 'h2' })
  expect(get).toHaveBeenCalledWith('', 5)
  expect(tile('Relances')).toBe('214')
  const row = screen.getByText('CI à vérifier', { selector: 'th' }).closest('tr')
  expect(within(row).getByText('214')).toBeTruthy()
  // Les plus anciens, sans déplier.
  expect(within(row).getByText('CI-2026-0001 · CI-2026-0002 · CI-2026-0003')).toBeTruthy()
  get.mockResolvedValue({ ...manager, totals: undefined, management: { ...manager.management, cisToVerify: many(214) } })
  fireEvent.click(within(row).getByRole('button', { name: 'Voir les 214' }))
  await waitFor(() => expect(get).toHaveBeenLastCalledWith('', undefined))
  expect(await screen.findByText('srv-214')).toBeTruthy()
})

it('#823 : entière, une liste coupée à 1 000 lignes par le serveur le dit, sans proposer de la recharger', async () => {
  get.mockResolvedValue({ ...manager, totals: { cisToVerify: 1500, probableOutages: 1 } })
  renderConsole()
  await screen.findByText('Relances', { selector: 'h2' })
  const row = screen.getByText('CI à vérifier', { selector: 'th' }).closest('tr')
  get.mockResolvedValue({ ...manager, totals: { cisToVerify: 1500, probableOutages: 1 }, management: { ...manager.management, cisToVerify: many(1000) } })
  fireEvent.click(within(row).getByRole('button', { name: 'Voir les 1500' }))
  await waitFor(() => expect(get).toHaveBeenLastCalledWith('', undefined))
  expect(await screen.findByText('srv-1000')).toBeTruthy()
  expect(screen.getByText(/^Les 1\s000 premières sur 1\s500 : la suite se lit dans le registre\.$/)).toBeTruthy()
  expect(screen.queryByRole('button', { name: /Voir les 1500 →/ })).toBeNull()
})

it('constat 1 : pannes probables dans Urgent, propositions de la CMDB assistée dans Décisions', async () => {
  get.mockResolvedValue(manager)
  renderConsole()
  const pannes = (await screen.findByText('Pannes probables')).closest('section')
  expect(within(pannes).getByText('Assisté')).toBeTruthy()
  expect(within(pannes).getByText('4 incidents ouverts sur Accès distant (VPN)')).toBeTruthy()
  const cmdb = screen.getByText('CMDB assistée : propositions à décider').closest('section')
  expect(within(cmdb).getByText('10')).toBeTruthy()
  expect(within(cmdb).getByText('Renommer 7 · Relier 3')).toBeTruthy()
  // Urgent : la panne ; Décisions : les dix propositions.
  expect(tile('Urgent')).toBe('1')
  expect(tile('Décisions')).toBe('10')
})

it('constat 5 : une console vide propose de déclarer, de demander, de chercher — et le serveur MCP s’il est activé', async () => {
  features = ['assisted-ticket-triage', 'mcp-server']
  get.mockResolvedValue(empty)
  renderConsole()
  expect(await screen.findByText('Tout est à jour')).toBeTruthy()
  const declarer = screen.getByRole('link', { name: /Déclarer un incident/ })
  expect(declarer.getAttribute('href')).toBe('/incidents?nouveau=1')
  await waitFor(() => expect(within(declarer).getByText('Assisté')).toBeTruthy())
  expect(screen.getByRole('link', { name: /Faire une demande/ }).getAttribute('href')).toBe('/requests/catalog')
  expect(screen.getByRole('link', { name: /Chercher une solution/ }).getAttribute('href')).toBe('/knowledge')
  expect(screen.getByRole('link', { name: /Interroger depuis votre assistant/ }).getAttribute('href')).toBe('/preferences/tokens')
})

it('constat 6 : la date se calcule à l’affichage', async () => {
  vi.useFakeTimers({ toFake: ['Date'] })
  try {
    vi.setSystemTime(new Date('2026-12-01T09:00:00'))
    get.mockResolvedValue(empty)
    renderConsole()
    expect(await screen.findByText(/mardi 1 décembre/)).toBeTruthy()
  } finally { vi.useRealTimers() }
})

it('constat 75 : une clé d’hôte ou un certificat changé paraît dans Urgent, compté, et mène à l’onglet des clés', async () => {
  const { hrefOf } = await import('../itemTypes')
  get.mockResolvedValue({ ...manager, totals: undefined, management: { ...manager.management, probableOutages: [],
    hostKeyChanges: [item('host-key', 12, 'srv-paie:22', 'Clé d’hôte SSH changée', 'Connexion refusée depuis 2 h 05')] } })
  renderConsole()
  const list = (await screen.findByText('Clés d’hôte et certificats changés')).closest('section')
  expect(within(list).getByText('Clé d’hôte SSH changée')).toBeTruthy()
  expect(within(list).getByText('Connexion refusée depuis 2 h 05')).toBeTruthy()
  expect(tile('Urgent')).toBe('1')
  // Pas de fiche : la ligne, comme la notification, mène à l'onglet des clés de la découverte.
  expect(hrefOf('host-key', 12)).toBe('/settings/discovery?tab=ssh')
  expect(hrefOf('incident', 12)).toBe('/incidents/12')
})
