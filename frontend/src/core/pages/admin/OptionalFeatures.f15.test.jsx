import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import OptionalFeatures from './OptionalFeatures'
import { api } from '../../../api'

// Chantier F15, étape 5c (audit du contenu des pages, constats 78 et 79) : les états et les prérequis en tête, le modèle
// de langage avant les fonctionnalités, les réglages à la demande. En maître-détail, la liste porte les trois.
vi.mock('../../../api', () => ({
  api: { features: vi.fn(() => Promise.resolve([])), tokens: { all: vi.fn(() => Promise.resolve([])) }, admin: {
    features: vi.fn(), switchFeature: vi.fn(),
    featureSettings: vi.fn(() => Promise.resolve({ neighbours: 10, minVoters: 3, minSharePercent: 50, correlationWindowMinutes: 60,
      outageThreshold: 3, correlationMinSimilarity: 0.6, suggestCategory: true, tasks: [] })),
    triageMetrics: vi.fn(() => Promise.resolve({ windows: [] })),
    languageModel: vi.fn(() => Promise.resolve({ enabled: false, location: 'Dans le SI', url: '', model: '', hasKey: false, timeoutSeconds: 120, maxResponseKb: 64 })),
    languageModelUsage: vi.fn(() => Promise.resolve({ days: 30, rows: [] })),
  } },
}))

const container = (over = {}) => ({ container: 'features', configured: true, reachable: true, tokenAccepted: true,
  version: '1.0', features: ['assisted-ticket-triage', 'assisted-cmdb'], message: 'Joignable, version 1.0.', checkedAt: '2026-11-23T08:00:00Z', ...over })
const feature = (key, name, state, extra = {}) => ({ key, name, container: 'features', state, available: true, containerState: container(),
  updatedAt: null, updatedBy: null, dependencies: [], ...extra })
const needsModel = { dependencies: [{ key: 'language-model', name: 'Modèle de langage', required: true, ok: false, message: 'Non réglé.' }] }
const mcp = (state, extra) => feature('mcp-server', 'Serveur MCP', state, { container: 'mcp', ...extra })
const list = [
  feature('assisted-ticket-triage', 'Tri assisté des tickets', 'Activée'),
  feature('assisted-cmdb', 'CMDB assistée', 'Coupée', needsModel),
  mcp('Indisponible', { available: false, containerState: container({ container: 'mcp', reachable: false, message: 'injoignable (délai dépassé)' }) }),
]
beforeEach(() => { api.admin.features.mockResolvedValue(list) })
afterEach(cleanup)
const at = url => render(<MemoryRouter initialEntries={[url]}><OptionalFeatures /></MemoryRouter>)
const nav = () => screen.findByRole('navigation', { name: 'Prérequis et fonctionnalités' })
const entry = async name => within(await nav()).getByRole('link', { name: new RegExp(name) })
const panel = name => screen.findByRole('region', { name: new RegExp(name) })
const selected = (scope, name) => within(scope).getByRole('tab', { name }).getAttribute('aria-selected')

it('constat 79 : la liste en tête, chaque entrée menant à sa fonctionnalité, avec ce qu’il reste à faire', async () => {
  at('/admin/features')
  expect((await entry('Tri assisté des tickets')).getAttribute('href')).toBe('/admin/features#assisted-ticket-triage')
  expect((await entry('Tri assisté des tickets')).textContent).toContain('Rien à faire')
  // Coupée mais prérequis manquant : l'entrée le dit, et le modèle de langage compte qui l'attend.
  expect((await entry('CMDB assistée')).textContent).toContain('Prérequis : modèle de langage à régler')
  expect((await entry('Modèle de langage')).textContent).toContain('Non réglé')
  expect((await entry('Modèle de langage')).textContent).toContain('Une fonctionnalité l’attend')
  expect((await entry('Serveur MCP')).textContent).toContain('Conteneur « mcp » : injoignable (délai dépassé)')
})

