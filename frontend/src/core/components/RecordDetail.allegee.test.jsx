import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// Chantier F15, étape 1c, sur la fiche cible (étape 6) : fiche allégée — champs d'étape selon le
// statut (constat 47), règles repliées (42), onglets comptés (43), étapes en boutons (38).
// Configuration réelle des incidents.
let record
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'gest', displayName: 'Gestionnaire', role: 'Manager' }),
  api: {
    incidents: {
      get: () => Promise.resolve({ ...record }),
      update: () => Promise.resolve({ ...record }),
      transitions: () => Promise.resolve({ New: ['In progress'], 'In progress': ['On hold', 'Resolved'], 'On hold': ['In progress'], Resolved: ['In progress', 'Closed'], Closed: [] }),
    },
    links: { list: () => Promise.resolve([{ linkId: 1 }, { linkId: 2 }]) },
    comments: { list: () => Promise.resolve({ comments: [{ id: 1 }], canWriteNotes: true }) },
    attachments: { list: () => Promise.resolve({ enabled: true, items: [] }) },
  },
}))

const { default: RecordDetail } = await import('./RecordDetail')
const { incidentConfig } = await import('../../modules/incident-management/config')

const base = { id: 9, reference: 'INC-2026-0009', title: 'VPN injoignable', description: '', impact: 'Medium', urgency: 'Medium',
  ownerType: 'User', ownerId: 'gest', ownerDisplayName: 'Gestionnaire', perimeterId: 1, createdByDisplayName: 'U',
  createdAt: '2026-11-30T08:00:00Z', priority: 'P3' }
beforeEach(() => { record = { ...base, status: 'In progress' } })
afterEach(() => { cleanup(); vi.restoreAllMocks() })

const renderDetail = () => render(
  <MemoryRouter initialEntries={['/incidents/9']}>
    <Routes><Route path="/incidents/:id" element={<RecordDetail config={incidentConfig} />} /></Routes>
  </MemoryRouter>
)
const champ = (nom) => screen.queryByLabelText(new RegExp('^' + nom))

const lu = (nom) => screen.queryByText(nom, { selector: 'dt' })
const boite = (nom) => screen.findByRole('dialog', { name: nom })

it('constat 47 : un incident en cours ne montre pas les champs des autres étapes', async () => {
  renderDetail()
  await screen.findByRole('heading', { name: 'Classification' })
  for (const nom of ['Résolution', 'Code de résolution', 'Motif d\'attente', 'Motif de réouverture', 'Motif d’escalade']) {
    expect(lu(nom) ?? champ(nom), nom).toBeNull()
  }
  // Le bloc de la résolution, vide à ce stade, ne paraît pas.
  expect(screen.queryByRole('heading', { name: 'Résolution' })).toBeNull()
})

it('constat 38 : « Résoudre… » fait paraître les champs de l’étape, obligatoires, et dit ce qu’il faut renseigner', async () => {
  renderDetail()
  const etapes = await screen.findByRole('group', { name: 'Actions de la fiche' })
  await waitFor(() => expect(within(etapes).getByRole('button', { name: 'Résoudre…' })).toBeTruthy())
  fireEvent.click(within(etapes).getByRole('button', { name: 'Résoudre…' }))
  const box = await boite('Résoudre : INC-2026-0009')
  expect(within(box).getByLabelText(/^Résolution/).getAttribute('aria-required')).toBe('true')
  expect(within(box).getByText('À renseigner : Résolution, Code de résolution.')).toBeTruthy()
  fireEvent.change(within(box).getByLabelText(/^Résolution/), { target: { value: 'Concentrateur VPN redémarré.' } })
  fireEvent.change(within(box).getByLabelText(/^Code de résolution/), { target: { value: 'Fix applied' } })
  expect(within(box).queryByText(/À renseigner/)).toBeNull()
  // Annuler : le statut ne change pas.
  fireEvent.click(within(box).getByRole('button', { name: 'Annuler' }))
  await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull())
  expect(screen.getByText('In progress', { selector: '.badge' })).toBeTruthy()
})

it('constat 47 : rouvrir un incident résolu fait paraître le motif de réouverture', async () => {
  record = { ...base, status: 'Resolved', resolution: 'Redémarré', resolutionCode: 'Fix applied' }
  renderDetail()
  await screen.findByRole('heading', { name: 'Résolution' })
  expect(lu('Motif de réouverture')).toBeNull()
  fireEvent.click(await screen.findByRole('button', { name: 'Rouvrir…' }))
  const box = await boite('Rouvrir : INC-2026-0009')
  expect(within(box).getByLabelText(/^Motif de réouverture/)).toBeTruthy()
  // La résolution saisie reste lisible.
  expect(screen.getByText('Redémarré')).toBeTruthy()
})

it('constats 42 et 43 : règles repliées, onglets comptés', async () => {
  renderDetail()
  const regles = (await screen.findByText('Règles de la pratique')).closest('details')
  expect(regles.open).toBe(false)
  await waitFor(() => expect(screen.getByRole('tab', { name: 'Liens 2' })).toBeTruthy())
  expect(screen.getByRole('tab', { name: 'Commentaires 1' })).toBeTruthy()
  // Rien à compter : pas de pastille.
  expect(screen.getByRole('tab', { name: 'Pièces jointes' })).toBeTruthy()
})
