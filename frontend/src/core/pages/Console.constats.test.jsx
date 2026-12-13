import React from 'react'
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { resetFeatures } from '../features'

// Console audit of 2026-12-07: defects fixed without changing the design (C3, C4, C9, C10, C12, C13).
const item = (type, id, reference, title, status) => ({ type, id, reference, title, status })
const manager = {
  role: 'Manager', username: 'chef', myProblems: [], myActions: [], mySlaIncidents: [], myAssignments: [],
  management: {
    toQualify: [], inAnalysisNoRootCause: [], knownErrorsNoAction: [], overdueActions: [], majorIncidents: [], slaIncidents: [],
    reviewsDue: [], regulatory: [], probableOutages: [],
    decisions: [item('change', 112, 'CHG-2026-0112', 'Mise à day du noyau du cluster', 'Requested')],
    staging: { toReconcile: 12, conflicts: 2, unknown: 3 },
    assistedCmdb: { total: 10, tasks: [{ task: 'rename', label: 'Rename', count: 10 }] },
  },
}

const get = vi.fn()
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'chef', displayName: 'Chef Project', role: 'Manager' }),
  api: { console: { get: (...a) => get(...a) }, features: () => Promise.resolve([]) },
}))
vi.mock('../usePerimeters', () => ({ default: () => [] }))

const { default: Console } = await import('./Console')

let scrolled = []
beforeEach(() => {
  resetFeatures(); get.mockReset(); scrolled = []
  Element.prototype.scrollIntoView = vi.fn(function () { scrolled.push(this.id) })
})
afterEach(cleanup)

const Where = () => <output data-testid="where">{useLocation().hash}</output>
const renderAt = (entry = '/') => render(<MemoryRouter initialEntries={[entry]}><Console /><Where /></MemoryRouter>)
const tile = label => screen.getByText(label, { selector: '.c-tile-l' }).parentElement

it('C12: Decisions counts the staging area assets, not its views, like the menu counter', async () => {
  get.mockResolvedValue(manager)
  renderAt()
  await screen.findByText('Decisions', { selector: 'h2' })
  // 1 decision + 10 proposals + 14 assets (12 to reconcile, 2 in conflict); before: 2 views.
  expect(tile('Decisions').querySelector('.c-tile-n').textContent).toBe('25')
  const sas = screen.getByText('Discovery: assets to handle').closest('h3')
  expect(sas.querySelector('.c-count').textContent).toBe('14')
})

it('C3: choosing a tile writes its group into the address', async () => {
  get.mockResolvedValue(manager)
  renderAt()
  await screen.findByText('Decisions', { selector: 'h2' })
  fireEvent.click(tile('Decisions'))
  expect(screen.getByTestId('where').textContent).toBe('#decisions')
  expect(scrolled).toContain('decisions')
})

it('C3: coming back from a record, the console reopens on the group of the address', async () => {
  get.mockResolvedValue(manager)
  renderAt('/#decisions')
  await screen.findByText('Decisions', { selector: 'h2' })
  // Scrolling starts from an effect, after the title is shown: we wait for it instead of reading it at once (the test
  // failed intermittently, on a loaded workstation as in CI).
  await waitFor(() => expect(scrolled).toEqual(['decisions']))
})

it('C9 and C10: `.main` frames the positioned elements; list counter readable in light mode', () => {
  const css = readFileSync(resolve(process.cwd(), 'src/styles.css'), 'utf8')
  expect(css).toMatch(/^\.main \{ position: relative;/m)
  expect(css).toMatch(/^ {2}color: var\(--tone\); background: color-mix\(in srgb, var\(--tone\) 8%, transparent\);$/m)
  expect(css).toMatch(/^\.dark \.c-count \{ background: color-mix\(in srgb, var\(--tone\) 16%, transparent\); \}$/m)
})

it('C4: a tile at zero is a readable summary, not an inert link in the tab order', async () => {
  get.mockResolvedValue(manager)
  renderAt()
  await screen.findByText('Decisions', { selector: 'h2' })
  const relances = tile('Follow-ups')   // no follow-up motif: 0
  expect(relances.querySelector('.c-tile-n').textContent).toBe('0')
  expect(relances.tagName).toBe('DIV')
  expect(relances.hasAttribute('href')).toBe(false)
  expect(relances.hasAttribute('aria-disabled')).toBe(false)
  expect(screen.queryByRole('link', { name: /Follow-ups/ })).toBeNull()
  expect(screen.getByRole('link', { name: /Decisions/ }).getAttribute('href')).toBe('#decisions')
  const css = readFileSync(resolve(process.cwd(), 'src/styles.css'), 'utf8')
  expect(css).toMatch(/^\.c-tile\.is-zero \.c-tile-n \{ color: var\(--text-tertiary\); \}$/m)
  expect(css).not.toMatch(/\.c-tile\.is-zero \{ pointer-events: none; \}/)
})

it('C13: the caption of Urgent says what the User finds there, without outages or major incidents', async () => {
  get.mockResolvedValue({ role: 'User', username: 'chef', myProblems: [], myActions: [], mySlaIncidents: [], myAssignments: [], management: null })
  renderAt()
  await screen.findByText('Urgent', { selector: '.c-tile-l' })
  expect(tile('Urgent').querySelector('.c-tile-c').textContent).toBe('My delays and SLA at risk')
  cleanup()
  get.mockResolvedValue(manager)
  renderAt()
  await screen.findByText('Decisions', { selector: 'h2' })
  expect(tile('Urgent').querySelector('.c-tile-c').textContent).toBe('Delays, outages and major incidents')
})
