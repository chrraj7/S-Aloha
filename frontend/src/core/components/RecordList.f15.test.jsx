import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'

// F15 work, step 3 (page content audit, findings 11 to 17 and 51): shared register with
// filters in the address, rows as links, pages and skeleton; two-column creation
// form that says what is missing.
vi.mock('../../api', () => ({ api: {}, getUser: () => ({ username: 'u', displayName: 'U', role: 'Manager' }) }))
vi.mock('../usePerimeters', () => ({ default: () => [] }))
vi.mock('../useManagesPerimeter', () => ({ default: () => true }))
vi.mock('./TypingSuggestions', () => ({ default: ({ text }) => <p>Similar cases à “{text}”</p> }))

const { default: RecordList } = await import('./RecordList')

const row = id => ({ id, reference: `INC-2026-${String(id).padStart(4, '0')}`, title: `Incident ${id}`, status: 'New' })
let page
beforeEach(() => { page = vi.fn(() => Promise.resolve({ items: [row(5), row(6)], total: 60 })) })
afterEach(cleanup)

const config = (extra = {}) => ({
  title: 'Incidents', sub: '', basePath: '/incidents', empty: 'Aucun incident.', ownerLabel: 'Assigned to me',
  statuses: [{ value: 'New' }, { value: 'In progress' }], columns: [],
  fields: [{ key: 'title', label: 'Title', required: true }, { key: 'impact', label: 'Impact', type: 'select', options: ['Low', 'High'], required: true }],
  createLabel: '+ Report an incident', createTitle: 'Report an incident',
  api: { page: (...a) => page(...a), create: vi.fn() }, ...extra,
})
function Where() { const l = useLocation(); return <output data-testid="where">{l.pathname + l.search}</output> }
const renderAt = (url, c = config()) => render(
  <MemoryRouter initialEntries={[url]}>
    <Routes>
      <Route path="/incidents" element={<><RecordList config={c} /><Where /></>} />
      <Route path="/incidents/:id" element={<><p>Fiche</p><Where /></>} />
    </Routes>
  </MemoryRouter>)
const where = () => screen.getByTestId('where').textContent

it('findings 12, 15: the filters, the search, the page and a predefined view are read from the address and sent to the API', async () => {
  renderAt('/incidents?status=In+progress&q=vpn&mine=1&page=2&major=1')
  await screen.findByText('Incident 5')
  expect(page).toHaveBeenCalledWith({ status: 'In progress', q: 'vpn', major: '1', owner: 'me', page: 2, size: 25 })
  expect(screen.getByLabelText('Status').value).toBe('In progress')
  expect(screen.getByLabelText('Search').value).toBe('vpn')
  expect(screen.getByLabelText('Assigned to me').checked).toBe(true)
  expect(screen.getByText('26–50 of 60')).toBeTruthy()
})

it('finding 12: changing page keeps the filters; changing filter brings back the first page', async () => {
  renderAt('/incidents?status=New&page=2')
  await screen.findByText('Incident 5')
  fireEvent.click(screen.getByRole('button', { name: 'Next ›' }))
  await waitFor(() => expect(where()).toBe('/incidents?status=New&page=3'))
  await waitFor(() => expect(page).toHaveBeenLastCalledWith({ status: 'New', page: 3, size: 25 }))
  fireEvent.change(screen.getByLabelText('Status'), { target: { value: 'In progress' } })
  await waitFor(() => expect(where()).toBe('/incidents?status=In+progress'))
  await waitFor(() => expect(page).toHaveBeenLastCalledWith({ status: 'In progress', page: 1, size: 25 }))
  fireEvent.change(screen.getByLabelText('Search'), { target: { value: ' imprimante ' } })
  fireEvent.submit(screen.getByRole('search', { name: 'Filter: Incidents' }))
  await waitFor(() => expect(where()).toBe('/incidents?status=In+progress&q=imprimante'))
})

it('findings 11, 14: a skeleton while loading, then rows that are real links', async () => {
  let resolve
  page = vi.fn(() => new Promise(r => { resolve = r }))
  const { container } = renderAt('/incidents')
  expect(container.querySelector('table').getAttribute('aria-busy')).toBe('true')
  expect(container.querySelectorAll('tr.skeleton-row')).toHaveLength(3)
  resolve({ items: [row(5)], total: 1 })
  const link = await screen.findByRole('link', { name: 'INC-2026-0005' })
  expect(link.getAttribute('href')).toBe('/incidents/5')
  expect(screen.getByRole('link', { name: 'Incident 5' }).getAttribute('href')).toBe('/incidents/5')
  expect(container.querySelector('table').getAttribute('aria-busy')).toBeNull()
  expect(container.querySelectorAll('tr.skeleton-row')).toHaveLength(0)
  // A single page: no pagination.
  expect(screen.queryByRole('navigation', { name: 'Register pages' })).toBeNull()
  fireEvent.click(link)
  expect(await screen.findByText('Fiche')).toBeTruthy()
})

