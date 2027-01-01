import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// PER-08 : une relation vers un CI d'un autre périmètre arrive masquée de l'API (id 0, sans référence) ; la fiche la
// cite sans lien ni bouton de retrait, comme un lien masqué.
const hidden = { id: 0, reference: '', title: "CI d'un autre périmètre", ciType: '', status: '' }
const ci = { id: 3, reference: 'CI-2026-0003', title: 'srv-web-01', status: 'En service', ciType: 'Serveur', environment: 'Production',
  ownerType: 'User', ownerId: 'gest', ownerDisplayName: 'Gestionnaire', perimeterId: 1, createdByDisplayName: 'U',
  createdAt: '2026-11-30T08:00:00Z', lastVerifiedAt: null, attributes: {},
  outgoing: [
    { id: 11, sourceId: 3, targetId: 0, target: hidden, type: 'Dépend de' },
    { id: 12, sourceId: 3, targetId: 4, target: { id: 4, reference: 'CI-2026-0004', title: 'srv-bdd-01', ciType: 'Serveur', status: 'En service' }, type: 'Dépend de' },
  ],
  incoming: [{ id: 13, sourceId: 0, source: hidden, targetId: 3, type: 'Héberge' }] }
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'gest', role: 'Manager' }),
  api: {
    features: () => Promise.resolve([]),
    configurationItems: { get: () => Promise.resolve({ ...ci }), transitions: () => Promise.resolve({}),
      attributeTypes: () => Promise.resolve([]), impact: () => Promise.resolve({ downstream: [], upstream: [], services: [] }) },
    discovery: { staging: { list: () => Promise.resolve([]) } },
    perimeters: { mine: () => Promise.resolve([{ id: 1, name: 'Siège', role: 'Manager' }]) },
    services: { list: () => Promise.resolve([]) },
    links: { list: () => Promise.resolve([]) },
    comments: { list: () => Promise.resolve({ comments: [] }) },
    attachments: { list: () => Promise.resolve({ enabled: false, items: [] }) },
  },
}))
vi.mock('../../../core/usePerimeters', () => ({ default: () => [{ id: 1, name: 'Siège', role: 'Manager' }], perimeterName: () => 'Siège' }))
vi.mock('../../../core/useManagesPerimeter', () => ({ default: () => true }))
vi.mock('../../../core/useManagerOn', () => ({ default: () => true }))
const { default: ConfigurationItemDetail } = await import('./ConfigurationItemDetail')
afterEach(cleanup)

it("PER-08 : la relation vers un CI d'un autre périmètre est citée sans lien ni retrait", async () => {
  render(<MemoryRouter initialEntries={['/configuration/3']}>
    <Routes><Route path="/configuration/:id" element={<ConfigurationItemDetail />} /></Routes></MemoryRouter>)
  fireEvent.click(await screen.findByRole('tab', { name: /Relations et impact/ }))
  expect(await screen.findByRole('heading', { name: 'Relations (3)' })).toBeTruthy()
  expect(screen.getAllByText("CI d'un autre périmètre")).toHaveLength(2)
  expect(document.querySelector('a[href="/configuration/0"]')).toBeNull()
  // Témoin : la relation vers un CI visible garde son lien et son bouton.
  expect(screen.getByRole('link', { name: /CI-2026-0004/ }).getAttribute('href')).toBe('/configuration/4')
  expect(screen.getAllByRole('button', { name: /Retirer la relation/ }).map(b => b.getAttribute('aria-label')))
    .toEqual(['Retirer la relation avec CI-2026-0004'])
})

// #1017 : les deux champs d'ajout d'une relation sont nommés pour un lecteur d'écran.
it('les champs d’ajout d’une relation ont un nom accessible', async () => {
  render(<MemoryRouter initialEntries={['/configuration/3']}>
    <Routes><Route path="/configuration/:id" element={<ConfigurationItemDetail />} /></Routes></MemoryRouter>)
  fireEvent.click(await screen.findByRole('tab', { name: /Relations et impact/ }))
  expect((await screen.findByRole('combobox', { name: 'Type de relation' })).className).toBe('ci-relation-type')
  expect(screen.getByRole('textbox', { name: 'Référence du CI cible' }).className).toBe('ci-relation-target')
})
