import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import ProblemDetail from './ProblemDetail'

// Un problème sans analyse ni action : c'est le cas où démarrer la PREMIÈRE
// analyse faisait planter l'onglet (B1, revue du 2026-10-06).
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'hery.rakoto', displayName: 'Hery Rakoto', role: 'Admin' }),
  api: {
    problems: {
      get: () => Promise.resolve({
        id: 1, reference: 'PRB-2026-0001', title: 'Lenteurs messagerie', description: '',
        status: 'New', impact: 'Medium', urgency: 'Medium', priority: 'P3', category: '',
        affectedService: '', createdByDisplayName: 'Hery Rakoto', createdAt: '2026-10-06T08:00:00Z',
        analyses: [], actions: []
      })
    },
    analyses: { create: vi.fn(), update: vi.fn() },
    links: { list: () => Promise.resolve([]), create: vi.fn(), remove: vi.fn() },
    search: { similar: () => Promise.resolve([]) }
  }
}))

const renderDetail = () => render(
  <MemoryRouter initialEntries={['/problems/1']}>
    <Routes><Route path="/problems/:id" element={<ProblemDetail />} /></Routes>
  </MemoryRouter>
)

afterEach(cleanup)

describe('Analyse de cause racine — démarrer une analyse (B1)', () => {
  it.each([
    ['+ 5 Whys', 'Problem statement'],
    ['+ Ishikawa (6M)', 'Method'],
    ['+ Fault tree analysis (FTA)', 'Root cause identified'],
  ])('“%s” ouvre l\'éditeur sans planter', async (button, expected) => {
    renderDetail()
    fireEvent.click(await screen.findByText('Root-cause analysis'))
    fireEvent.click(screen.getByText(button))
    expect(await screen.findByText(expected)).toBeTruthy()
    expect(screen.getByText("Save the analysis")).toBeTruthy()
  })
})

// Audit de design, A16 : sans action corrective, l'onglet montre un état vide qui porte le seul bouton de création.
describe('Actions correctives — état vide (A16)', () => {
  it('dit ce qui manque et propose de créer la première action, sans second bouton au-dessus', async () => {
    renderDetail()
    fireEvent.click(await screen.findByRole('tab', { name: /^Corrective actions/ }))
    const empty = (await screen.findByRole('heading', { name: 'No corrective action yet' })).closest('.empty-state')
    expect(empty.className).toBe('empty-state plain')
    expect(screen.getAllByRole('button', { name: '+ New corrective action' })).toHaveLength(1)
    fireEvent.click(screen.getByRole('button', { name: '+ New corrective action' }))
    // Le formulaire ouvert, l'état vide s'efface et le bouton du haut sert à refermer.
    expect(screen.queryByRole('heading', { name: 'No corrective action yet' })).toBeNull()
    expect(screen.getByRole('button', { name: 'Close' })).toBeTruthy()
  })
})
