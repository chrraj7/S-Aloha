import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'
import RecordDetail, { tabSlug } from './RecordDetail'
import { assessmentConfig } from '../../modules/compliance-assessment/config'

vi.mock('../../api', () => ({
  getUser: () => ({ username: 'u', displayName: 'U', role: 'Admin' }),
  api: { links: { list: () => Promise.resolve([]) } }
}))

const config = {
  title: 'Changements', basePath: '/changes', linkType: 'change', fields: [],
  statuses: [{ value: 'Nouveau' }],
  api: { get: () => Promise.resolve({ id: 7, reference: 'CHG-2026-0007', title: 'Test', status: 'Nouveau',
    createdByDisplayName: 'U', createdAt: '2026-10-07T08:00:00Z' }) }
}

afterEach(cleanup)

// docs/reference/frontend.md § Navigation cible — onglets communs des fiches.
it('ordonne les onglets : Informations, propre à la pratique, Liens, Commentaires, Pièces jointes, Historique', async () => {
  render(
    <MemoryRouter initialEntries={['/changes/7']}>
      <Routes><Route path="/changes/:id" element={
        <RecordDetail config={config} tab={{ label: 'Conflits', render: () => <p>conflits</p> }} />} /></Routes>
    </MemoryRouter>
  )
  const tabs = (await screen.findAllByRole('tab')).map((t) => t.textContent)
  expect(tabs).toEqual(['Informations', 'Conflits', 'Liens', 'Commentaires', 'Pièces jointes', 'Historique'])
})


// SCM-08 : une pratique fige sa fiche pour tous (`config.frozen`), gestionnaire compris.
it('une fiche figée par sa pratique n’offre aucun « Modifier », et le dit', async () => {
  const fields = [{ key: 'title', label: 'Titre', required: true }, { key: 'impact', label: 'Impact', type: 'select', options: ['Faible', 'Élevé'], required: true }]
  const api = {
    get: () => Promise.resolve({ id: 7, reference: 'CHG-2026-0007', title: 'Test', impact: 'Faible', status: 'Nouveau', perimeterId: 1,
      createdByDisplayName: 'U', createdAt: '2026-10-07T08:00:00Z' }),
    transitions: () => Promise.resolve({ Nouveau: ['En cours'], 'En cours': [] }),
  }
  const at = (frozen) => render(
    <MemoryRouter initialEntries={['/changes/7']}>
      <Routes><Route path="/changes/:id" element={<RecordDetail config={{ ...config, fields, api, frozen }} />} /></Routes>
    </MemoryRouter>)
  at(undefined)
  expect((await screen.findAllByRole('button', { name: /^Modifier/ })).length).toBeGreaterThan(0)
  cleanup()
  at(r => r.status === 'Nouveau')
  expect(await screen.findByText('Enregistrement nouveau : il ne se modifie plus.')).toBeTruthy()
  expect(screen.queryByRole('button', { name: /^Modifier/ })).toBeNull()
})

// Issue #478 : le lien de retour d'une évaluation porte le titre « Évaluations ».
it('affiche « Évaluations » dans le lien de retour des évaluations', async () => {
  const config = {
    ...assessmentConfig,
    fields: [],
    api: {
      get: () => Promise.resolve({
        id: 7,
        reference: 'EVAL-2026-0007',
        title: 'Test',
        status: 'Brouillon',
        createdByDisplayName: 'U',
        createdAt: '2026-10-07T08:00:00Z',
      }),
    },
  }

  render(
    <MemoryRouter initialEntries={['/assessments/7']}>
      <Routes>
        <Route path="/assessments/:id" element={<RecordDetail config={config} />} />
      </Routes>
    </MemoryRouter>
  )

  expect(await screen.findByRole('link', { name: '← Évaluations' })).toBeTruthy()
})

// Audit de design du 2026-12-11, A24 : l'onglet ouvert d'une fiche vit dans l'adresse.
function Where() { const l = useLocation(); return <output data-testid="where">{l.pathname + l.search}</output> }
const open = (url, extra = {}) => render(
  <MemoryRouter initialEntries={[url]}>
    <Routes><Route path="/changes/:id" element={<>
      <RecordDetail config={{ ...config, ...extra }} tab={{ label: 'Pièces à part', render: () => <p>contenu propre</p> }} /><Where /></>} /></Routes>
  </MemoryRouter>)

it('ouvre l’onglet nommé dans l’adresse, et écrit dans l’adresse l’onglet qu’on choisit', async () => {
  open('/changes/7?tab=pieces-a-part')
  expect((await screen.findByRole('tab', { name: 'Pièces à part' })).getAttribute('aria-selected')).toBe('true')
  expect(screen.getByText('contenu propre')).toBeTruthy()
  fireEvent.click(screen.getByRole('tab', { name: 'Liens' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/changes/7?tab=liens'))
  // L'onglet par défaut ne s'écrit pas ; un nom inconnu ramène à lui.
  fireEvent.click(screen.getByRole('tab', { name: 'Informations' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/changes/7'))
  cleanup()
  open('/changes/7?tab=inconnu')
  expect((await screen.findByRole('tab', { name: 'Informations' })).getAttribute('aria-selected')).toBe('true')
  expect(tabSlug('Pièces jointes')).toBe('pieces-jointes')
})

// A14 : une mention qui presse sort du gris de l'en-tête ; les autres restent des mentions simples.
it('met en badge une mention d’en-tête qui porte un ton', async () => {
  open('/changes/7', { meta: () => ['Autorisé par U', { text: 'En retard : échéance dépassée', tone: 'bad' }] })
  const late = await screen.findByText('En retard : échéance dépassée')
  expect(late.className).toBe('badge t-bad')
  expect(screen.getByText('Autorisé par U').className).toBe('meta-item')
  expect(late.closest('p').className).toBe('page-sub record-sub')
})

// #828, point 1 (option A) : imprimée, une fiche perd sa navigation — lien de retour, règles de la pratique,
// onglets ; les boutons sont retirés par la feuille d'impression (`.btn`, styles.css § @media print).
it('#828 : le lien de retour, les règles de la pratique et les onglets ne s’impriment pas', async () => {
  render(
    <MemoryRouter initialEntries={['/changes/7']}>
      <Routes><Route path="/changes/:id" element={<RecordDetail config={{ ...config, help: 'Une règle.' }} />} /></Routes>
    </MemoryRouter>
  )
  const tablist = await screen.findByRole('tablist', { name: 'Onglets de la fiche' })
  expect(tablist.closest('.no-print')).not.toBeNull()
  expect(screen.getByRole('link', { name: '← Changements' }).closest('.no-print')).not.toBeNull()
  expect(screen.getByText('Règles de la pratique').closest('.no-print')).not.toBeNull()
  expect(screen.getByRole('heading', { level: 1 }).closest('.no-print')).toBeNull()
})
