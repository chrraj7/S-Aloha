import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { confirmLeave } from '../../../core/unsavedGuard'

// #942 (option A, seconde partie) : un commentaire ou une analyse commencés ne se perdent plus
// sans question en changeant d'onglet ni en quittant la page.
const problem = {
  id: 1, reference: 'PRB-2026-0001', title: 'Fuite mémoire', description: '', status: 'En analyse',
  impact: 'Moyen', urgency: 'Moyenne', priority: 'P3', category: '', source: 'Réactif', affectedService: '', serviceId: null,
  rootCause: null, knownErrorWorkaround: null, ownerType: 'User', ownerId: 'gest', ownerDisplayName: 'Gestionnaire',
  createdByDisplayName: 'Hery Rakoto', createdAt: '2026-10-06T08:00:00Z', analyses: [], actions: [], perimeterId: 3,
}
const create = vi.fn((id, dto) => Promise.resolve({ id: 5, createdAt: '2026-10-07T08:00:00Z', ...dto }))
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'gest', displayName: 'Gestionnaire', role: 'Manager' }),
  api: {
    problems: {
      get: () => Promise.resolve({ ...problem }), update: () => Promise.resolve({ ...problem }),
      transitions: () => Promise.resolve({ 'En analyse': ['Erreur connue', 'Résolu'] }),
    },
    analyses: { create: (...a) => create(...a), update: vi.fn() },
    services: { list: () => Promise.resolve([]) },
    categories: { list: () => Promise.resolve([]) },
    links: { list: () => Promise.resolve([]) },
    comments: { list: () => Promise.resolve({ comments: [], canWriteNotes: true }) },
    attachments: { list: () => Promise.resolve({ enabled: true, items: [] }) },
    search: { similar: () => Promise.resolve([]) },
  },
}))
vi.mock('../../../core/usePerimeters', () => ({ default: () => [], perimeterName: () => '' }))
const { default: ProblemDetail } = await import('./ProblemDetail')

let ask
beforeEach(() => { ask = vi.spyOn(window, 'confirm').mockReturnValue(false) })
afterEach(() => { cleanup(); vi.restoreAllMocks(); create.mockClear() })

const page = async (tab) => {
  render(<MemoryRouter initialEntries={[`/problems/1?tab=${tab}`]}>
    <Routes><Route path="/problems/:id" element={<ProblemDetail />} /></Routes>
  </MemoryRouter>)
  await screen.findByRole('heading', { name: 'PRB-2026-0001 — Fuite mémoire' })
}
const onglet = (name) => fireEvent.click(screen.getByRole('tab', { name: new RegExp('^' + name) }))

it('commentaire commencé : changer d’onglet demande confirmation et garde le texte, quitter la page aussi', async () => {
  await page('commentaires')
  fireEvent.change(await screen.findByLabelText('Ajouter un commentaire'), { target: { value: 'Relancé le fournisseur.' } })
  onglet('Liens')
  expect(ask).toHaveBeenCalledTimes(1)
  expect(screen.getByLabelText('Ajouter un commentaire').value).toBe('Relancé le fournisseur.')
  expect(confirmLeave()).toBe(false)
  // Accepter la question change d'onglet, et la garde tombe avec le commentaire abandonné.
  ask.mockReturnValue(true)
  onglet('Liens')
  await waitFor(() => expect(screen.queryByLabelText('Ajouter un commentaire')).toBeNull())
  ask.mockClear()
  expect(confirmLeave()).toBe(true)
  expect(ask).not.toHaveBeenCalled()
})

it('commentaire vide : changer d’onglet ne pose aucune question', async () => {
  await page('commentaires')
  await screen.findByLabelText('Ajouter un commentaire')
  onglet('Liens')
  await waitFor(() => expect(screen.queryByLabelText('Ajouter un commentaire')).toBeNull())
  expect(ask).not.toHaveBeenCalled()
})

it('analyse commencée : changer d’onglet ou ouvrir une autre méthode demande confirmation ; enregistrée, plus rien', async () => {
  await page('analyse-de-cause-racine')
  fireEvent.click(await screen.findByText('+ 5 Pourquoi'))
  // Démarrée sans rien écrire : rien à perdre.
  onglet('Informations')
  expect(ask).not.toHaveBeenCalled()
  onglet('Analyse de cause racine')
  fireEvent.click(await screen.findByText('+ 5 Pourquoi'))
  fireEvent.change(screen.getByLabelText('Énoncé du problème'), { target: { value: 'Le service redémarre chaque nuit' } })
  onglet('Informations')
  expect(ask).toHaveBeenCalledTimes(1)
  fireEvent.click(screen.getByText('+ Ishikawa (6M)'))
  expect(ask).toHaveBeenCalledTimes(2)
  expect(screen.getByLabelText('Énoncé du problème').value).toBe('Le service redémarre chaque nuit')
  expect(confirmLeave()).toBe(false)
  fireEvent.click(screen.getByText("Enregistrer l'analyse"))
  await screen.findByText('Analyse enregistrée.')
  expect(create).toHaveBeenCalledTimes(1)
  ask.mockClear()
  expect(confirmLeave()).toBe(true)
  onglet('Informations')
  await waitFor(() => expect(screen.queryByLabelText('Énoncé du problème')).toBeNull())
  expect(ask).not.toHaveBeenCalled()
})
