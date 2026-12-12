import React from 'react'
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { resetFeatures } from '../features'

// Audit de la console du 2026-12-07 : défauts corrigés sans changer le design (C3, C4, C9, C10, C12, C13).
const item = (type, id, reference, title, status) => ({ type, id, reference, title, status })
const manager = {
  role: 'Manager', username: 'chef', myProblems: [], myActions: [], mySlaIncidents: [], myAssignments: [],
  management: {
    toQualify: [], inAnalysisNoRootCause: [], knownErrorsNoAction: [], overdueActions: [], majorIncidents: [], slaIncidents: [],
    reviewsDue: [], regulatory: [], probableOutages: [],
    decisions: [item('change', 112, 'CHG-2026-0112', 'Mise à jour du noyau du cluster', 'Demandé')],
    staging: { toReconcile: 12, conflicts: 2, unknown: 3 },
    assistedCmdb: { total: 10, tasks: [{ task: 'rename', label: 'Renommer', count: 10 }] },
  },
}

const get = vi.fn()
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'chef', displayName: 'Chef Projet', role: 'Manager' }),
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

it('C12 : Décisions compte les actifs du sas, pas ses vues, comme le compteur du menu', async () => {
  get.mockResolvedValue(manager)
  renderAt()
  await screen.findByText('Décisions', { selector: 'h2' })
  // 1 décision + 10 propositions + 14 actifs (12 à rapprocher, 2 en conflit) ; avant : 2 vues.
  expect(tile('Décisions').querySelector('.c-tile-n').textContent).toBe('25')
  const sas = screen.getByText('Découverte : actifs à traiter').closest('h3')
  expect(sas.querySelector('.c-count').textContent).toBe('14')
})

it('C3 : choisir une tuile inscrit son groupe dans l’adresse', async () => {
  get.mockResolvedValue(manager)
  renderAt()
  await screen.findByText('Décisions', { selector: 'h2' })
  fireEvent.click(tile('Décisions'))
  expect(screen.getByTestId('where').textContent).toBe('#decisions')
  expect(scrolled).toContain('decisions')
})

it('C3 : au retour d’une fiche, la console rouvre sur le groupe de l’adresse', async () => {
  get.mockResolvedValue(manager)
  renderAt('/#decisions')
  await screen.findByText('Décisions', { selector: 'h2' })
  // Le défilement part d'un effet, après l'affichage du titre : on l'attend au lieu de le lire aussitôt (le test
  // échouait par intermittence, sur un poste chargé comme en CI).
  await waitFor(() => expect(scrolled).toEqual(['decisions']))
})

it('C9 et C10 : `.main` encadre les éléments positionnés ; compteur des listes lisible en clair', () => {
  const css = readFileSync(resolve(process.cwd(), 'src/styles.css'), 'utf8')
  expect(css).toMatch(/^\.main \{ position: relative;/m)
  expect(css).toMatch(/^ {2}color: var\(--tone\); background: color-mix\(in srgb, var\(--tone\) 8%, transparent\);$/m)
  expect(css).toMatch(/^\.dark \.c-count \{ background: color-mix\(in srgb, var\(--tone\) 16%, transparent\); \}$/m)
})

it('C4 : une tuile à zéro est un résumé lisible, pas un lien inerte dans l’ordre de tabulation', async () => {
  get.mockResolvedValue(manager)
  renderAt()
  await screen.findByText('Décisions', { selector: 'h2' })
  const relances = tile('Relances')   // aucun motif de relance : 0
  expect(relances.querySelector('.c-tile-n').textContent).toBe('0')
  expect(relances.tagName).toBe('DIV')
  expect(relances.hasAttribute('href')).toBe(false)
  expect(relances.hasAttribute('aria-disabled')).toBe(false)
  expect(screen.queryByRole('link', { name: /Relances/ })).toBeNull()
  expect(screen.getByRole('link', { name: /Décisions/ }).getAttribute('href')).toBe('#decisions')
  const css = readFileSync(resolve(process.cwd(), 'src/styles.css'), 'utf8')
  expect(css).toMatch(/^\.c-tile\.is-zero \.c-tile-n \{ color: var\(--text-tertiary\); \}$/m)
  expect(css).not.toMatch(/\.c-tile\.is-zero \{ pointer-events: none; \}/)
})

it('C13 : la légende d’Urgent dit ce que l’Utilisateur y trouve, sans pannes ni incidents majeurs', async () => {
  get.mockResolvedValue({ role: 'User', username: 'chef', myProblems: [], myActions: [], mySlaIncidents: [], myAssignments: [], management: null })
  renderAt()
  await screen.findByText('Urgent', { selector: '.c-tile-l' })
  expect(tile('Urgent').querySelector('.c-tile-c').textContent).toBe('Mes retards et SLA en risque')
  cleanup()
  get.mockResolvedValue(manager)
  renderAt()
  await screen.findByText('Décisions', { selector: 'h2' })
  expect(tile('Urgent').querySelector('.c-tile-c').textContent).toBe('Retards, pannes et incidents majeurs')
})
