import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// Chantier F15, étape 6e (audit du contenu des pages, constat 53) : la fiche d'un problème rejoint la
// fiche commune — onglets communs, pièces jointes comprises, étapes nommées, blocs en lecture.
let role = 'Manager'
const problem = {
  id: 1, reference: 'PRB-2026-0001', title: 'Fuite mémoire', description: 'Le service redémarre chaque nuit', status: 'Under analysis',
  impact: 'Medium', urgency: 'Medium', priority: 'P3', category: 'Network', source: 'Reactive', affectedService: 'Messagerie', serviceId: null,
  rootCause: null, knownErrorWorkaround: null, ownerType: 'User', ownerId: 'gest', ownerDisplayName: 'Gestionnaire',
  createdByDisplayName: 'Hery Rakoto', createdAt: '2026-10-06T08:00:00Z', analyses: [], actions: [], perimeterId: 3,
}
const update = vi.fn((id, dto) => Promise.resolve({ ...problem, ...dto }))
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'gest', displayName: 'Gestionnaire', role }),
  api: {
    problems: {
      get: () => Promise.resolve({ ...problem }), update: (...a) => update(...a),
      transitions: () => Promise.resolve({ 'Under analysis': ['Known error', 'Resolved'] }),
    },
    services: { list: () => Promise.resolve([]) },
    categories: { list: () => Promise.resolve([]) },
    links: { list: () => Promise.resolve([]) },
    comments: { list: () => Promise.resolve({ comments: [] }) },
    attachments: { list: () => Promise.resolve({ enabled: true, items: [] }) },
    search: { similar: () => Promise.resolve([]) },
  },
}))
vi.mock('../../../core/usePerimeters', () => ({ default: () => [], perimeterName: () => '' }))
const { default: ProblemDetail } = await import('./ProblemDetail')
afterEach(() => { cleanup(); vi.clearAllMocks(); role = 'Manager' })
const page = () => render(<MemoryRouter initialEntries={['/problems/1']}>
  <Routes><Route path="/problems/:id" element={<ProblemDetail />} /></Routes>
</MemoryRouter>)

it('constat 53 : les onglets communs, pièces jointes comprises, et les onglets propres au problème', async () => {
  page()
  await screen.findByRole('heading', { name: 'PRB-2026-0001 — Fuite mémoire' })
  expect(screen.getAllByRole('tab').map(t => t.textContent)).toEqual(['Informations', 'Analyse de cause racine', 'Actions correctives',
    'Liens', 'Commentaires', 'Pièces jointes', 'Historique'])
  const classification = screen.getByRole('heading', { name: 'Classification' }).closest('section')
  expect(within(classification).getByText('Réactif — issu d’incidents')).toBeTruthy()
  expect(screen.getByRole('complementary', { name: 'Contexte' })).toBeTruthy()
})

it('constat 53 : « Résoudre… » demande la cause racine ; l’ancien service saisi en texte repart tel quel', async () => {
  page()
  fireEvent.click(await screen.findByRole('button', { name: 'Résoudre…' }))
  const box = await screen.findByRole('dialog', { name: 'Résoudre : PRB-2026-0001' })
  expect(within(box).getByText('À renseigner : Cause racine validée.')).toBeTruthy()
  fireEvent.change(within(box).getByLabelText(/^Cause racine validée/), { target: { value: 'Fuite du pilote réseau' } })
  fireEvent.click(within(box).getByRole('button', { name: 'Résoudre' }))
  await waitFor(() => expect(update).toHaveBeenCalled())
  expect(update.mock.calls[0][1]).toMatchObject({ status: 'Resolved', rootCause: 'Fuite du pilote réseau', affectedService: 'Messagerie', source: 'Reactive' })
})

it('PER-06 : un utilisateur lit le problème sans le modifier ni le faire avancer', async () => {
  role = 'User'
  page()
  await screen.findByRole('heading', { name: 'Description' })
  expect(screen.queryByRole('button', { name: /^Modifier/ })).toBeNull()
  expect(screen.queryByRole('button', { name: 'Résoudre…' })).toBeNull()
  expect(screen.getByText('Le service redémarre chaque nuit')).toBeTruthy()
})
