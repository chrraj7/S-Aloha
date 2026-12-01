import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import OptionalFeatures from './OptionalFeatures'
import { api } from '../../../api'

// Chantier F15, étape 5c (audit du contenu des pages, constats 78 et 79) : les états et les
// prérequis en tête, le modèle de langage avant les cartes, les réglages repliés.
vi.mock('../../../api', () => ({
  api: { features: vi.fn(() => Promise.resolve([])), admin: { features: vi.fn(), switchFeature: vi.fn() } },
}))

const container = (over = {}) => ({ container: 'features', configured: true, reachable: true, tokenAccepted: true,
  version: '1.0', features: ['assisted-ticket-triage', 'assisted-cmdb'], message: 'Joignable, version 1.0.', checkedAt: '2026-11-23T08:00:00Z', ...over })
const feature = (key, name, state, extra = {}) => ({ key, name, container: 'features', state, available: true, containerState: container(),
  updatedAt: null, updatedBy: null, dependencies: [], ...extra })
const list = [
  feature('assisted-ticket-triage', 'Tri assisté des tickets', 'Activée'),
  feature('assisted-cmdb', 'CMDB assistée', 'Coupée', {
    dependencies: [{ key: 'language-model', name: 'Modèle de langage', required: true, ok: false, message: 'Non réglé.' }] }),
  feature('mcp-server', 'Serveur MCP', 'Indisponible', { container: 'mcp', available: false,
    containerState: container({ container: 'mcp', reachable: false, message: 'injoignable (délai dépassé)' }) }),
]
beforeEach(() => { api.admin.features.mockResolvedValue(list) })
afterEach(cleanup)
const at = url => render(<MemoryRouter initialEntries={[url]}><OptionalFeatures /></MemoryRouter>)

it('constat 79 : un tableau d’état en tête, chaque ligne menant à sa carte, avec ce qu’il reste à faire', async () => {
  at('/admin/features')
  const table = await screen.findByRole('table', { name: 'État des fonctionnalités optionnelles' })
  const row = name => within(table).getByRole('link', { name }).closest('tr')
  // Le tableau porte son cadre : pas de carte autour (cadre dans un cadre, collé à la carte suivante).
  expect(table.closest('.card')).toBeNull()
  expect(table.closest('.feature-summary')).toBeTruthy()
  expect(within(table).getByRole('link', { name: 'Tri assisté des tickets' }).getAttribute('href')).toBe('#assisted-ticket-triage')
  expect(row('Tri assisté des tickets').textContent).toContain('Rien')
  // Coupée mais prérequis manquant : le lien mène au réglage du modèle de langage.
  const prerequisite = within(row('CMDB assistée')).getByRole('link', { name: 'modèle de langage à régler' })
  expect(prerequisite.getAttribute('href')).toBe('#language-model')
  expect(row('Serveur MCP').textContent).toContain('Conteneur « mcp » : injoignable (délai dépassé)')
})

it('constat 79 : une fonctionnalité coupée sans prérequis manquant est « Prête à activer »', async () => {
  api.admin.features.mockResolvedValue([feature('assisted-cmdb', 'CMDB assistée', 'Coupée')])
  at('/admin/features')
  const table = await screen.findByRole('table', { name: 'État des fonctionnalités optionnelles' })
  expect(within(table).getByText('Prête à activer')).toBeTruthy()
})

it('constat 78 : le modèle de langage, prérequis de la CMDB assistée, vient avant les cartes ; la carte y renvoie', async () => {
  const { container: page } = at('/admin/features')
  await screen.findByRole('table', { name: 'État des fonctionnalités optionnelles' })
  const prerequisite = page.querySelector('#language-model')
  const firstCard = page.querySelector('#assisted-ticket-triage')
  expect(prerequisite.getAttribute('aria-label')).toBe('Prérequis')
  // Le prérequis précède la première carte dans la page.
  expect(prerequisite.compareDocumentPosition(firstCard) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
  const cmdb = page.querySelector('#assisted-cmdb')
  expect(within(cmdb).getByRole('link', { name: 'Régler le modèle de langage' }).getAttribute('href')).toBe('#language-model')
})

it('constat 79 : les réglages d’une fonctionnalité activée sont repliés, et ouverts quand l’adresse vise sa carte', async () => {
  const { container: page, unmount } = at('/admin/features')
  await screen.findByRole('table', { name: 'État des fonctionnalités optionnelles' })
  const folded = page.querySelector('#assisted-ticket-triage details.feature-settings')
  expect(folded.querySelector('summary').textContent).toBe('Réglages et mesure')
  expect(folded.open).toBe(false)
  // Coupée : pas de réglages (OPT-04).
  expect(page.querySelector('#assisted-cmdb details.feature-settings')).toBeNull()
  unmount()
  const { container: aimed } = at('/admin/features#assisted-ticket-triage')
  await screen.findByRole('table', { name: 'État des fonctionnalités optionnelles' })
  expect(aimed.querySelector('#assisted-ticket-triage details.feature-settings').open).toBe(true)
})
