import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// F15, constat 56 (audit du 2026-11-30) : la vérification et la découverte d'un CI sont dans la
// colonne de contexte de sa fiche, comme les cas similaires des autres fiches.
const ci = { id: 3, reference: 'CI-2026-0003', title: 'srv-web-01', status: 'En service', ciType: 'Serveur', environment: 'Production',
  ownerType: 'User', ownerId: 'gest', ownerDisplayName: 'Gestionnaire', perimeterId: 1, createdByDisplayName: 'U',
  createdAt: '2026-11-30T08:00:00Z', lastVerifiedAt: null, attributes: {} }
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'gest', role: 'Manager' }),
  api: {
    features: () => Promise.resolve([]),
    configurationItems: { get: () => Promise.resolve({ ...ci }), transitions: () => Promise.resolve({}),
      attributeTypes: () => Promise.resolve([]) },
    discovery: { staging: { list: () => Promise.resolve([{ id: 8, hostname: 'srv-web-01', status: 'Rapproché', sources: 'IpSweep',
      lastSeenAt: '2026-12-01T08:00:00Z' }]) } },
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

it('constat 56 : Vérification et Découverte dans la colonne de contexte de la fiche', async () => {
  render(<MemoryRouter initialEntries={['/configuration/3']}>
    <Routes><Route path="/configuration/:id" element={<ConfigurationItemDetail />} /></Routes></MemoryRouter>)
  const aside = await screen.findByRole('complementary', { name: 'Contexte' })
  expect(within(aside).getByRole('heading', { name: 'Vérification' })).toBeTruthy()
  expect(within(aside).getByRole('button', { name: 'Attester que la fiche est exacte' })).toBeTruthy()
  expect(await within(aside).findByRole('heading', { name: 'Découverte' })).toBeTruthy()
})
