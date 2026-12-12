import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { Regulatory } from './IncidentDetail'

let role = 'Manager'
let mine = []
const major = { id: 7, title: 'Rançongiciel', description: '', impact: 'High', urgency: 'High', status: 'In progress', isSecurity: true, isMajor: false,
  occurredAt: '2026-12-01T06:00:00Z', perimeterId: 1 }
const updateIncident = vi.fn(() => Promise.resolve({}))
const qualify = vi.fn(() => Promise.resolve({ created: ['DRG-2026-0001'], proposeMajor: true }))
vi.mock('../../../api', () => ({
  getUser: () => ({ role }),
  api: {
    incidents: { qualify: (...a) => qualify(...a), get: id => Promise.resolve({ ...major, id }), update: (...a) => updateIncident(...a) },
    regulatoryNotifications: { list: () => Promise.resolve([]) },
    perimeters: { mine: () => Promise.resolve(mine) },
  }
}))
afterEach(() => { cleanup(); vi.clearAllMocks(); role = 'Manager'; mine = [] })

const incident = { id: 7, isSecurity: true, qualifiedAt: null }
const page = (i = incident) => render(<MemoryRouter><Regulatory incident={i} reload={() => {}} /></MemoryRouter>)

it('INC-41, INC-44 : un gestionnaire qualifie l’incident de sécurité, majeur proposé si important', async () => {
  page()
  const button = await screen.findByRole('button', { name: 'Qualifier' })
  expect(button.disabled).toBe(true)
  fireEvent.change(screen.getByLabelText('NIS 2'), { target: { value: 'true' } })
  fireEvent.change(screen.getByLabelText('GDPR'), { target: { value: 'false' } })
  fireEvent.change(screen.getByPlaceholderText('Ex. : aucune donnée personnelle concernée'), { target: { value: 'Aucune donnée' } })
  fireEvent.click(button)
  await waitFor(() => expect(qualify).toHaveBeenCalledWith(7, expect.objectContaining({
    nis2Important: true, personalDataBreach: false, personalDataBreachReason: 'Aucune donnée', awareAt: null })))
  expect((await screen.findByRole('status')).textContent).toContain('DRG-2026-0001')
  expect(screen.getByRole('status').textContent).toContain('incident majeur')
})

it('INC-40 : rien pour un incident ordinaire ; un User ne qualifie pas', async () => {
  const { container } = page({ id: 8, isSecurity: false })
  expect(container.textContent).toBe('')
  cleanup()
  role = 'User'
  page()
  expect(await screen.findByText(/À qualifier par un gestionnaire/)).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Qualifier' })).toBeNull()
})

it('PER-06 : le rôle sur le périmètre de l’incident prime sur le rôle AD', async () => {
  // usePerimeters garde sa liste pour la session de page : un module neuf la relit.
  vi.resetModules()
  const { Regulatory: Fresh } = await import('./IncidentDetail')
  role = 'User'
  mine = [{ id: 2, name: 'Siège', role: 'Manager' }, { id: 3, name: 'Usine', role: 'User' }]
  render(<MemoryRouter><Fresh incident={{ ...incident, perimeterId: 2 }} reload={() => {}} /></MemoryRouter>)
  expect(await screen.findByRole('button', { name: 'Qualifier' })).toBeTruthy()
  cleanup()
  role = 'Manager'
  render(<MemoryRouter><Fresh incident={{ ...incident, perimeterId: 3 }} reload={() => {}} /></MemoryRouter>)
  expect(await screen.findByText(/À qualifier par un gestionnaire/)).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Qualifier' })).toBeNull()
})

it('F15, constat 52 : un incident important au sens de NIS 2 se déclare majeur d’un bouton, sans passer par le formulaire', async () => {
  const { incidentConfig } = await import('../config')
  const reload = vi.fn()
  const qualified = { id: 7, isSecurity: true, isMajor: false, qualifiedAt: '2026-12-01T08:00:00Z', qualifiedBy: 'Chef', nis2Important: true,
    personalDataBreach: false, personalDataBreachReason: 'Aucune donnée' }
  render(<MemoryRouter><Regulatory incident={qualified} config={incidentConfig} reload={reload} /></MemoryRouter>)
  fireEvent.click(await screen.findByRole('button', { name: 'Déclarer incident majeur' }))
  await waitFor(() => expect(updateIncident).toHaveBeenCalled())
  expect(updateIncident.mock.calls[0][1]).toMatchObject({ isMajor: true, status: 'In progress', title: 'Rançongiciel', occurredAt: '2026-12-01T06:00:00Z' })
  expect(await screen.findByText('Incident déclaré majeur.')).toBeTruthy()
  expect(reload).toHaveBeenCalled()
  cleanup()
  // Déjà majeur, ou pour un utilisateur : pas de bouton.
  render(<MemoryRouter><Regulatory incident={{ ...qualified, isMajor: true }} config={incidentConfig} reload={reload} /></MemoryRouter>)
  await screen.findByText(/Qualifié par Chef/)
  expect(screen.queryByRole('button', { name: 'Déclarer incident majeur' })).toBeNull()
})
