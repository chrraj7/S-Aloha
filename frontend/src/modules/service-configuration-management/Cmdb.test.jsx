import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import RecordForm, { toForm, toPayload } from '../../core/components/RecordForm'
import { ciConfig } from './config'
import Staging from './pages/Staging'
import StagingAsset from './pages/StagingAsset'
import DiscoverySettings from './pages/DiscoverySettings'

let role = 'Manager'
let asset
const list = vi.fn(() => Promise.resolve([
  { id: 7, status: 'In conflict', hostname: 'srv-a', ipAddress: '10.0.0.7', detectedType: 'Server', sources: 'IpSweep',
    confidenceScore: 50, matchRule: 'IpAddress', unknown: false, lastSeenAt: '2026-10-19T08:00:00Z', matchedCi: { id: 3, reference: 'CI-2026-0003', title: 'srv-a' } },
]))
const reconcile = vi.fn(() => Promise.resolve({ configurationItem: { id: 3 } }))
const createCredential = vi.fn(() => Promise.resolve({}))
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'chef', displayName: 'Chef', role }),
  api: {
    perimeters: { mine: () => Promise.resolve([]) },
    configurationItems: { list: () => Promise.resolve([]) },
    discovery: {
      staging: {
        summary: () => Promise.resolve({ toReconcile: 2, conflicts: 1, unknown: 1, reconciled: 4, ignored: 0 }),
        // F15, step 4b: the staging area reads a page and its total.
        page: (...a) => list(...a).then(items => ({ items, total: items.length })),
        get: () => Promise.resolve(asset), reconcile: (...a) => reconcile(...a),
        ignore: vi.fn(), restore: vi.fn(), remove: vi.fn(),
      },
      jobs: { list: () => Promise.resolve([]), run: vi.fn(), create: vi.fn(), update: vi.fn(), remove: vi.fn() },
      credentials: {
        list: () => Promise.resolve({ vaultConfigured: true, items: [
          { id: 1, name: 'Community du siège', credentialType: 'SnmpV2c', hasSecret: true, secretChangedAt: '2026-10-19T00:00:00Z', usedBy: 2 }] }),
        create: (...a) => createCredential(...a), update: vi.fn(), remove: vi.fn(),
      },
      endOfLife: { list: () => Promise.resolve([]) },
    },
  },
}))

afterEach(() => { cleanup(); list.mockClear(); reconcile.mockClear(); createCredential.mockClear() })

const at = (path, route, el) => render(<MemoryRouter initialEntries={[path]}><Routes><Route path={route} element={el} /></Routes></MemoryRouter>)

describe('CI record: fields according to the type (CFG-43, CFG-44)', () => {
  const labels = () => [...document.querySelectorAll('.field > label, .form-heading')].map(l => l.firstChild.textContent)
  it('an application shows its portfolio, an equipment its hardware identification', () => {
    const { rerender } = render(<RecordForm fields={ciConfig.fields} form={{ ...toForm(ciConfig.fields), ciType: 'Application' }} onChange={() => {}} />)
    expect(labels()).toContain('Application code')
    expect(labels()).toContain('Application portfolio')
    expect(labels()).not.toContain('Serial number')
    rerender(<RecordForm fields={ciConfig.fields} form={{ ...toForm(ciConfig.fields), ciType: 'Network' }} onChange={() => {}} />)
    expect(labels()).toContain('Serial number')
    expect(labels()).not.toContain('Application code')
    expect(screen.getAllByText('Required for a CI in service or out of service.').length).toBeGreaterThan(0)
  })
  it('the subheadings are not sent in the request', () => {
    const payload = toPayload(ciConfig.fields, toForm(ciConfig.fields, { ciType: 'Server', serialNumber: 'SN-1' }))
    expect(payload.serialNumber).toBe('SN-1')
    expect(Object.keys(payload).some(k => k.startsWith('_'))).toBe(false)
  })
})

