import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { resetFeatures } from '../features'

// F15 work, step 2b: the console from the page content audit (findings 1 to 6).
const item = (type, id, reference, title, status) => ({ type, id, reference, title, status })
const empty = {
  role: 'User', username: 'u', myProblems: [], myActions: [], mySlaIncidents: [], myAssignments: [], management: null,
}
const many = (n) => Array.from({ length: n }, (_, i) => item('ci', i + 1, `CI-2026-${String(i + 1).padStart(4, '0')}`, `srv-${i + 1}`, 'Dernière vérification: 01/01/2025'))
const manager = {
  role: 'Manager', username: 'chef', myProblems: [], myActions: [], mySlaIncidents: [], myAssignments: [],
  management: {
    toQualify: [], inAnalysisNoRootCause: [], knownErrorsNoAction: [], overdueActions: [], majorIncidents: [], slaIncidents: [],
    decisions: [], reviewsDue: [], regulatory: [],
    probableOutages: [item('incident', 38, 'INC-2026-0038', '4 open incidents sur Access distant (VPN)', 'Probable outage since 1 h 10')],
    assistedCmdb: { total: 10, tasks: [{ task: 'rename', label: 'Rename', count: 7 }, { task: 'relate', label: 'Link', count: 3 }] },
    cisToVerify: many(5),
  },
  totals: { cisToVerify: 214, probableOutages: 1 },
}

let features = []
const get = vi.fn()
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'chef', displayName: 'Chef Project', role: 'Manager' }),
  api: { console: { get: (...a) => get(...a) }, features: () => Promise.resolve(features) },
}))
vi.mock('../usePerimeters', () => ({ default: () => [] }))

const { default: Console } = await import('./Console')

beforeEach(() => { resetFeatures(); features = []; get.mockReset() })
afterEach(cleanup)
const renderConsole = () => render(<MemoryRouter><Console /></MemoryRouter>)
const tile = label => screen.getByText(label, { selector: '.c-tile-l' }).parentElement.querySelector('.c-tile-n').textContent

it('finding 2: the console requests five rows per list, counts the totals, and "See the N" loads everything', async () => {
  get.mockResolvedValue(manager)
  renderConsole()
  await screen.findByText('Follow-ups', { selector: 'h2' })
  expect(get).toHaveBeenCalledWith('', 5)
  expect(tile('Follow-ups')).toBe('214')
  const row = screen.getByText('CIs to verify', { selector: 'th' }).closest('tr')
  expect(within(row).getByText('214')).toBeTruthy()
  // The oldest, without expanding.
  expect(within(row).getByText('CI-2026-0001 · CI-2026-0002 · CI-2026-0003')).toBeTruthy()
  get.mockResolvedValue({ ...manager, totals: undefined, management: { ...manager.management, cisToVerify: many(214) } })
  fireEvent.click(within(row).getByRole('button', { name: 'See the 214' }))
  await waitFor(() => expect(get).toHaveBeenLastCalledWith('', undefined))
  expect(await screen.findByText('srv-214')).toBeTruthy()
})

it('finding 1: probable outages in Urgent, Assisted CMDB proposals in Decisions', async () => {
  get.mockResolvedValue(manager)
  renderConsole()
  const pannes = (await screen.findByText('Probable outages')).closest('section')
  expect(within(pannes).getByText('Assisted')).toBeTruthy()
  expect(within(pannes).getByText('4 open incidents sur Access distant (VPN)')).toBeTruthy()
  const cmdb = screen.getByText('Assisted CMDB: proposals to decide').closest('section')
  expect(within(cmdb).getByText('10')).toBeTruthy()
  expect(within(cmdb).getByText('Rename 7 · Link 3')).toBeTruthy()
  // Urgent: the outage; Decisions: the ten proposals.
  expect(tile('Urgent')).toBe('1')
  expect(tile('Decisions')).toBe('10')
})

it('finding 5: an empty console offers to report, to request, to search — and the MCP server if it is enabled', async () => {
  features = ['assisted-ticket-triage', 'mcp-server']
  get.mockResolvedValue(empty)
  renderConsole()
  expect(await screen.findByText('All up to date')).toBeTruthy()
  const declarer = screen.getByRole('link', { name: /Report an incident/ })
  expect(declarer.getAttribute('href')).toBe('/incidents?new=1')
  await waitFor(() => expect(within(declarer).getByText('Assisted')).toBeTruthy())
  expect(screen.getByRole('link', { name: /Make a request/ }).getAttribute('href')).toBe('/requests/catalog')
  expect(screen.getByRole('link', { name: /Find a solution/ }).getAttribute('href')).toBe('/knowledge')
  expect(screen.getByRole('link', { name: /Query from your assistant/ }).getAttribute('href')).toBe('/preferences/tokens')
})

it('finding 6: the date is computed at display', async () => {
  vi.useFakeTimers({ toFake: ['Date'] })
  try {
    vi.setSystemTime(new Date('2026-12-01T09:00:00'))
    get.mockResolvedValue(empty)
    renderConsole()
    expect(await screen.findByText(/Tuesday 1 December/)).toBeTruthy()
  } finally { vi.useRealTimers() }
})

it('finding 75: a changed host key or certificate appears in Urgent, counted, and leads to the keys tab', async () => {
  const { hrefOf } = await import('../itemTypes')
  get.mockResolvedValue({ ...manager, totals: undefined, management: { ...manager.management, probableOutages: [],
    hostKeyChanges: [item('host-key', 12, 'srv-paie:22', 'Clé d’hôte SSH changée', 'Connexion refusée since 2 h 05')] } })
  renderConsole()
  const list = (await screen.findByText('Changed host keys and certificates')).closest('section')
  expect(within(list).getByText('Clé d’hôte SSH changée')).toBeTruthy()
  expect(within(list).getByText('Connexion refusée since 2 h 05')).toBeTruthy()
  expect(tile('Urgent')).toBe('1')
  // No record: the row, like the notification, leads to the keys tab of discovery.
  expect(hrefOf('host-key', 12)).toBe('/settings/discovery?tab=ssh')
  expect(hrefOf('incident', 12)).toBe('/incidents/12')
})
