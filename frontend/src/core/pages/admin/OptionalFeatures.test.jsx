import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import OptionalFeatures from './OptionalFeatures'
import { api } from '../../../api'

vi.mock('../../../api', () => ({
  api: { features: vi.fn(() => Promise.resolve([])), tokens: { all: vi.fn(() => Promise.resolve([])) }, admin: {
    features: vi.fn(), switchFeature: vi.fn(),
    featureSettings: vi.fn(() => Promise.resolve({ neighbours: 10, minVoters: 3, minSharePercent: 50, correlationWindowMinutes: 60,
      outageThreshold: 3, correlationMinSimilarity: 0.6, tasks: [] })),
    triageMetrics: vi.fn(() => Promise.resolve({ windows: [] })),
    languageModel: vi.fn(() => Promise.resolve({ enabled: false, location: 'Dans le SI', url: '', model: '', hasKey: false, timeoutSeconds: 120, maxResponseKb: 64 })),
    languageModelUsage: vi.fn(() => Promise.resolve({ days: 30, rows: [] })),
  } }
}))

const container = (over = {}) => ({ container: 'features', configured: true, reachable: true, tokenAccepted: true,
  version: '1.0', features: ['assisted-ticket-triage'], message: 'Joignable, version 1.0.', checkedAt: '2026-11-23T08:00:00Z', ...over })
const triage = (state = 'Coupée') => ({ key: 'assisted-ticket-triage', name: 'Tri assisté des tickets', container: 'features', state,
  available: true, containerState: container(), updatedAt: null, updatedBy: null,
  dependencies: [{ key: 'embeddings', name: "Service d'embeddings", required: false, ok: false, message: 'Non configuré.' }] })
const cmdb = { key: 'assisted-cmdb', name: 'CMDB assistée', container: 'features', state: 'Indisponible', available: false,
  containerState: container(), updatedAt: null, updatedBy: null,
  dependencies: [{ key: 'language-model', name: 'Modèle de langage', required: true, ok: false, message: 'Non réglé.' }] }

beforeEach(() => {
  api.admin.switchFeature.mockReset()
  api.admin.features.mockResolvedValue([triage(), cmdb])
})
// Maître-détail : la liste à gauche, le panneau de l'élément que l'adresse vise à droite.
const at = key => render(<MemoryRouter initialEntries={['/admin/features' + (key ? '#' + key : '')]}><OptionalFeatures /></MemoryRouter>)
const nav = () => screen.findByRole('navigation', { name: 'Prérequis et fonctionnalités' })
const panel = name => screen.findByRole('region', { name: new RegExp(name) })
// F15, constats 80, 92 : activer ou couper passe par la boîte commune.
const answer = async (label) => {
  const dialog = await screen.findByRole('alertdialog')
  fireEvent.click(within(dialog).getByRole('button', { name: label }))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
}
afterEach(() => { cleanup(); vi.restoreAllMocks() })

it('montre l’état de chaque fonctionnalité dans la liste, le conteneur et les dépendances dans le panneau (OPT-01, OPT-02)', async () => {
  at('assisted-ticket-triage')
  const list = await nav()
  expect(within(list).getByText('Désactivée')).toBeTruthy()
  expect(within(list).getByText('Indisponible')).toBeTruthy()
  const open = await panel('Tri assisté des tickets')
  expect(within(open).getByText(/facultatif/)).toBeTruthy()
  expect(within(open).getByText('Conteneur « features »').closest('div').textContent).toContain('Joignable, version 1.0.')
  expect(within(open).getByRole('button', { name: 'Activer' }).getAttribute('aria-disabled')).toBeNull()
  cleanup()
  // Indisponible : le bouton reste atteignable, dit pourquoi il n'agit pas, et n'ouvre aucune confirmation.
  at('assisted-cmdb')
  const blocked = await panel('CMDB assistée')
  expect(within(blocked).getByText(/obligatoire/)).toBeTruthy()
  const button = within(blocked).getByRole('button', { name: 'Activer' })
  expect(button.getAttribute('aria-disabled')).toBe('true')
  expect(document.getElementById(button.getAttribute('aria-describedby')).textContent).toMatch(/Ne peut pas être activée/)
  fireEvent.click(button)
  expect(screen.queryByRole('alertdialog')).toBeNull()
})

it('active après confirmation et affiche les avertissements (OPT-03)', async () => {
  api.admin.switchFeature.mockResolvedValue({ feature: triage('Activée'), warnings: ["Service d'embeddings : Non configuré."] })
  at('assisted-ticket-triage')
  const open = await panel('Tri assisté des tickets')
  fireEvent.click(within(open).getByRole('button', { name: 'Activer' }))
  expect(await screen.findByRole('alertdialog', { name: 'Activer « Tri assisté des tickets » ?' })).toBeTruthy()
  await answer('Activer')
  expect(api.admin.switchFeature).toHaveBeenCalledWith('assisted-ticket-triage', true)
  expect(await screen.findByText("Service d'embeddings : Non configuré.")).toBeTruthy()
  expect(within(open).getByText('Activée')).toBeTruthy()
  expect(within(open).getByRole('button', { name: 'Désactiver' })).toBeTruthy()
  // La liste suit, et les onglets de la fonctionnalité activée paraissent.
  expect(within(await nav()).getByText('Activée')).toBeTruthy()
  expect(within(open).getByRole('tablist', { name: 'Tri assisté des tickets' })).toBeTruthy()
})

