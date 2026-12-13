import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import OptionalFeatures from './OptionalFeatures'
import { api } from '../../../api'

vi.mock('../../../api', () => ({
  api: { features: vi.fn(() => Promise.resolve([])), admin: { features: vi.fn(), switchFeature: vi.fn() } }
}))

const container = (over = {}) => ({ container: 'features', configured: true, reachable: true, tokenAccepted: true,
  version: '1.0', features: ['assisted-ticket-triage'], message: 'Joignable, version 1.0.', checkedAt: '2026-11-23T08:00:00Z', ...over })
const triage = (state = 'Off') => ({ key: 'assisted-ticket-triage', name: 'Assisted ticket triage', container: 'features', state,
  available: true, containerState: container(), updatedAt: null, updatedBy: null,
  dependencies: [{ key: 'embeddings', name: "Service d'embeddings", required: false, ok: false, message: 'Non configuré.' }] })
const cmdb = { key: 'assisted-cmdb', name: 'Assisted CMDB', container: 'features', state: 'Unavailable', available: false,
  containerState: container(), updatedAt: null, updatedBy: null,
  dependencies: [{ key: 'language-model', name: 'Language model', required: true, ok: false, message: 'Non réglé.' }] }

beforeEach(() => {
  api.admin.switchFeature.mockReset()
  api.admin.features.mockResolvedValue([triage(), cmdb])
})
// F15, finding 79: each name appears in the state table and on its card; the card is searched by its title.
const card = name => screen.getByRole('heading', { name: new RegExp(name) }).closest('.card')
// F15, findings 80, 92: enabling or switching off goes through the shared dialog.
const answer = async (label) => {
  const dialog = await screen.findByRole('alertdialog')
  fireEvent.click(within(dialog).getByRole('button', { name: label }))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
}
afterEach(() => { cleanup(); vi.restoreAllMocks() })

it('shows the state, the container and the dependencies of each feature (OPT-01, OPT-02)', async () => {
  render(<MemoryRouter><OptionalFeatures /></MemoryRouter>)
  expect(await screen.findByRole('heading', { name: /Assisted ticket triage/ })).toBeTruthy()
  expect(screen.getAllByText('Switched off')).toHaveLength(2)
  expect(screen.getAllByText('Unavailable')).toHaveLength(2)
  expect(within(card('Assisted CMDB')).getByText(/Language model/)).toBeTruthy()
  expect(screen.getAllByText(/\((required|optional)\)/)).toHaveLength(2)
  // Unavailable: no activation possible from the page.
  const buttons = screen.getAllByRole('button', { name: 'Switch on' })
  expect(buttons[1].disabled).toBe(true)
})

it('enables after confirmation and shows the warnings (OPT-03)', async () => {
  api.admin.switchFeature.mockResolvedValue({ feature: triage('On'), warnings: ["Service d'embeddings: Non configuré."] })
  render(<MemoryRouter><OptionalFeatures /></MemoryRouter>)
  fireEvent.click((await screen.findAllByRole('button', { name: 'Switch on' }))[0])
  expect(await screen.findByRole('alertdialog', { name: 'Switch on “Assisted ticket triage”?' })).toBeTruthy()
  await answer('Switch on')
  expect(api.admin.switchFeature).toHaveBeenCalledWith('assisted-ticket-triage', true)
  expect(await screen.findByText("Service d'embeddings: Non configuré.")).toBeTruthy()
  expect(within(card('Assisted ticket triage')).getByText('On')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Switch off' })).toBeTruthy()
})

it('shows the reason for a refusal and changes nothing without confirmation (OPT-03)', async () => {
  api.admin.switchFeature.mockRejectedValue(new Error('Container “features” injoignable.'))
  render(<MemoryRouter><OptionalFeatures /></MemoryRouter>)
  fireEvent.click((await screen.findAllByRole('button', { name: 'Switch on' }))[0])
  await answer('Cancel')
  expect(api.admin.switchFeature).not.toHaveBeenCalled()
  fireEvent.click(screen.getAllByRole('button', { name: 'Switch on' })[0])
  await answer('Switch on')
  // The alert of the triage card: the "Language model" card, at the bottom of the page, may show its own
  // (its reading of the settings fails here), in an order that varies from one run to another.
  const triageCard = card('Assisted ticket triage')
  expect((await within(triageCard).findByRole('alert')).textContent).toBe('Container “features” injoignable.')
  // The refusal changes nothing: the feature stays switched off.
  expect(within(triageCard).getByText('Switched off')).toBeTruthy()
})

it("TRI-06: the state of triage's open incidents index shows, built or not", async () => {
  const built = { ...triage(), containerState: container({ status: { 'assisted-ticket-triage': { indexBuilt: true, openIncidents: 12, rebuiltAt: '2026-11-23T08:00:00Z' } } }) }
  api.admin.features.mockResolvedValue([built, cmdb])
  render(<MemoryRouter><OptionalFeatures /></MemoryRouter>)
  expect(await screen.findByText(/12 incident\(s\), rebuilt on/)).toBeTruthy()
  cleanup()
  api.admin.features.mockResolvedValue([{ ...built, containerState: container({ status: { 'assisted-ticket-triage': { indexBuilt: false, openIncidents: 0 } } }) }, cmdb])
  render(<MemoryRouter><OptionalFeatures /></MemoryRouter>)
  expect(await screen.findByText(/not built yet/)).toBeTruthy()
})

it('finding 82: each card points to the Health page', async () => {
  render(<MemoryRouter><OptionalFeatures /></MemoryRouter>)
  await screen.findByRole('heading', { name: /Assisted ticket triage/ })
  const link = within(card('Assisted ticket triage')).getByRole('link', { name: 'See the health' })
  expect(link.getAttribute('href')).toBe('/admin/health')
})


it('design audit, A54: the container detail is collapsed, open only when the feature is unavailable', async () => {
  render(<MemoryRouter><OptionalFeatures /></MemoryRouter>)
  await screen.findByRole('heading', { name: /Assisted ticket triage/ })
  const detail = name => card(name).querySelector('details.feature-technical')
  expect(within(detail('Assisted ticket triage')).getByText('Technical details')).toBeTruthy()
  expect(detail('Assisted ticket triage').textContent).toContain('Container “features”')
  expect(detail('Assisted ticket triage').open).toBe(false)
  expect(detail('Assisted CMDB').open).toBe(true)
  // The API says "Off"; the screen no longer says so.
  expect(screen.queryByText('Off')).toBeNull()
})
