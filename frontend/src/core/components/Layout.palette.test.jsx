import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'
import { resetFeatures } from '../features'
import { noteVisit, resetNavMemory } from '../navMemory'

// NAV-03 : palette « Aller à » (Ctrl K) ; NAV-05 : « + Nouveau » ; NAV-06 : épinglés et récents.
let role = 'User'
let features = []
const resolve = vi.fn()
vi.mock('../../api', () => ({
  api: {
    features: () => Promise.resolve(features),
    links: { resolve: (r) => resolve(r) },
  },
  getUser: () => ({ username: 'u', displayName: 'User', role }),
}))

const { default: Layout } = await import('./Layout')

function Where() {
  const l = useLocation()
  return <p data-testid="where">{l.pathname + l.search}</p>
}
const renderAt = (url) => render(
  <MemoryRouter initialEntries={[url]}>
    <Routes><Route path="*" element={<Layout />}><Route path="*" element={<Where />} /></Route></Routes>
  </MemoryRouter>
)
const where = () => screen.getByTestId('where').textContent
const palette = () => screen.getByRole('dialog', { name: 'Go to' })
const input = () => within(palette()).getByRole('combobox')
const options = () => within(palette()).queryAllByRole('option').map((o) => o.querySelector('.palette-label').textContent)
const sidebar = () => document.querySelector('.sidebar')

beforeEach(() => { localStorage.clear(); resetFeatures(); resetNavMemory(); features = []; role = 'User'; resolve.mockReset() })
afterEach(cleanup)

it('Ctrl K ouvre la palette ; elle trouve une page sans accents et l’ouvre avec Entrée', () => {
  renderAt('/')
  fireEvent.keyDown(document, { key: 'k', ctrlKey: true })
  expect(document.activeElement).toBe(input())
  fireEvent.change(input(), { target: { value: 'schedule' } })
  expect(options()[0]).toBe('Change schedule')
  fireEvent.keyDown(input(), { key: 'Enter' })
  expect(screen.queryByRole('dialog', { name: 'Go to' })).toBeNull()
  expect(where()).toBe('/changes/schedule')
})

it('les flèches choisissent ; Échap ferme sans naviguer', () => {
  renderAt('/')
  fireEvent.click(within(sidebar()).getByRole('button', { name: 'Go to (Ctrl K)' }))
  fireEvent.change(input(), { target: { value: 'register' } })
  const first = input().getAttribute('aria-activedescendant')
  fireEvent.keyDown(input(), { key: 'ArrowDown' })
  expect(input().getAttribute('aria-activedescendant')).not.toBe(first)
  fireEvent.keyDown(input(), { key: 'Escape' })
  expect(screen.queryByRole('dialog', { name: 'Go to' })).toBeNull()
  expect(where()).toBe('/')
})

it('une page réservée n’est pas proposée à qui ne la voit pas', () => {
  renderAt('/')
  fireEvent.keyDown(document, { key: 'K', metaKey: true })
  fireEvent.change(input(), { target: { value: 'health' } })
  expect(options()).not.toContain('Health')
  cleanup()
  role = 'Admin'
  renderAt('/')
  fireEvent.keyDown(document, { key: 'k', ctrlKey: true })
  fireEvent.change(input(), { target: { value: 'health' } })
  expect(options()).toContain('Health')
})

it('une référence ouvre sa fiche ; hors de ses périmètres, la palette le dit', async () => {
  resolve.mockResolvedValueOnce({ type: 'ci', id: 11, reference: 'CI-2026-0011', title: 'srvpaie1' })
  renderAt('/')
  fireEvent.keyDown(document, { key: 'k', ctrlKey: true })
  fireEvent.change(input(), { target: { value: 'ci-2026-0011' } })
  expect(options()[0]).toBe('Open CI-2026-0011')
  fireEvent.keyDown(input(), { key: 'Enter' })
  await waitFor(() => expect(where()).toBe('/configuration/11'))
  expect(resolve).toHaveBeenCalledWith('ci-2026-0011')

  resolve.mockRejectedValueOnce(new Error('HTTP 404'))
  fireEvent.keyDown(document, { key: 'k', ctrlKey: true })
  fireEvent.change(input(), { target: { value: 'INC-2026-9999' } })
  fireEvent.keyDown(input(), { key: 'Enter' })
  expect(await within(palette()).findByRole('alert')).toHaveProperty('textContent', 'No record “INC-2026-9999” in your perimeters.')
  expect(where()).toBe('/configuration/11')
})

it('sans saisie, la palette propose d’abord les fiches récentes', () => {
  noteVisit({ href: '/incidents/7', reference: 'INC-2026-0007', title: 'Lenteurs ERP' })
  renderAt('/')
  fireEvent.keyDown(document, { key: 'k', ctrlKey: true })
  expect(options()[0]).toBe('Lenteurs ERP')
})

it('« + Nouveau » liste les créations permises et ouvre le formulaire du registre', async () => {
  features = ['assisted-ticket-triage']
  renderAt('/')
  fireEvent.click(within(sidebar()).getByRole('button', { name: 'New' }))
  const menu = document.getElementById('new-menu')
  expect(within(menu).queryByRole('link', { name: /NIS 2 assessment/ })).toBeNull()
  // Le tri assisté activé : la création d'un incident porte la pastille.
  await waitFor(() => expect(within(menu).getByRole('link', { name: /^Incident/ }).textContent).toBe('IncidentAssisted'))
  fireEvent.click(within(menu).getByRole('link', { name: /^Incident/ }))
  expect(where()).toBe('/incidents?new=1')
  expect(document.getElementById('new-menu')).toBeNull()
})

it('épingler la page ouverte, la retrouver dans Pilotage, la retirer', () => {
  noteVisit({ href: '/problems/12', reference: 'PRB-2026-0012', title: 'Coupures VPN' })
  renderAt('/problems/12')
  fireEvent.click(within(sidebar()).getByRole('button', { name: 'Steering' }))
  const panel = document.getElementById('nav-panel')
  expect(within(panel).getByText('Pin a page or a record to find it here.')).toBeTruthy()
  fireEvent.click(within(panel).getByRole('button', { name: 'Pin the open page' }))
  expect(within(panel).getAllByRole('link', { name: /Coupures VPN/ })).toHaveLength(2)
  expect(JSON.parse(localStorage.getItem('s-aloha-nav-pinned'))).toEqual([{ href: '/problems/12', label: 'Coupures VPN', reference: 'PRB-2026-0012' }])
  fireEvent.click(within(panel).getByRole('button', { name: 'Unpin “Coupures VPN” from pinned items' }))
  expect(within(panel).getAllByRole('link', { name: /Coupures VPN/ })).toHaveLength(1)
})