it('a register without pagination on the API side reads the whole list, without pages', async () => {
  const list = vi.fn(() => Promise.resolve(Array.from({ length: 30 }, (_, i) => row(i + 1))))
  renderAt('/incidents?status=New', config({ api: { list, create: vi.fn() } }))
  await screen.findByText('Incident 30')
  expect(list).toHaveBeenCalledWith({ status: 'New' })
  expect(screen.queryByRole('navigation', { name: 'Register pages' })).toBeNull()
})

it('findings 16, 51: the two-column creation says what is missing, and the practice-specific follow-up follows the creation', async () => {
  const create = vi.fn(dto => Promise.resolve({ id: 42, ...dto }))
  const afterCreate = vi.fn(() => Promise.resolve())
  renderAt('/incidents?new=1', config({
    suggestOnTyping: true, afterCreate,
    api: { page: (...a) => page(...a), create },
    createExtras: ({ merge }) => <button type="button" onClick={() => merge({ _parent: 'INC-2026-0001' })}>Same outage</button>,
  }))
  const aside = await screen.findByRole('complementary', { name: 'Typing help' })
  const save = screen.getByRole('button', { name: 'Save' })
  expect(save.disabled).toBe(true)
  expect(screen.getByText('To fill in: Title, Impact.')).toBeTruthy()
  fireEvent.change(screen.getByLabelText(/^Title/), { target: { value: 'VPN injoignable' } })
  fireEvent.change(screen.getByLabelText(/^Impact/), { target: { value: 'High' } })
  expect(within(aside).getByText('Similar cases à “VPN injoignable”')).toBeTruthy()
  // What fills in the fields (triage suggestions, "same outage") first: the similar cases, sometimes long, follow.
  expect([...aside.children].map(e => e.textContent)).toEqual(['Same outage', 'Similar cases à “VPN injoignable”'])
  expect(screen.queryByText(/À renseigner/)).toBeNull()
  fireEvent.click(within(aside).getByRole('button', { name: 'Same outage' }))
  expect(screen.getByText('Will be attached to INC-2026-0001.')).toBeTruthy()
  fireEvent.click(save)
  expect(await screen.findByText('Fiche')).toBeTruthy()
  expect(create.mock.calls[0][0]).toMatchObject({ title: 'VPN injoignable', impact: 'High' })
  expect(afterCreate).toHaveBeenCalledWith(expect.objectContaining({ id: 42 }), expect.objectContaining({ _parent: 'INC-2026-0001' }))
  expect(where()).toBe('/incidents/42')
})

it('finding 34: a record field in the address prefills the form, without filtering the register', async () => {
  renderAt('/incidents?new=1&impact=Faible')
  expect(await screen.findByRole('heading', { name: 'Report an incident' })).toBeTruthy()
  expect(screen.getByLabelText(/^Impact/).value).toBe('Low')
  await waitFor(() => expect(page).toHaveBeenCalledWith({ page: 1, size: 25 }))
  // Back to the register: the prefill and `nouveau` leave the address, the list comes back.
  fireEvent.click(screen.getByRole('button', { name: '← Back to the register' }))
  await waitFor(() => expect(where()).toBe('/incidents'))
  expect(await screen.findByText('Incident 5')).toBeTruthy()
})

it('one card per row on a phone: each value carries the name of its column, reference, title and status have their place', async () => {
  renderAt('/incidents', config({ columns: [{ h: 'Priority', v: () => 'P2' }, { h: 'Service', v: () => 'Messagerie' }] }))
  const line = (await screen.findByText('Incident 5')).closest('tr')
  expect(line.closest('table').className).toContain('cards')
  expect([...line.children].map(c => c.dataset.cell ?? c.dataset.label)).toEqual(['ref', 'title', 'Priority', 'Service', 'status'])
})

// Design audit of 2026-12-11, A16: a filter without a result does not say that the register is empty.
it('tells an empty register from a filter without a result, and offers to clear the filters', async () => {
  page = vi.fn(() => Promise.resolve({ items: [], total: 0 }))
  renderAt('/incidents')
  // Empty register: the empty state carries the only creation button (the bar does not show a second one), and no order.
  expect(await screen.findByRole('heading', { name: 'Aucun incident' })).toBeTruthy()
  expect(screen.getAllByRole('button', { name: '+ Report an incident' })).toHaveLength(1)
  expect(screen.getByRole('button', { name: '+ Report an incident' }).closest('.empty-state')).toBeTruthy()
  expect(screen.queryByText('Most recent first.')).toBeNull()
  expect(screen.queryByRole('table')).toBeNull()
  expect(screen.queryByText(/Nothing ne correspond/)).toBeNull()
  cleanup()
  renderAt('/incidents?q=vpn&status=In+progress')
  expect(await screen.findByRole('heading', { name: 'Nothing matches these filters' })).toBeTruthy()
  expect(screen.queryByRole('heading', { name: 'Aucun incident' })).toBeNull()
  // Filtered: the creation button stays in the bar.
  expect(screen.getByRole('button', { name: '+ Report an incident' }).closest('.registry-toolbar')).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Clear the filters' }))
  await waitFor(() => expect(where()).toBe('/incidents'))
  expect(await screen.findByRole('heading', { name: 'Aucun incident' })).toBeTruthy()
})