it('affiche le motif d’un refus et ne change rien sans confirmation (OPT-03)', async () => {
  api.admin.switchFeature.mockRejectedValue(new Error('Conteneur « features » injoignable.'))
  at('assisted-ticket-triage')
  const open = await panel('Tri assisté des tickets')
  fireEvent.click(within(open).getByRole('button', { name: 'Activer' }))
  await answer('Annuler')
  expect(api.admin.switchFeature).not.toHaveBeenCalled()
  fireEvent.click(within(open).getByRole('button', { name: 'Activer' }))
  await answer('Activer')
  expect((await within(open).findByRole('alert')).textContent).toBe('Conteneur « features » injoignable.')
  // Le refus ne change rien : la fonctionnalité reste coupée.
  expect(within(open).getByText('Désactivée')).toBeTruthy()
})

it('TRI-06 : l’état de l’index des incidents ouverts du tri s’affiche, construit ou non', async () => {
  const built = { ...triage(), containerState: container({ status: { 'assisted-ticket-triage': { indexBuilt: true, openIncidents: 12, rebuiltAt: '2026-11-23T08:00:00Z' } } }) }
  api.admin.features.mockResolvedValue([built, cmdb])
  at('assisted-ticket-triage')
  expect(await screen.findByText(/12 incidents, reconstruit le/)).toBeTruthy()
  cleanup()
  api.admin.features.mockResolvedValue([{ ...built, containerState: container({ status: { 'assisted-ticket-triage': { indexBuilt: false, openIncidents: 0 } } }) }, cmdb])
  at('assisted-ticket-triage')
  expect(await screen.findByText(/pas encore construit/)).toBeTruthy()
})

it('constat 82 : le détail technique renvoie à la page Santé', async () => {
  at('assisted-ticket-triage')
  const link = within(await panel('Tri assisté des tickets')).getByRole('link', { name: 'Voir la santé' })
  expect(link.getAttribute('href')).toBe('/admin/health')
})

it('audit de design, A54 : le détail du conteneur est un onglet d’une fonctionnalité activée, et se lit d’emblée sinon', async () => {
  api.admin.features.mockResolvedValue([triage('Activée'), cmdb])
  at('assisted-ticket-triage')
  const active = await panel('Tri assisté des tickets')
  const tab = within(active).getByRole('tab', { name: 'Détail technique' })
  expect(tab.getAttribute('aria-selected')).toBe('false')
  fireEvent.click(tab)
  expect(within(active).getByRole('tabpanel', { name: 'Détail technique' }).textContent).toContain('Conteneur « features »')
  cleanup()
  at('assisted-cmdb')
  const unavailable = await panel('CMDB assistée')
  expect(within(unavailable).queryByRole('tablist')).toBeNull()
  expect(within(unavailable).getByRole('heading', { name: 'Détail technique', level: 3 })).toBeTruthy()
  expect(unavailable.querySelector('dl.feature-technical').textContent).toContain('Conteneur « features »')
  // L'API dit « Coupée » ; l'écran ne le dit plus.
  expect(screen.queryByText('Coupée')).toBeNull()
})

// Révision de la page (contenu et design) : l'état et l'action sur la ligne du titre, un badge neutre pour « Désactivée ».
it('le panneau porte son action sur la ligne du titre, et « Désactivée » un badge neutre', async () => {
  at('assisted-ticket-triage')
  const open = await panel('Tri assisté des tickets')
  const head = open.querySelector('.card-head')
  expect(within(head).getByRole('button', { name: 'Activer' })).toBeTruthy()
  expect(within(head).getByText('Désactivée').className).toBe('badge t-closed')
  // Une dépendance par ligne, marquée selon son état : facultative absente, obligatoire manquante.
  expect(within(open).getByText(/facultatif/).closest('li').className).toBe('off')
  cleanup()
  at('assisted-cmdb')
  const blocked = await panel('CMDB assistée')
  expect(blocked.className).toContain('t-bad')
  expect(within(blocked).getByText(/obligatoire/).closest('li').className).toBe('bad')
})

it('chaque fonctionnalité dit ce qu’elle fait, la rédaction assistée comprise', async () => {
  const drafting = { ...triage(), key: 'assisted-drafting', name: 'Rédaction assistée', dependencies: [] }
  api.admin.features.mockResolvedValue([triage(), drafting])
  at('assisted-drafting')
  expect((await panel('Rédaction assistée')).querySelector('.feature-what').textContent).toMatch(/brouillon d’un article de connaissance ou d’une revue d’incident majeur/)
  cleanup()
  at('assisted-ticket-triage')
  expect((await panel('Tri assisté des tickets')).querySelector('.feature-what').textContent).toMatch(/Suggère la catégorie/)
})

it('OPT-05 : une fonctionnalité activée dont le conteneur est perdu le dit, dans la liste et sur son panneau', async () => {
  const down = container({ reachable: false, features: [], message: 'injoignable (délai dépassé).' })
  api.admin.features.mockResolvedValue([{ ...triage('Activée'), available: false, containerState: down }])
  at()
  const entry = within(await nav()).getByRole('link', { name: /Tri assisté des tickets/ })
  expect(entry.textContent).toContain('Conteneur « features » : injoignable (délai dépassé).')
  expect(entry.textContent).not.toContain('Rien')
  // Sans adresse visée, la page ouvre ce qui demande une action.
  const open = await panel('Tri assisté des tickets')
  expect(entry.getAttribute('aria-current')).toBe('true')
  expect(within(open).getByText(/elle reste activée/).getAttribute('role')).toBe('status')
  // Elle reste désactivable.
  const button = within(open).getByRole('button', { name: 'Désactiver' })
  expect(button.disabled).toBe(false)
  expect(button.getAttribute('aria-disabled')).toBeNull()
})
