import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Proposals from './Proposals'

afterEach(() => { cleanup(); vi.clearAllMocks() })

const fields = [
  { key: 'title', label: 'Title' },
  { key: 'impact', label: 'Impact', type: 'select', options: ['Low', 'Medium', 'High'] },
  { key: 'serviceId', label: 'Affected service', type: 'select', numeric: true, options: [{ value: 4, label: 'Messagerie' }, { value: 5, label: 'Network' }] },
  { key: 'ownerId', nameKey: 'ownerDisplayName', typeKey: 'ownerType', label: 'Assigned to', type: 'person' },
  { key: 'escalationReason', label: 'Escalation reason', type: 'textarea' },
]
const record = { id: 9, title: 'Outlook muet', status: 'New', impact: 'Medium', serviceId: null, ownerType: 'Group', ownerId: 'GRP-SUPPORT',
  ownerDisplayName: 'GRP-SUPPORT', escalationReason: '', occurredAt: '2026-11-23T08:00:00Z', updatedAt: '2026-11-23T09:00:00Z' }

const setup = proposals => {
  const config = {
    fields, keep: r => ({ occurredAt: r.occurredAt }),
    api: {
      proposals: vi.fn(() => Promise.resolve(proposals)),
      applyProposal: vi.fn(() => Promise.resolve({})),
      rejectProposal: vi.fn(() => Promise.resolve(null)),
    },
  }
  const reload = vi.fn()
  render(<MemoryRouter><Proposals config={config} record={record} reload={reload} title="Assisted triage suggestions" reasonPrefix="Assisted triage: " /></MemoryRouter>)
  return { config, reload }
}

const service = { id: 31, field: 'serviceId', before: null, after: '4', reasons: '7 des 10 incidents resolved les plus proches portent the service Messagerie',
  cited: [{ type: 'incident', id: 12, reference: 'INC-2026-0012', title: 'Voisin' }], stale: false }

it('OPT-15, TRI-08 : une ligne par champ, valeur lisible, motif et sources ; appliquer passe par la modification', async () => {
  const { config, reload } = setup([service])
  expect(await screen.findByText('Affected service: Messagerie')).toBeTruthy()
  expect(screen.getByText(/7 des 10 incidents resolved/)).toBeTruthy()
  expect(screen.getByText('INC-2026-0012').getAttribute('href')).toBe('/incidents/12')
  fireEvent.click(screen.getByText('Apply'))
  await waitFor(() => expect(reload).toHaveBeenCalled())
  const [id, proposal, dto] = config.api.applyProposal.mock.calls[0]
  expect([id, proposal]).toEqual([9, 31])
  // Toute la fiche repart, avec la valeur proposée et les champs gardés (INC-27).
  expect(dto).toMatchObject({ serviceId: 4, impact: 'Medium', title: 'Outlook muet', status: 'New', occurredAt: '2026-11-23T08:00:00Z' })
})

it('RED-09 : un brouillon de la rédaction assistée ne paraît pas parmi les suggestions', async () => {
  setup([service, { id: 33, feature: 'assisted-drafting', field: 'article', before: null, reasons: '', cited: [], stale: false, changed: false,
    after: JSON.stringify({ type: 'Solution', title: 'Impression bloquée', summary: '', content: 'Redémarrer.', keywords: [] }) }])
  expect(await screen.findByText('Affected service: Messagerie')).toBeTruthy()
  expect(screen.queryByText(/article/)).toBeNull()
  expect(screen.getAllByText('Apply')).toHaveLength(1)
})

it('OPT-15 : corriger retient une autre valeur ; rejeter écarte la proposition', async () => {
  const { config } = setup([{ ...service, id: 32, field: 'impact', before: 'Medium', after: 'High', reasons: 'service Messagerie, criticité Élevée', cited: [] }])
  fireEvent.click(await screen.findByText('Correct'))
  fireEvent.change(screen.getByLabelText('Impact'), { target: { value: 'Low' } })
  fireEvent.click(screen.getByText('Save'))
  await waitFor(() => expect(config.api.applyProposal).toHaveBeenCalled())
  expect(config.api.applyProposal.mock.calls[0][2]).toMatchObject({ impact: 'Low' })
  fireEvent.click(await screen.findByText('Reject'))
  await waitFor(() => expect(config.api.rejectProposal).toHaveBeenCalledWith(9, 32))
})

it('TRI-09 : accepter un groupe est une escalade au motif prérempli, modifiable', async () => {
  const { config } = setup([{ ...service, id: 33, field: 'owner', before: 'GRP-SUPPORT', after: 'GRP-RESEAU',
    reasons: '7 des 10 incidents resolved les plus proches ont été traités par GRP-RESEAU' }])
  fireEvent.click(await screen.findByText('Apply'))
  const reason = screen.getByLabelText('Escalation reason')
  expect(reason.value).toBe('Assisted triage: 7 des 10 incidents resolved les plus proches ont été traités par GRP-RESEAU')
  fireEvent.change(reason, { target: { value: 'Assisted triage: panne réseau du site' } })
  fireEvent.click(screen.getByText('Save'))
  await waitFor(() => expect(config.api.applyProposal).toHaveBeenCalled())
  expect(config.api.applyProposal.mock.calls[0][2]).toMatchObject({
    ownerType: 'Group', ownerId: 'GRP-RESEAU', ownerDisplayName: 'GRP-RESEAU', escalationReason: 'Assisted triage: panne réseau du site' })
})

it('OPT-15 : une proposition périmée ne s’applique plus ; sans proposition, rien ne s’affiche', async () => {
  setup([{ ...service, stale: true }])
  expect(await screen.findByText(/Outdated/)).toBeTruthy()
  expect(screen.queryByText('Apply')).toBeNull()
  cleanup()
  setup([])
  await waitFor(() => expect(screen.queryByLabelText('Assisted triage suggestions')).toBeNull())
})

it('CMA-05 : une fusion cite l’autre CI et se décide dans la file de la Assisted CMDB, jamais par la modification', async () => {
  const merge = { id: 41, field: 'merge', before: null, after: '16', reasons: 'Même serveur de paie.',
    cited: [{ type: 'ci', id: 16, reference: 'CI-2026-0016', title: 'SRV-PAIE-01' }], stale: false }
  const { config } = setup([merge])
  // L'autre CI, en titre de la ligne et parmi les sources.
  expect((await screen.findAllByText('CI-2026-0016')).map(a => a.getAttribute('href'))).toEqual(['/configuration/16', '/configuration/16'])
  expect(screen.getByText('Decide in the queue').getAttribute('href')).toBe('/configuration/assisted')
  expect(screen.queryByText('Apply')).toBeNull()
  fireEvent.click(screen.getByText('Reject'))
  await waitFor(() => expect(config.api.rejectProposal).toHaveBeenCalledWith(9, 41))
  expect(config.api.applyProposal).not.toHaveBeenCalled()
})

it('CMA-02 : une relation proposée montre son type et l’autre CI, et se décide dans la file', async () => {
  const relation = { id: 42, field: 'relation', before: null, after: '12|Depends on', reasons: 'La description cite la base.',
    cited: [{ type: 'ci', id: 12, reference: 'CI-2026-0012', title: 'BDD-PAIE' }], stale: false }
  setup([relation])
  expect((await screen.findByText(/Relationship: Depends on/)).textContent).toContain('CI-2026-0012')
  expect(screen.getByText('Decide in the queue').getAttribute('href')).toBe('/configuration/assisted')
  expect(screen.queryByText('Apply')).toBeNull()
})
