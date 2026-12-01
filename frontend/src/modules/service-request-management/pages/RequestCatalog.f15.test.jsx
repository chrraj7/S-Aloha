import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import RequestCatalog from './RequestCatalog'

// Chantier F15, étape 5f (audit du contenu des pages, constats 34 et 35) : le catalogue, porte
// d'entrée du libre-service, en cartes « Demander » ; la gestion réservée aux gestionnaires.
let role = 'User'
let items
vi.mock('../../../api', () => ({
  getUser: () => ({ role }),
  api: {
    services: { list: () => Promise.resolve([{ id: 1, title: 'Postes de travail', status: 'En service' }]) },
    requestCatalog: { list: () => Promise.resolve(items), create: vi.fn(), update: vi.fn() },
  },
}))
const model = (id, name, extra = {}) => ({ id, name, description: '', serviceId: null, requiresApproval: true, targetHours: null,
  fulfillmentGroup: 'GRP-SUPPORT', active: true, ...extra })
afterEach(() => { cleanup(); role = 'User' })
const renderCatalog = () => render(<MemoryRouter><RequestCatalog /></MemoryRouter>)

it('constat 34 : une carte par modèle proposé, avec ses conditions et « Demander » qui ouvre la demande préremplie', async () => {
  items = [model(3, 'Clavier', { description: 'Clavier filaire ou sans fil.', serviceId: 1, requiresApproval: false, targetHours: 24 }),
    model(5, 'Accès VPN'), model(4, 'Fax', { active: false })]
  renderCatalog()
  const card = (await screen.findByRole('heading', { name: 'Clavier' })).closest('li')
  expect(within(card).getByText('Clavier filaire ou sans fil.')).toBeTruthy()
  expect(within(card).getByText('Postes de travail')).toBeTruthy()
  expect(within(card).getByText('Pré-approuvé')).toBeTruthy()
  expect(within(card).getByText('Délai cible : 24 h')).toBeTruthy()
  expect(within(card).getByRole('link', { name: 'Demander : Clavier' }).getAttribute('href')).toBe('/requests?nouveau=1&catalogItemId=3')
  expect(within(screen.getByRole('heading', { name: 'Accès VPN' }).closest('li')).getByText('Approbation requise')).toBeTruthy()
  // Constat 35 : ni modèle désactivé ni groupe d'exécution pour l'utilisateur.
  expect(screen.queryByText('Fax')).toBeNull()
  expect(screen.queryByText('GRP-SUPPORT')).toBeNull()
})

it('constat 34 : la recherche filtre les cartes ; sans résultat, une demande libre reste possible', async () => {
  items = [model(3, 'Clavier'), model(5, 'Accès VPN', { description: 'Pour le télétravail.' })]
  renderCatalog()
  await screen.findByRole('heading', { name: 'Clavier' })
  fireEvent.change(screen.getByLabelText('Rechercher dans le catalogue'), { target: { value: 'télétravail' } })
  expect(screen.queryByRole('heading', { name: 'Clavier' })).toBeNull()
  expect(screen.getByRole('heading', { name: 'Accès VPN' })).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Rechercher dans le catalogue'), { target: { value: 'imprimante' } })
  expect(screen.getByText(/Aucun modèle ne correspond/)).toBeTruthy()
  expect(screen.getByRole('link', { name: 'Faire une demande libre' }).getAttribute('href')).toBe('/requests?nouveau=1')
})

it('constat 35 : le gestionnaire passe au tableau de gestion et en revient', async () => {
  role = 'Manager'
  items = [model(3, 'Clavier'), model(4, 'Fax', { active: false })]
  renderCatalog()
  fireEvent.click(await screen.findByRole('button', { name: 'Gérer le catalogue' }))
  expect(screen.getByRole('heading', { name: 'Gérer le catalogue de demandes' })).toBeTruthy()
  const table = screen.getByRole('table')
  expect(within(table).getByText('Fax')).toBeTruthy()
  expect(within(table).getAllByText('GRP-SUPPORT')).toHaveLength(2)
  fireEvent.click(screen.getByRole('button', { name: 'Voir le catalogue' }))
  expect(screen.getByRole('heading', { name: 'Catalogue de demandes' })).toBeTruthy()
  expect(screen.queryByRole('table')).toBeNull()
})
