import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import OptionalFeatures from './OptionalFeatures'
import { api } from '../../../api'

vi.mock('../../../api', () => ({
  api: { features: vi.fn(() => Promise.resolve([])), admin: { features: vi.fn(), switchFeature: vi.fn() } }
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
// F15, constat 79 : chaque nom paraît dans le tableau d'état et sur sa carte ; la carte se cherche par son titre.
const card = name => screen.getByRole('heading', { name: new RegExp(name) }).closest('.card')
// F15, constats 80, 92 : activer ou couper passe par la boîte commune.
const answer = async (label) => {
  const dialog = await screen.findByRole('alertdialog')
  fireEvent.click(within(dialog).getByRole('button', { name: label }))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
}
afterEach(() => { cleanup(); vi.restoreAllMocks() })

it('montre l’état, le conteneur et les dépendances de chaque fonctionnalité (OPT-01, OPT-02)', async () => {
  render(<MemoryRouter><OptionalFeatures /></MemoryRouter>)
  expect(await screen.findByRole('heading', { name: /Tri assisté des tickets/ })).toBeTruthy()
  expect(screen.getAllByText('Désactivée')).toHaveLength(2)
  expect(screen.getAllByText('Indisponible')).toHaveLength(2)
  expect(within(card('CMDB assistée')).getByText(/Modèle de langage/)).toBeTruthy()
  expect(screen.getAllByText(/obligatoire|facultatif/)).toHaveLength(2)
  // Indisponible : pas d'activation possible depuis la page.
  const buttons = screen.getAllByRole('button', { name: 'Activer' })
  expect(buttons[1].disabled).toBe(true)
})

it('active après confirmation et affiche les avertissements (OPT-03)', async () => {
  api.admin.switchFeature.mockResolvedValue({ feature: triage('Activée'), warnings: ["Service d'embeddings : Non configuré."] })
  render(<MemoryRouter><OptionalFeatures /></MemoryRouter>)
  fireEvent.click((await screen.findAllByRole('button', { name: 'Activer' }))[0])
  expect(await screen.findByRole('alertdialog', { name: 'Activer « Tri assisté des tickets » ?' })).toBeTruthy()
  await answer('Activer')
  expect(api.admin.switchFeature).toHaveBeenCalledWith('assisted-ticket-triage', true)
  expect(await screen.findByText("Service d'embeddings : Non configuré.")).toBeTruthy()
  expect(within(card('Tri assisté des tickets')).getByText('Activée')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Désactiver' })).toBeTruthy()
})

it('affiche le motif d’un refus et ne change rien sans confirmation (OPT-03)', async () => {
  api.admin.switchFeature.mockRejectedValue(new Error('Conteneur « features » injoignable.'))
  render(<MemoryRouter><OptionalFeatures /></MemoryRouter>)
  fireEvent.click((await screen.findAllByRole('button', { name: 'Activer' }))[0])
  await answer('Annuler')
  expect(api.admin.switchFeature).not.toHaveBeenCalled()
  fireEvent.click(screen.getAllByRole('button', { name: 'Activer' })[0])
  await answer('Activer')
  // L'alerte de la carte du tri : la carte « Modèle de langage », en bas de page, peut afficher la sienne
  // (sa lecture des réglages échoue ici), dans un ordre qui varie d'une exécution à l'autre.
  const triageCard = card('Tri assisté des tickets')
  expect((await within(triageCard).findByRole('alert')).textContent).toBe('Conteneur « features » injoignable.')
  // Le refus ne change rien : la fonctionnalité reste coupée.
  expect(within(triageCard).getByText('Désactivée')).toBeTruthy()
})

it('TRI-06 : l’état de l’index des incidents ouverts du tri s’affiche, construit ou non', async () => {
  const built = { ...triage(), containerState: container({ status: { 'assisted-ticket-triage': { indexBuilt: true, openIncidents: 12, rebuiltAt: '2026-11-23T08:00:00Z' } } }) }
  api.admin.features.mockResolvedValue([built, cmdb])
  render(<MemoryRouter><OptionalFeatures /></MemoryRouter>)
  expect(await screen.findByText(/12 incident\(s\), reconstruit le/)).toBeTruthy()
  cleanup()
  api.admin.features.mockResolvedValue([{ ...built, containerState: container({ status: { 'assisted-ticket-triage': { indexBuilt: false, openIncidents: 0 } } }) }, cmdb])
  render(<MemoryRouter><OptionalFeatures /></MemoryRouter>)
  expect(await screen.findByText(/pas encore construit/)).toBeTruthy()
})

it('constat 82 : chaque carte renvoie à la page Santé', async () => {
  render(<MemoryRouter><OptionalFeatures /></MemoryRouter>)
  await screen.findByRole('heading', { name: /Tri assisté des tickets/ })
  const link = within(card('Tri assisté des tickets')).getByRole('link', { name: 'Voir la santé' })
  expect(link.getAttribute('href')).toBe('/admin/health')
})


it('audit de design, A54 : le détail du conteneur est replié, ouvert seulement quand la fonctionnalité est indisponible', async () => {
  render(<MemoryRouter><OptionalFeatures /></MemoryRouter>)
  await screen.findByRole('heading', { name: /Tri assisté des tickets/ })
  const detail = name => card(name).querySelector('details.feature-technical')
  expect(within(detail('Tri assisté des tickets')).getByText('Détail technique')).toBeTruthy()
  expect(detail('Tri assisté des tickets').textContent).toContain('Conteneur « features »')
  expect(detail('Tri assisté des tickets').open).toBe(false)
  expect(detail('CMDB assistée').open).toBe(true)
  // L'API dit « Coupée » ; l'écran ne le dit plus.
  expect(screen.queryByText('Coupée')).toBeNull()
})
