import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// Chantier F15, étape 1c : fiche allégée — champs d'étape selon le statut (constat 47), règles
// repliées (42), onglets comptés (43), étapes suivantes en boutons (38 en partie). Configuration
// réelle des incidents.
let record
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'gest', displayName: 'Gestionnaire', role: 'Manager' }),
  api: {
    incidents: {
      get: () => Promise.resolve({ ...record }),
      update: () => Promise.resolve({ ...record }),
      transitions: () => Promise.resolve({ Nouveau: ['En cours'], 'En cours': ['En attente', 'Résolu'], 'En attente': ['En cours'], Résolu: ['En cours', 'Clos'], Clos: [] }),
    },
    links: { list: () => Promise.resolve([{ linkId: 1 }, { linkId: 2 }]) },
    comments: { list: () => Promise.resolve({ comments: [{ id: 1 }], canWriteNotes: true }) },
    attachments: { list: () => Promise.resolve({ enabled: true, items: [] }) },
  },
}))

const { default: RecordDetail } = await import('./RecordDetail')
const { incidentConfig: real } = await import('../../modules/incident-management/config')
// Le formulaire d'édition reste la fiche d'une pratique sans `readView` ; la fiche cible (étape 6) a ses propres tests.
const incidentConfig = { ...real, readView: false }

const base = { id: 9, reference: 'INC-2026-0009', title: 'VPN injoignable', description: '', impact: 'Moyen', urgency: 'Moyenne',
  ownerType: 'User', ownerId: 'gest', ownerDisplayName: 'Gestionnaire', perimeterId: 1, createdByDisplayName: 'U',
  createdAt: '2026-11-30T08:00:00Z', priority: 'P3' }
beforeEach(() => { record = { ...base, status: 'En cours' } })
afterEach(() => { cleanup(); vi.restoreAllMocks() })

const renderDetail = () => render(
  <MemoryRouter initialEntries={['/incidents/9']}>
    <Routes><Route path="/incidents/:id" element={<RecordDetail config={incidentConfig} />} /></Routes>
  </MemoryRouter>
)
const champ = (nom) => screen.queryByLabelText(new RegExp('^' + nom))

it('constat 47 : un incident en cours ne montre pas les champs des autres étapes', async () => {
  renderDetail()
  await screen.findByLabelText(/^Titre/)
  for (const nom of ['Résolution', 'Code de résolution', 'Motif d\'attente', 'Motif de réouverture', 'Motif d’escalade']) {
    expect(champ(nom), nom).toBeNull()
  }
})

it('constat 38 : « Passer à : Résolu » choisit le statut, fait paraître ses champs et dit ce qu’il faut renseigner', async () => {
  renderDetail()
  const etapes = await screen.findByRole('group', { name: 'Étapes suivantes' })
  await waitFor(() => expect(within(etapes).getByRole('button', { name: 'Résolu' })).toBeTruthy())
  fireEvent.click(within(etapes).getByRole('button', { name: 'Résolu' }))
  expect(screen.getByLabelText(/^Statut/).value).toBe('Résolu')
  expect(champ('Résolution').getAttribute('aria-required')).toBe('true')
  expect(screen.getByText('À renseigner pour « Résolu » : Résolution, Code de résolution.')).toBeTruthy()
  fireEvent.change(champ('Résolution'), { target: { value: 'Concentrateur VPN redémarré.' } })
  fireEvent.change(champ('Code de résolution'), { target: { value: 'Correctif appliqué' } })
  expect(screen.queryByText(/À renseigner pour/)).toBeNull()
  // Revenir au statut d'origine : plus rien n'est à enregistrer côté statut.
  fireEvent.click(within(etapes).getByRole('button', { name: 'Résolu' }))
  expect(screen.getByLabelText(/^Statut/).value).toBe('En cours')
})

it('constat 47 : rouvrir un incident résolu fait paraître le motif de réouverture', async () => {
  record = { ...base, status: 'Résolu', resolution: 'Redémarré', resolutionCode: 'Correctif appliqué' }
  renderDetail()
  await screen.findByLabelText(/^Titre/)
  expect(champ('Motif de réouverture')).toBeNull()
  fireEvent.change(screen.getByLabelText(/^Statut/), { target: { value: 'En cours' } })
  expect(champ('Motif de réouverture')).toBeTruthy()
  // La résolution saisie reste lisible.
  expect(champ('Résolution').value).toBe('Redémarré')
})

it('constats 42 et 43 : règles repliées, onglets comptés', async () => {
  renderDetail()
  const regles = (await screen.findByText('Règles de la pratique')).closest('details')
  expect(regles.open).toBe(false)
  await waitFor(() => expect(screen.getByRole('tab', { name: 'Liens2' })).toBeTruthy())
  expect(screen.getByRole('tab', { name: 'Commentaires1' })).toBeTruthy()
  // Rien à compter : pas de pastille.
  expect(screen.getByRole('tab', { name: 'Pièces jointes' })).toBeTruthy()
})