it('A16: an empty register without the right to create shows no button; a described empty state can explain itself', async () => {
  page = vi.fn(() => Promise.resolve({ items: [], total: 0 }))
  renderAt('/incidents', config({ noCreate: true, empty: { title: 'No notification', text: 'Elle naît de la qualification d’un incident.' } }))
  expect(await screen.findByRole('heading', { name: 'No notification' })).toBeTruthy()
  expect(screen.getByText('Elle naît de la qualification d’un incident.')).toBeTruthy()
  expect(screen.queryByRole('button', { name: '+ Report an incident' })).toBeNull()
})

it('design audit, A33: a register can name its field and its button ("Filter the articles")', async () => {
  renderAt('/incidents', config({ searchLabel: 'Filter the articles', searchSubmit: 'Filter' }))
  await screen.findByText('Incident 5')
  expect(screen.getByLabelText('Filter the articles')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Filter' })).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Search' })).toBeNull()
})

it('design audit, A21: the shared pagination disappears when everything fits on one page', async () => {
  page = vi.fn(() => Promise.resolve({ items: [row(5)], total: 1 }))
  renderAt('/incidents')
  await screen.findByText('Incident 5')
  expect(screen.queryByRole('navigation', { name: 'Register pages' })).toBeNull()
})

// Design audit, A25: the register states its order and sorts by its headers; the sort lives in the address.
it('A25: the default order is written; a sortable header cycles ascending, descending, default', async () => {
  const c = config({ columns: [{ h: 'Priority', sort: 'priority', v: () => 'P3' }, { h: 'Service', v: () => '—' }] })
  renderAt('/incidents?status=New&page=2', c)
  await screen.findByText('Incident 5')
  expect(screen.getByText('Most recent first.')).toBeTruthy()
  const header = name => screen.getByRole('columnheader', { name: new RegExp('^' + name) })
  expect(header('Priority').getAttribute('aria-sort')).toBe('none')
  // A column without a sort key stays an inert header.
  expect(within(header('Service')).queryByRole('button')).toBeNull()
  expect(header('Service').hasAttribute('aria-sort')).toBe(false)

  fireEvent.click(within(header('Priority')).getByRole('button'))
  // Sorting brings back the first page and keeps the filters.
  await waitFor(() => expect(where()).toBe('/incidents?status=New&sort=priority'))
  await waitFor(() => expect(page).toHaveBeenLastCalledWith({ status: 'New', sort: 'priority', page: 1, size: 25 }))
  expect(header('Priority').getAttribute('aria-sort')).toBe('ascending')
  expect(screen.getByText(/Sorted by priority, order ascending\./)).toBeTruthy()

  fireEvent.click(within(header('Priority')).getByRole('button'))
  await waitFor(() => expect(where()).toBe('/incidents?status=New&sort=-priority'))
  expect(header('Priority').getAttribute('aria-sort')).toBe('descending')
  expect(screen.getByText(/order descending\./)).toBeTruthy()

  fireEvent.click(within(header('Priority')).getByRole('button'))
  await waitFor(() => expect(where()).toBe('/incidents?status=New'))
  expect(screen.getByText('Most recent first.')).toBeTruthy()
})

it('A25: Reference and Status sort in every register; "Back to most recent" removes the sort', async () => {
  renderAt('/incidents?sort=-status')
  await screen.findByText('Incident 5')
  expect(page).toHaveBeenLastCalledWith({ sort: '-status', page: 1, size: 25 })
  expect(screen.getByRole('columnheader', { name: /^Status/ }).getAttribute('aria-sort')).toBe('descending')
  expect(screen.getByRole('columnheader', { name: /^Reference/ }).getAttribute('aria-sort')).toBe('none')
  fireEvent.click(screen.getByRole('button', { name: 'Back to most recent' }))
  await waitFor(() => expect(where()).toBe('/incidents'))
})

it('A25: a sort alone is not a filter — the empty register keeps its message', async () => {
  page = vi.fn(() => Promise.resolve({ items: [], total: 0 }))
  renderAt('/incidents?sort=reference')
  expect(await screen.findByRole('heading', { name: 'Aucun incident' })).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Clear the filters' })).toBeNull()
})

// Review of #633 (ANDRANA): a configuration without `empty`, or without a title, does not make the empty state fail.
it('A16: without empty-state text, the empty register says "No record"', async () => {
  page = vi.fn(() => Promise.resolve({ items: [], total: 0 }))
  renderAt('/incidents', config({ empty: undefined }))
  expect(await screen.findByRole('heading', { name: 'No record' })).toBeTruthy()
  expect(screen.getByRole('button', { name: '+ Report an incident' }).closest('.empty-state')).toBeTruthy()
  cleanup()
  renderAt('/incidents', config({ empty: { text: 'Explication seule.' } }))
  expect(await screen.findByRole('heading', { name: 'No record' })).toBeTruthy()
  expect(screen.getByText('Explication seule.')).toBeTruthy()
})
