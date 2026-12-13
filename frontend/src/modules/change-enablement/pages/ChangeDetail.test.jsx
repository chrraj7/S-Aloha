import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { ChangeImpact } from './ChangeDetail'

let impact
vi.mock('../../../api', () => ({ api: { configurationItems: { impactOf: () => Promise.resolve(impact) } } }))
afterEach(cleanup)

describe('Impact of a change (CFG-20)', () => {
  it('lists the changed CIs, those affected downstream and the services', async () => {
    impact = {
      cis: [{ id: 1, reference: 'CI-2026-0001', title: 'srv-erp', ciType: 'Server', status: 'In service' }],
      downstream: [
        { id: 2, reference: 'CI-2026-0002', title: 'app-paie', depth: 1, relation: 'Depends on', via: { reference: 'CI-2026-0001' } },
        { id: 0, reference: "CI in another perimeter", title: "CI in another perimeter", depth: 2, relation: 'Depends on', via: { reference: 'CI-2026-0002' } }],
      services: [{ id: 5, reference: 'SVC-2026-0005', title: 'Paie', status: 'In service', ownerDisplayName: 'RH' }],
    }
    render(<MemoryRouter><ChangeImpact change={{ id: 9 }} /></MemoryRouter>)
    expect(await screen.findByText('Affected downstream (2)')).toBeTruthy()
    expect(screen.getByText('Affected services (1)')).toBeTruthy()
    expect(screen.getByText('SVC-2026-0005')).toBeTruthy()
  })

  it('without a linked CI, invites to link the CIs', async () => {
    impact = { cis: [], downstream: [], services: [] }
    render(<MemoryRouter><ChangeImpact change={{ id: 9 }} /></MemoryRouter>)
    expect(await screen.findByText(/No linked CI/)).toBeTruthy()
  })
})