describe('Staging area (CFG-40)', () => {
  it('the tiles count and filter; the row shows score and proposed CI', async () => {
    at('/configuration/staging', '/configuration/staging', <Staging />)
    expect(await screen.findByText('srv-a')).toBeTruthy()
    expect(screen.getByRole('tab', { name: /To handle/ }).textContent).toContain('3')
    expect(screen.getByText('CI-2026-0003')).toBeTruthy()
    fireEvent.click(screen.getByRole('tab', { name: /In conflict/ }))
    await waitFor(() => expect(list).toHaveBeenLastCalledWith({ status: 'In conflict', page: 1, size: 25 }))
  })

  it('record: the main action follows the suggestion, and reconciles with the proposed CI', async () => {
    asset = {
      asset: { id: 7, status: 'To reconcile', hostname: 'srv-a', ipAddress: '10.0.0.7', detectedType: 'Server', sources: 'IpSweep',
        confidenceScore: 80, matchRule: 'Hostname', perimeterId: 1, inDirectory: true, unknown: false },
      suggestion: { score: 80, rule: 'Hostname', action: 'UpdateExisting', conflict: null },
      targetCi: { id: 3, reference: 'CI-2026-0003', title: 'srv-a', ciType: 'Server', status: 'In service', ipAddress: '10.0.0.9' },
      proposal: { title: 'srv-a', ciType: 'Server' },
    }
    at('/configuration/staging/7', '/configuration/staging/:id', <StagingAsset />)
    const primary = await screen.findByRole('button', { name: 'Reconcile with CI-2026-0003' })
    expect(primary.className).toBe('btn')
    expect(screen.getByRole('button', { name: 'Create the CI' }).className).toBe('btn ghost')
    // The IP address mismatch is flagged in the comparison.
    expect(document.querySelector('tr.diff')).toBeTruthy()
    fireEvent.click(primary)
    // F15, finding 92: the shared confirmation dialog names the action.
    const dialog = await screen.findByRole('alertdialog', { name: 'Reconcile this asset with CI-2026-0003 ?' })
    fireEvent.click(within(dialog).getByRole('button', { name: 'Reconcile' }))
    await waitFor(() => expect(reconcile).toHaveBeenCalledWith(7, { action: 'update', targetCiId: 3 }))
  })

  it('record: without reconciliation, "Create the CI" becomes the main action', async () => {
    asset = { ...asset, suggestion: { score: 0, rule: 'None', action: 'CreateNew', conflict: null }, targetCi: null }
    at('/configuration/staging/7', '/configuration/staging/:id', <StagingAsset />)
    expect((await screen.findByRole('button', { name: 'Create the CI' })).className).toBe('btn')
    expect(screen.queryByRole('button', { name: /^Reconcile with (?!another CI)/ })).toBeNull()
  })
})

describe('Settings › Network discovery (CFG-45, CFG-46)', () => {
  it('a manager does not have the vault tab', async () => {
    role = 'Manager'
    at('/settings/discovery', '/settings/discovery', <DiscoverySettings />)
    expect(await screen.findByText('No scan job')).toBeTruthy()
    expect(screen.queryByRole('tab', { name: 'Credentials (vault)' })).toBeNull()
  })

  it('the Admin saves an SNMP community; the secret is never shown again', async () => {
    role = 'Admin'
    at('/settings/discovery?tab=credentials', '/settings/discovery', <DiscoverySettings />)
    expect(await screen.findByText('Community du siège')).toBeTruthy()
    expect(screen.getByText(/Saved, encrypted/)).toBeTruthy()
    // Used by tasks: deletion is blocked.
    expect(screen.getByRole('button', { name: 'Delete' }).disabled).toBe(true)
    fireEvent.click(screen.getByRole('button', { name: '+ New credential' }))
    fireEvent.change(screen.getByPlaceholderText('E.g.: Head office SNMP community'), { target: { value: 'Agences' } })
    const secret = document.querySelector('input[type=password]')
    expect(secret).toBeTruthy()
    fireEvent.change(secret, { target: { value: 'c0mmun4ute' } })
    fireEvent.click(screen.getByRole('button', { name: 'Save' }))
    await waitFor(() => expect(createCredential).toHaveBeenCalledWith(expect.objectContaining({
      name: 'Agences', credentialType: 'SnmpV2c', secret: 'c0mmun4ute' })))
  })
})
