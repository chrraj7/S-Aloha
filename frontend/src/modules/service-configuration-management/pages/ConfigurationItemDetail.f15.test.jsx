import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// F15, finding 56 (2026-11-30 audit): the verification and the discovery of a CI are in the
// context column of its record, like the similar cases of the other records.
const ci = { id: 3, reference: 'CI-2026-0003', title: 'srv-web-01', status: 'In service', ciType: 'Server', environment: 'Production',
  ownerType: 'User', ownerId: 'gest', ownerDisplayName: 'Manager', perimeterId: 1, createdByDisplayName: 'U',
  createdAt: '2026-11-30T08:00:00Z', lastVerifiedAt: null, attributes: {} }
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'gest', role: 'Manager' }),
  api: {
    features: () => Promise.resolve([]),
    configurationItems: { get: () => Promise.resolve({ ...ci }), transitions: () => Promise.resolve({}),
      attributeTypes: () => Promise.resolve([]) },
    discovery: { staging: { list: () => Promise.resolve([{ id: 8, hostname: 'srv-web-01', status: 'Reconciled', sources: 'IpSweep',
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

it("finding 56: Verification and Discovery in the record's context column", async () => {
  render(<MemoryRouter initialEntries={['/configuration/3']}>
    <Routes><Route path="/configuration/:id" element={<ConfigurationItemDetail />} /></Routes></MemoryRouter>)
  const aside = await screen.findByRole('complementary', { name: 'Context' })
  expect(within(aside).getByRole('heading', { name: 'Verification' })).toBeTruthy()
  expect(within(aside).getByRole('button', { name: 'Attest that the record is accurate' })).toBeTruthy()
  expect(await within(aside).findByRole('heading', { name: 'Discovery' })).toBeTruthy()
})
