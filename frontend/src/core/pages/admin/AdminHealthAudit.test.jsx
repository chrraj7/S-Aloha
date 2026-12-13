import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Health from './Health'
import AuditLog from './AuditLog'

const audit = vi.fn(() => Promise.resolve({ total: 1, page: 1, pageSize: 100, items: [
  { id: 1, at: '2026-10-19T10:00:00Z', authorDisplayName: 'Hery', entityType: 'incident', entityId: 4, reference: 'INC-2026-0004',
    action: 'Modification', field: 'status', oldValue: 'New', newValue: 'In progress', reason: null }] }))
const auditExport = vi.fn(() => Promise.resolve())
vi.mock('../../../api', () => ({
  api: { admin: {
    health: () => Promise.resolve({ state: 'Degraded', version: '0.3.0', commit: 'abc123', environment: 'Production',
      startedAt: '2026-10-19T08:00:00Z', checkedAt: '2026-10-19T10:00:00Z', components: [
        { name: 'Database', state: 'OK', message: 'Connectée, schéma à day.', durationMs: 12 },
        { name: 'Directory', state: 'Degraded', message: 'Lent', durationMs: 900 },
        { name: 'Container “features”', state: 'OK', message: 'Joignable.', durationMs: 0 }] }),
    audit: (...a) => audit(...a), auditExport: (...a) => auditExport(...a) } }
}))
afterEach(() => { cleanup(); audit.mockClear() })

it('Health: global state, version and each component', async () => {
  render(<MemoryRouter><Health /></MemoryRouter>)
  expect(await screen.findByText('Database')).toBeTruthy()
  expect(screen.getByText(/Version 0.3.0/).textContent).toContain('abc123')
  expect(screen.getAllByText('Degraded').length).toBe(2)
})

it('Audit log: rows linked to the record, filters sent to the API, export', async () => {
  render(<MemoryRouter><AuditLog /></MemoryRouter>)
  expect((await screen.findByText('INC-2026-0004')).closest('a').getAttribute('href')).toBe('/incidents/4')
  fireEvent.change(screen.getByLabelText('Author'), { target: { value: 'hery' } })
  fireEvent.click(screen.getByRole('button', { name: 'Filter' }))
  await waitFor(() => expect(audit).toHaveBeenLastCalledWith(expect.objectContaining({ author: 'hery', page: 1 })))
  fireEvent.click(screen.getByRole('button', { name: 'Export (CSV / Excel)' }))
  expect(auditExport).toHaveBeenCalledWith(expect.objectContaining({ author: 'hery' }))
})

it('finding 82: a container points to Optional features, the other components do not', async () => {
  render(<MemoryRouter><Health /></MemoryRouter>)
  const row = (await screen.findByText('Container “features”')).closest('tr')
  expect(row.querySelector('a').getAttribute('href')).toBe('/admin/features')
  expect(screen.getByText('Database').closest('tr').querySelector('a')).toBeNull()
})

