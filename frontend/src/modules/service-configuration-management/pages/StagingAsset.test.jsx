import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import StagingAsset from './StagingAsset'
import { resetFeatures } from '../../../core/features'

const asset = { id: 71, perimeterId: 7, status: 'To reconcile', hostname: 'srvweb1.siege.local', ipAddress: '10.9.0.7', detectedType: 'Server',
  sources: 'IpSweep', inDirectory: true, lastSeenAt: '2026-11-24T08:00:00Z', firstSeenAt: '2026-11-24T08:00:00Z', confidenceScore: 0, matchRule: 'None' }
let proposals = []
const reconcile = vi.fn(() => Promise.resolve({ configurationItem: { id: 41 } }))
const reject = vi.fn(() => Promise.resolve(null))
vi.mock('../../../api', () => ({
  getUser: () => ({ role: 'Manager' }),
  api: {
    configurationItems: { list: () => Promise.resolve([]) },
    directory: { search: () => Promise.resolve([]) },
    features: () => Promise.resolve(['assisted-cmdb']),
    discovery: { staging: {
      get: () => Promise.resolve({ asset, suggestion: null, targetCi: null, proposal: { title: 'srvweb1', ciType: 'Server' }, software: [] }),
      proposals: () => Promise.resolve(proposals),
      reconcile: (...a) => reconcile(...a),
      rejectProposal: (...a) => reject(...a),
    } },
  },
}))
beforeEach(() => { resetFeatures() })
afterEach(() => { cleanup(); vi.clearAllMocks(); vi.restoreAllMocks() })

const page = () => render(<MemoryRouter initialEntries={['/configuration/staging/71']}>
  <Routes><Route path="/configuration/staging/:id" element={<StagingAsset />} /><Route path="/configuration/:id" element={<p>Fiche CI</p>} /></Routes>
</MemoryRouter>)

it("CMA-08: the asset record shows the Assisted CMDB's candidate CI; following it reconciles, according to CFG-40", async () => {
  proposals = [{ id: 5, field: 'matchedCiId', after: '41', reasons: 'Même nom d’hôte et même système.', stale: false,
    candidate: { id: 41, reference: 'CI-2026-0041', title: 'srvweb1' } }]
  page()
  const help = await screen.findByLabelText('Assisted CMDB')
  expect(help.textContent).toContain('Même nom d’hôte et même système.')
  fireEvent.click(within(help).getByText('Reconcile with CI-2026-0041'))
  // F15, finding 92: the shared dialog confirms the reconciliation.
  const dialog = await screen.findByRole('alertdialog', { name: 'Reconcile this asset with CI-2026-0041 ?' })
  fireEvent.click(within(dialog).getByRole('button', { name: 'Reconcile' }))
  await waitFor(() => expect(reconcile).toHaveBeenCalledWith(71, { action: 'update', targetCiId: 41 }))
})

it('CMA-08: a proposed type prefills the creation; a proposal is rejected without deciding on the asset', async () => {
  proposals = [{ id: 6, field: 'ciType', after: 'Workstation', reasons: 'Ports d’impression ouverts.', stale: false, candidate: null }]
  page()
  const help = await screen.findByLabelText('Assisted CMDB')
  fireEvent.click(within(help).getByText('Reject'))
  await waitFor(() => expect(reject).toHaveBeenCalledWith(71, 6))
  fireEvent.click(within(await screen.findByLabelText('Assisted CMDB')).getByText('Create as Workstation'))
  expect(await screen.findByText('New CI')).toBeTruthy()
  expect(screen.getByDisplayValue('Workstation')).toBeTruthy()
  expect(reconcile).not.toHaveBeenCalled()
})
