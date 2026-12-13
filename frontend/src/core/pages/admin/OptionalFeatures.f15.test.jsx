import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import OptionalFeatures from './OptionalFeatures'
import { api } from '../../../api'

// F15 work, step 5c (page content audit, findings 78 and 79): the states and the
// prerequisites at the top, the language model before the cards, the settings collapsed.
vi.mock('../../../api', () => ({
  api: { features: vi.fn(() => Promise.resolve([])), admin: { features: vi.fn(), switchFeature: vi.fn() } },
}))

const container = (over = {}) => ({ container: 'features', configured: true, reachable: true, tokenAccepted: true,
  version: '1.0', features: ['assisted-ticket-triage', 'assisted-cmdb'], message: 'Joignable, version 1.0.', checkedAt: '2026-11-23T08:00:00Z', ...over })
const feature = (key, name, state, extra = {}) => ({ key, name, container: 'features', state, available: true, containerState: container(),
  updatedAt: null, updatedBy: null, dependencies: [], ...extra })
const list = [
  feature('assisted-ticket-triage', 'Assisted ticket triage', 'On'),
  feature('assisted-cmdb', 'Assisted CMDB', 'Off', {
    dependencies: [{ key: 'language-model', name: 'Language model', required: true, ok: false, message: 'Non réglé.' }] }),
  feature('mcp-server', 'MCP server', 'Unavailable', { container: 'mcp', available: false,
    containerState: container({ container: 'mcp', reachable: false, message: 'injoignable (délai dépassé)' }) }),
]
beforeEach(() => { api.admin.features.mockResolvedValue(list) })
afterEach(cleanup)
const at = url => render(<MemoryRouter initialEntries={[url]}><OptionalFeatures /></MemoryRouter>)

it('finding 79: a state table at the top, each row leading to its card, with what is left to do', async () => {
  at('/admin/features')
  const table = await screen.findByRole('table', { name: 'State of the optional features' })
  const row = name => within(table).getByRole('link', { name }).closest('tr')
  // The table carries its own frame: no card around it (frame in a frame, stuck to the next card).
  expect(table.closest('.card')).toBeNull()
  expect(table.closest('.feature-summary')).toBeTruthy()
  expect(within(table).getByRole('link', { name: 'Assisted ticket triage' }).getAttribute('href')).toBe('#assisted-ticket-triage')
  expect(row('Assisted ticket triage').textContent).toContain('Nothing')
  // Switched off but with a missing prerequisite: the link leads to the language model setting.
  const prerequisite = within(row('Assisted CMDB')).getByRole('link', { name: 'language model to set' })
  expect(prerequisite.getAttribute('href')).toBe('#language-model')
  expect(row('MCP server').textContent).toContain('Container “mcp”: injoignable (délai dépassé)')
})

it('finding 79: a switched-off feature without a missing prerequisite is "Ready to switch on"', async () => {
  api.admin.features.mockResolvedValue([feature('assisted-cmdb', 'Assisted CMDB', 'Off')])
  at('/admin/features')
  const table = await screen.findByRole('table', { name: 'State of the optional features' })
  expect(within(table).getByText('Ready to switch on')).toBeTruthy()
})

it('finding 78: the language model, prerequisite of the Assisted CMDB, comes before the cards; the card points to it', async () => {
  const { container: page } = at('/admin/features')
  await screen.findByRole('table', { name: 'State of the optional features' })
  const prerequisite = page.querySelector('#language-model')
  const firstCard = page.querySelector('#assisted-ticket-triage')
  expect(prerequisite.getAttribute('aria-label')).toBe('Prerequisites')
  // The prerequisite comes before the first card in the page.
  expect(prerequisite.compareDocumentPosition(firstCard) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
  const cmdb = page.querySelector('#assisted-cmdb')
  expect(within(cmdb).getByRole('link', { name: 'Set up the language model' }).getAttribute('href')).toBe('#language-model')
})

it('finding 79: the settings of an enabled feature are collapsed, and open when the address targets its card', async () => {
  const { container: page, unmount } = at('/admin/features')
  await screen.findByRole('table', { name: 'State of the optional features' })
  const folded = page.querySelector('#assisted-ticket-triage details.feature-settings')
  expect(folded.querySelector('summary').textContent).toBe('Settings and measurement')
  expect(folded.open).toBe(false)
  // Switched off: no settings (OPT-04).
  expect(page.querySelector('#assisted-cmdb details.feature-settings')).toBeNull()
  unmount()
  const { container: aimed } = at('/admin/features#assisted-ticket-triage')
  await screen.findByRole('table', { name: 'State of the optional features' })
  expect(aimed.querySelector('#assisted-ticket-triage details.feature-settings').open).toBe(true)
})
