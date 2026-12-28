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
  getUser: () => ({ username: 'u', displayName: 'Utilisateur', role }),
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

describe('Coque : lien d’évitement', () => {
  it('« Aller au contenu » est le premier lien de la page et porte le foyer sur le contenu', () => {
    renderAt('/')
    const skip = screen.getByRole('link', { name: 'Aller au contenu' })
    expect(document.querySelector('a[href], button')).toBe(skip)
    fireEvent.click(skip)
    expect(document.activeElement).toBe(screen.getByRole('main'))
    expect(document.activeElement.id).toBe('contenu')
  })
})

describe('NAV-01 : le rail d’espaces', () => {
  it.each([
    ['User', ['Pilotage', 'Reconstruction', 'Cartographie', 'Conformité', 'Pratiques', 'Projets', 'Réglages']],
    ['Admin', ['Pilotage', 'Reconstruction', 'Cartographie', 'Conformité', 'Pratiques', 'Projets', 'Réglages']],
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
    expect(sections()).toEqual(['Serveur MCP'])
    expect(within(panel()).getByRole('link', { name: 'Mes jetons d’accès' }).getAttribute('href')).toBe('/preferences/tokens')
  })
})

describe('NAV-02 : le panneau suit la page ouverte', () => {
  it('l’espace de la page ouverte est affiché et marqué dans le rail', () => {
    role = 'User'
    renderAt('/assessments/3')
    expect(panelTitle()).toBe('Conformité')
    const button = within(sidebar()).getByRole('button', { name: 'Conformité' })
    expect(button.getAttribute('aria-current')).toBe('true')
    expect(button.getAttribute('aria-pressed')).toBe('true')
    expect(within(panel()).getByRole('link', { name: 'Évaluations' }).getAttribute('aria-current')).toBe('page')
  })

  it('choisir un espace dans le rail montre son arbre sans changer de page ; une page d’ailleurs le fait suivre', () => {
    role = 'User'
    renderAt('/incidents')
    expect(panelTitle()).toBe('Pratiques')
    fireEvent.click(within(sidebar()).getByRole('button', { name: 'Projets' }))
    expect(panelTitle()).toBe('Projets')
    expect(screen.getByTestId('where').textContent).toBe('/incidents')
    // Le rail garde la marque de l'espace de la page.
    expect(within(sidebar()).getByRole('button', { name: 'Pratiques' }).getAttribute('aria-current')).toBe('true')
    fireEvent.click(within(panel()).getByRole('link', { name: 'Projets' }))
    expect(panelTitle()).toBe('Projets')
    fireEvent.click(within(sidebar()).getByRole('button', { name: 'Pilotage' }))
    fireEvent.click(within(panel()).getByRole('link', { name: 'Reporting' }))
    expect(screen.getByTestId('where').textContent).toBe('/reports')
    expect(panelTitle()).toBe('Pilotage')
  })

  it('les sous-entrées sont toujours visibles ; une seule est la page ouverte', () => {
    role = 'User'
    renderAt('/problems?' + new URLSearchParams({ status: 'Erreur connue' }))
    expect(currentChips()).toEqual(['Erreurs connues'])
    // Sous-entrées d'un autre module, visibles sans l'ouvrir.
    expect(within(panel()).getByRole('link', { name: 'Calendrier des changements' })).toBeTruthy()
    cleanup()
    renderAt('/problems/12')
    expect(currentChips()).toEqual(['Registre des problèmes'])
  })

  it('les sous-entrées réservées suivent le rôle', () => {
    role = 'User'
    renderAt('/configuration')
    expect(within(panel()).queryByRole('link', { name: 'Sas de staging' })).toBeNull()
    cleanup()
    role = 'Manager'
    renderAt('/configuration')
    expect(within(panel()).getByRole('link', { name: 'Sas de staging' })).toBeTruthy()
  })

  it('Réglages : Mon compte, Paramétrage et Administration en sous-groupes pour l’Admin', () => {
    role = 'Admin'
    renderAt('/admin/health')
    expect(panelTitle()).toBe('Réglages')
    expect(sections()).toEqual(['Mon compte', 'Paramétrage', 'Administration'])
    expect([...panel().querySelectorAll('.nav-subhead')].map((p) => p.textContent)).toEqual(['Accès', 'Plateforme', 'Traçabilité et données'])
    expect(within(panel()).getByRole('link', { name: 'Santé' }).getAttribute('aria-current')).toBe('page')
    cleanup()
    role = 'User'
    renderAt('/preferences')
    expect(sections()).toEqual(['Mon compte'])
  })
})

describe('NAV-04 : compteurs des files', () => {
  it('un gestionnaire voit le nombre d’actifs du sas et de propositions à décider', async () => {
    role = 'Manager'
    features = ['assisted-cmdb']
    counters = { staging: 12, assistedCmdb: 6 }
    renderAt('/configuration')
    const staging = await within(panel()).findByRole('link', { name: /Sas de staging/ })
    await waitFor(() => expect(staging.textContent).toBe('Sas de staging12 à traiter'))
    await waitFor(() => expect(within(panel()).getByRole('link', { name: /CMDB assistée/ }).textContent).toBe('CMDB assistéeAssisté6 à traiter'))
  })

  it('un compteur à zéro ne s’affiche pas', async () => {
    role = 'Manager'
    renderAt('/configuration')
    await waitFor(() => expect(within(panel()).getByRole('link', { name: 'Sas de staging' }).textContent).toBe('Sas de staging'))
    expect(panel().querySelector('.nav-count')).toBeNull()
  })
})