it('constat 79 : une fonctionnalité coupée sans prérequis manquant est « Prête à activer »', async () => {
  api.admin.features.mockResolvedValue([feature('assisted-cmdb', 'CMDB assistée', 'Coupée')])
  at('/admin/features')
  expect((await entry('CMDB assistée')).textContent).toContain('Prête à activer')
  // Rien n'attend le modèle : la page ouvre la fonctionnalité qui demande une action.
  expect((await entry('CMDB assistée')).getAttribute('aria-current')).toBe('true')
  expect(await panel('CMDB assistée')).toBeTruthy()
})

it('constat 78 : le modèle de langage, prérequis, vient avant les fonctionnalités et s’ouvre d’abord quand l’une d’elles l’attend', async () => {
  const { container: page } = at('/admin/features')
  const links = within(await nav()).getAllByRole('link')
  expect(links[0].textContent).toContain('Modèle de langage')
  expect(within(await nav()).getAllByRole('heading', { level: 2 }).map(h => h.textContent)).toEqual(['Prérequis', 'Fonctionnalités'])
  expect(links[0].getAttribute('aria-current')).toBe('true')
  expect(page.querySelector('#language-model').getAttribute('aria-label')).toBe('Prérequis')
  expect(await screen.findByLabelText('Adresse de l’API du modèle')).toBeTruthy()
  // La fonctionnalité qui en dépend y renvoie.
  fireEvent.click(await entry('CMDB assistée'))
  const link = within(await panel('CMDB assistée')).getByRole('link', { name: 'Régler le modèle de langage' })
  expect(link.getAttribute('href')).toBe('/admin/features#language-model')
  fireEvent.click(link)
  expect(await screen.findByLabelText('Adresse de l’API du modèle')).toBeTruthy()
  expect(screen.queryByRole('region', { name: /CMDB assistée/ })).toBeNull()
})

it('constat 79, NAV-07 : une adresse qui vise une fonctionnalité activée ouvre ses réglages ; un choix dans la liste, sa vue d’ensemble', async () => {
  at('/admin/features#assisted-ticket-triage')
  const aimed = await panel('Tri assisté des tickets')
  expect(selected(aimed, 'Réglages')).toBe('true')
  expect(await within(aimed).findByLabelText('Voisins qui votent')).toBeTruthy()
  // Coupée : ni onglets ni réglages (OPT-04).
  fireEvent.click(await entry('CMDB assistée'))
  const off = await panel('CMDB assistée')
  expect(within(off).queryByRole('tablist')).toBeNull()
  expect(within(off).getByText(/une fois la fonctionnalité activée/)).toBeTruthy()
  fireEvent.click(await entry('Tri assisté des tickets'))
  expect(selected(await panel('Tri assisté des tickets'), 'Vue d’ensemble')).toBe('true')
})

it('réglages et mesure sont deux onglets : une saisie en cours survit au passage de l’un à l’autre', async () => {
  at('/admin/features#assisted-ticket-triage')
  const open = await panel('Tri assisté des tickets')
  const field = await within(open).findByLabelText('Voisins qui votent')
  fireEvent.change(field, { target: { value: '15' } })
  fireEvent.click(within(open).getByRole('tab', { name: 'Mesure' }))
  expect(within(open).getByRole('tabpanel', { name: 'Mesure' }).textContent).toContain('Mesure indisponible.')
  expect(within(open).queryByRole('tabpanel', { name: 'Réglages' })).toBeNull()
  fireEvent.click(within(open).getByRole('tab', { name: 'Réglages' }))
  expect(within(open).getByLabelText('Voisins qui votent').value).toBe('15')
})

it('MCP-03 : le serveur MCP activé porte un onglet « Jetons », sans réglages ni mesure', async () => {
  api.admin.features.mockResolvedValue([mcp('Activée')])
  at('/admin/features#mcp-server')
  const open = await panel('Serveur MCP')
  expect(within(open).getAllByRole('tab').map(t => t.textContent)).toEqual(['Vue d’ensemble', 'Jetons', 'Détail technique'])
  expect(selected(open, 'Jetons')).toBe('true')
  expect(await within(open).findByText('Aucun jeton actif.')).toBeTruthy()
})
