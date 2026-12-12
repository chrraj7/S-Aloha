import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import AuditLog from './AuditLog'

const audit = vi.fn(() => Promise.resolve({ total: 1, page: 1, pageSize: 100, items: [
  { id: 1, at: '2026-11-23T10:00:00Z', authorDisplayName: 'Fara', entityType: 'incident', entityId: 4, reference: 'INC-2026-0004',
    action: 'Modification', field: 'category', oldValue: '', newValue: 'Messagerie', reason: null, origin: 'Tri assisté des tickets' }] }))
vi.mock('../../../api', () => ({ api: { admin: { audit: (...a) => audit(...a), auditExport: () => Promise.resolve() } } }))
afterEach(() => { cleanup(); audit.mockClear() })

it('Journal d’audit : origine affichée et filtre envoyé à l’API (OPT-08)', async () => {
  render(<MemoryRouter><AuditLog /></MemoryRouter>)
  expect(await screen.findByText('Tri assisté des tickets', { selector: '.badge' })).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Origine'), { target: { value: 'CMDB assistée' } })
  fireEvent.click(screen.getByRole('button', { name: 'Filtrer' }))
  await waitFor(() => expect(audit).toHaveBeenLastCalledWith(expect.objectContaining({ origin: 'CMDB assistée', page: 1 })))
})

// Audit de design du 2026-12-11, A51 : le journal nomme un champ comme la fiche, et écrit une date lisiblement.
it('Journal d’audit : libellé du champ et dates lisibles, nom technique gardé pour un champ inconnu', async () => {
  audit.mockImplementationOnce(() => Promise.resolve({ total: 2, page: 1, pageSize: 100, items: [
    { id: 1, at: '2026-12-01T08:00:00Z', authorDisplayName: 'Hery', entityType: 'incident', entityId: 4, reference: 'INC-2026-0004',
      action: 'Modification', field: 'category', oldValue: '', newValue: 'Messagerie', reason: null, origin: 'Saisie' },
    { id: 2, at: '2026-12-01T09:00:00Z', authorDisplayName: 'Hery', entityType: 'incident', entityId: 4, reference: 'INC-2026-0004',
      action: 'Modification', field: 'champInconnu', oldValue: '2026-11-30T10:00:00Z', newValue: '2026-12-02T10:00:00Z', reason: null, origin: 'Saisie' }] }))
  render(<MemoryRouter><AuditLog /></MemoryRouter>)
  await screen.findByText('Catégorie')
  const details = screen.getAllByRole('row').slice(1).map(r => r.lastChild)
  expect(details[0].textContent).toBe('Catégorie : — → Messagerie')
  const second = details[1]
  expect(second.querySelector('b').textContent).toBe('champInconnu')
  expect(second.textContent).not.toMatch(/\d{4}-\d{2}-\d{2}T/)
  expect(second.textContent).toMatch(/30\/11\/2026/)
})
