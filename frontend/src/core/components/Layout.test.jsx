import React from 'react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'
import { resetFeatures } from '../features'
import { resetNavCounters } from '../useNavCounters'
import { resetNavMemory } from '../navMemory'

// Navigation en espaces (ADR-0027) : rail, panneau contextuel, compteurs, Assistance.
let role = 'User'
let features = []
let counters = { staging: 0, assistedCmdb: 0 }
vi.mock('../../api', () => ({
  api: {
    features: () => Promise.resolve(features),
    console: { counters: () => Promise.resolve(counters) },
  },
  getUser: () => ({ username: 'u', displayName: 'User', role }),
}))

const { default: Layout } = await import('./Layout')

function Where() {
  const l = useLocation()
  return <p data-testid="where">{l.pathname + l.search + l.hash}</p>
}
const renderAt = (url) => render(
  <MemoryRouter initialEntries={[url]}>
    <Routes><Route path="*" element={<Layout />}><Route path="*" element={<Where />} /></Route></Routes>
  </MemoryRouter>
)
const sidebar = () => document.querySelector('.sidebar')
const panel = () => document.getElementById('nav-panel')
const railButtons = () => [...sidebar().querySelectorAll('.space-rail .rail-btn[aria-pressed]')].map((b) => b.getAttribute('aria-label'))
const panelTitle = () => panel().querySelector('.panel-title').textContent
const sections = () => [...panel().querySelectorAll('.nav-section')].map((p) => p.textContent)
const currentChips = () => [...panel().querySelectorAll('.nav-chip[aria-current="page"]')].map((a) => a.getAttribute('aria-label') ?? a.textContent)

beforeEach(() => {
  localStorage.clear()
  resetFeatures()
  resetNavCounters()
  resetNavMemory()
  features = []
  counters = { staging: 0, assistedCmdb: 0 }
})
afterEach(cleanup)

describe('NAV-01 : le rail d’espaces', () => {
  it.each([
    ['User', ['Steering', 'Practices', 'Projects', 'Compliance', 'Settings']],
    ['Admin', ['Steering', 'Practices', 'Projects', 'Compliance', 'Settings']],
  ])('un %s voit les espaces %j (sans fonctionnalité assistée, pas d’Assistance)', (r, expected) => {
    role = r
    renderAt('/')
    expect(railButtons()).toEqual(expected)
  })

  it('l’Assistance apparaît dès qu’une fonctionnalité assistée est activée', async () => {
    role = 'User'
    features = ['mcp-server']
    renderAt('/')
    await waitFor(() => expect(railButtons()).toContain('Assistance'))
    fireEvent.click(within(sidebar()).getByRole('button', { name: 'Assistance' }))
    expect(panelTitle()).toBe('Assistance')
    expect(sections()).toEqual(['MCP server'])
    expect(within(panel()).getByRole('link', { name: 'My access tokens' }).getAttribute('href')).toBe('/preferences/tokens')
  })
})

describe('NAV-02 : le panneau suit la page ouverte', () => {
  it('l’espace de la page ouverte est affiché et marqué dans le rail', () => {
    role = 'User'
    renderAt('/assessments/3')
    expect(panelTitle()).toBe('Compliance')
    const button = within(sidebar()).getByRole('button', { name: 'Compliance' })
    expect(button.getAttribute('aria-current')).toBe('true')
    expect(button.getAttribute('aria-pressed')).toBe('true')
    expect(within(panel()).getByRole('link', { name: 'Assessments' }).getAttribute('aria-current')).toBe('page')
  })

  it('choisir un espace dans le rail montre son arbre sans changer de page ; une page d’ailleurs le fait suivre', () => {
    role = 'User'
    renderAt('/incidents')
    expect(panelTitle()).toBe('Practices')
    fireEvent.click(within(sidebar()).getByRole('button', { name: 'Projects' }))
    expect(panelTitle()).toBe('Projects')
    expect(screen.getByTestId('where').textContent).toBe('/incidents')
    // Le rail garde la marque de l'espace de la page.
    expect(within(sidebar()).getByRole('button', { name: 'Practices' }).getAttribute('aria-current')).toBe('true')
    fireEvent.click(within(panel()).getByRole('link', { name: 'Projects' }))
    expect(panelTitle()).toBe('Projects')
    fireEvent.click(within(sidebar()).getByRole('button', { name: 'Steering' }))
    fireEvent.click(within(panel()).getByRole('link', { name: 'Reporting' }))
    expect(screen.getByTestId('where').textContent).toBe('/reports')
    expect(panelTitle()).toBe('Steering')
  })

  it('les sous-entrées sont toujours visibles ; une seule est la page ouverte', () => {
    role = 'User'
    renderAt('/problems?' + new URLSearchParams({ status: 'Known error' }))
    expect(currentChips()).toEqual(['Known errors'])
    // Sous-entrées d'un autre module, visibles sans l'ouvrir.
    expect(within(panel()).getByRole('link', { name: 'Change schedule' })).toBeTruthy()
    cleanup()
    renderAt('/problems/12')
    expect(currentChips()).toEqual(['Problem register'])
  })

  it('les sous-entrées réservées suivent le rôle', () => {
    role = 'User'
    renderAt('/configuration')
    expect(within(panel()).queryByRole('link', { name: 'Staging area' })).toBeNull()
    cleanup()
    role = 'Manager'
    renderAt('/configuration')
    expect(within(panel()).getByRole('link', { name: 'Staging area' })).toBeTruthy()
  })

  it('Réglages : Mon compte, Paramétrage et Administration en sous-groupes pour l’Admin', () => {
    role = 'Admin'
    renderAt('/admin/health')
    expect(panelTitle()).toBe('Settings')
    expect(sections()).toEqual(['My account', 'Settings', 'Administration'])
    expect([...panel().querySelectorAll('.nav-subhead')].map((p) => p.textContent)).toEqual(['Access', 'Platform', 'Traceability and data'])
    expect(within(panel()).getByRole('link', { name: 'Health' }).getAttribute('aria-current')).toBe('page')
    cleanup()
    role = 'User'
    renderAt('/preferences')
    expect(sections()).toEqual(['My account'])
  })
})

describe('NAV-04 : compteurs des files', () => {
  it('un gestionnaire voit le nombre d’actifs du sas et de propositions à décider', async () => {
    role = 'Manager'
    features = ['assisted-cmdb']
    counters = { staging: 12, assistedCmdb: 6 }
    renderAt('/configuration')
    const staging = await within(panel()).findByRole('link', { name: /Staging area/ })
    await waitFor(() => expect(staging.textContent).toBe('Staging area12 to handle'))
    await waitFor(() => expect(within(panel()).getByRole('link', { name: /Assisted CMDB/ }).textContent).toBe('Assisted CMDB6 to handle'))
  })

  it('un compteur à zéro ne s’affiche pas', async () => {
    role = 'Manager'
    renderAt('/configuration')
    await waitFor(() => expect(within(panel()).getByRole('link', { name: 'Staging area' }).textContent).toBe('Staging area'))
    expect(panel().querySelector('.nav-count')).toBeNull()
  })
})
