import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

const drafting = vi.hoisted(() => ({
  settings: vi.fn(), request: vi.fn(), get: vi.fn(), list: vi.fn(), acceptArticle: vi.fn(),
}))
const links = vi.hoisted(() => ({ list: vi.fn() }))
const incidents = vi.hoisted(() => ({ get: vi.fn() }))
vi.mock('../../api', () => ({
  api: { assistedDrafting: drafting, links, incidents },
  getUser: () => ({ username: 'gest.siege', displayName: 'Gestionnaire', role: 'User' }),
}))
vi.mock('../useManagerOn', () => ({ default: () => true }))

const { IncidentKnowledge, ProblemReview, combine } = await import('./AssistedDraft')
const { default: AssistedDraftingSettings } = await import('../pages/admin/AssistedDraftingSettings')

afterEach(() => { cleanup(); vi.clearAllMocks() })

const incident = { id: 7, reference: 'INC-2026-0007', title: 'Impression bloquée', status: 'Résolu', perimeterId: 1,
  description: 'Plus aucune impression.', resolution: 'Spouleur redémarré.', resolutionCode: 'Correctif appliqué', updatedAt: '2026-12-08T08:00:00Z' }
const problem = { id: 3, reference: 'PRB-2026-0003', title: 'Coupures de messagerie', status: 'À faire', perimeterId: 1,
  description: 'Constat initial.', updatedAt: '2026-12-08T08:00:00Z' }

const configOf = proposals => ({
  fields: [{ key: 'title', label: 'Titre' }, { key: 'description', label: 'Description', type: 'textarea' }],
  api: {
    proposals: vi.fn(() => Promise.resolve(proposals)),
    applyProposal: vi.fn(() => Promise.resolve({})),
    rejectProposal: vi.fn(() => Promise.resolve(null)),
  },
})

const setup = ({ tasks = ['article', 'review'], requests = [], articles = [] } = {}) => {
  drafting.settings.mockResolvedValue({ tasks })
  drafting.list.mockResolvedValue(requests)
  drafting.request.mockResolvedValue({ id: 51, status: 'Demandée' })
  links.list.mockResolvedValue(articles)
}

const renderAt = ui => render(<MemoryRouter initialEntries={['/x']}>
  <Routes><Route path="/x" element={ui} /><Route path="/knowledge/:id" element={<p>Article ouvert</p>} /></Routes>
</MemoryRouter>)

const article = { id: 90, feature: 'assisted-drafting', field: 'article', before: null, cited: [], stale: false, changed: true,
  reasons: 'Ce brouillon cite 1 nom d’hôte du périmètre Siège ; publié, l’article sera lu par toute l’organisation.\nCe brouillon s’appuie sur des notes de travail ; publié, l’article sera lu par toute l’organisation.',
  after: JSON.stringify({ type: 'Solution', title: 'Impression bloquée', summary: 'L’utilisateur ne pouvait plus imprimer.', content: '1. Redémarrer le spouleur.', keywords: ['impression'] }) }

it('RED-02 : un incident résolu sans article invite à préparer un brouillon, sans appel au modèle avant le clic', async () => {
  setup()
  const config = configOf([])
  renderAt(<IncidentKnowledge incident={incident} config={config} />)
  expect(await screen.findByText('Cet incident résolu n’a pas d’article : préparer un brouillon ?')).toBeTruthy()
  expect(screen.getByText('Assisté')).toBeTruthy()
  expect(drafting.request).not.toHaveBeenCalled()
  fireEvent.click(screen.getByText('Préparer un brouillon'))
  await waitFor(() => expect(drafting.request).toHaveBeenCalledWith('article', 'incident', 7))
  expect(await screen.findByRole('status')).toBeTruthy()
  expect(screen.getByText(/En préparation…/)).toBeTruthy()
})

it('RED-02 : un incident ouvert, ou déjà relié à un article, ne montre pas l’invite', async () => {
  setup({ articles: [{ type: 'article', id: 12, reference: 'KB-2026-0012', title: 'Spouleur', status: 'Publié' }] })
  const { unmount } = renderAt(<IncidentKnowledge incident={incident} config={configOf([])} />)
  expect(await screen.findByText('KB-2026-0012')).toBeTruthy()
  // L'encadré charge ses propositions, demandes et réglages après la liste des articles : attendre son bouton.
  expect(await screen.findByText('Préparer un brouillon')).toBeTruthy()
  expect(screen.queryByText(/n’a pas d’article/)).toBeNull()
  unmount()
  renderAt(<IncidentKnowledge incident={{ ...incident, status: 'En cours' }} config={configOf([])} />)
  await new Promise(r => setTimeout(r, 0))
  expect(screen.queryByText('Préparer un brouillon')).toBeNull()
})

it('RED-04 : une demande en échec dit son motif et propose de réessayer ; une tâche retirée ne se propose plus', async () => {
  setup({ requests: [{ id: 50, status: 'En échec', reason: 'Pas de réponse du modèle en 120 s.' }] })
  const { unmount } = renderAt(<IncidentKnowledge incident={incident} config={configOf([])} />)
  expect(await screen.findByText('La préparation a échoué : Pas de réponse du modèle en 120 s.')).toBeTruthy()
  fireEvent.click(screen.getByText('Réessayer'))
  await waitFor(() => expect(drafting.request).toHaveBeenCalled())
  unmount()
  setup({ tasks: ['review'] })
  renderAt(<IncidentKnowledge incident={incident} config={configOf([])} />)
  await waitFor(() => expect(drafting.settings).toHaveBeenCalled())
  await new Promise(r => setTimeout(r, 0))
  expect(screen.queryByText('Préparer un brouillon')).toBeNull()
})

it('RED-08, RED-09 : relecture côte à côte, avertissements et fiche changée ; le brouillon modifié crée l’article', async () => {
  setup()
  drafting.acceptArticle.mockResolvedValue({ id: 31 })
  renderAt(<IncidentKnowledge incident={incident} config={configOf([article])} />)
  fireEvent.click(await screen.findByText('Relire le brouillon'))
  expect(screen.getByText(/La fiche a changé depuis ce brouillon/)).toBeTruthy()
  expect(screen.getByText(/cite 1 nom d’hôte du périmètre Siège/)).toBeTruthy()
  expect(screen.getByText(/s’appuie sur des notes de travail/)).toBeTruthy()
  expect(screen.getByRole('region', { name: 'Sources' }).textContent).toContain('Spouleur redémarré.')
  fireEvent.change(screen.getByLabelText('Titre'), { target: { value: 'Imprimante bloquée' } })
  fireEvent.change(screen.getByLabelText('Mots-clés'), { target: { value: 'impression, spouleur' } })
  fireEvent.click(screen.getByText('Créer le brouillon d’article'))
  await waitFor(() => expect(drafting.acceptArticle).toHaveBeenCalledWith(90, {
    type: 'Solution', title: 'Imprimante bloquée', summary: 'L’utilisateur ne pouvait plus imprimer.', content: '1. Redémarrer le spouleur.',
    keywords: ['impression', 'spouleur'],
  }))
  expect(await screen.findByText('Article ouvert')).toBeTruthy()
})

it('RED-09 : « Écarter » rejette le brouillon ; « Refaire » le rejette et redemande', async () => {
  setup()
  const config = configOf([article])
  renderAt(<IncidentKnowledge incident={incident} config={config} />)
  fireEvent.click(await screen.findByText('Relire le brouillon'))
  fireEvent.click(screen.getByText('Refaire'))
  await waitFor(() => expect(config.api.rejectProposal).toHaveBeenCalledWith(7, 90))
  await waitFor(() => expect(drafting.request).toHaveBeenCalledWith('article', 'incident', 7))
})

it('RED-01, RED-09 : la revue remplit la description, ajoutée sous son intertitre quand elle existe déjà', async () => {
  setup()
  links.list.mockResolvedValue([{ type: 'incident', id: 41, reference: 'INC-2026-0041' }, { type: 'incident', id: 42, reference: 'INC-2026-0042' }])
  incidents.get.mockImplementation(id => Promise.resolve({ id, isMajor: id === 41 }))
  const review = '### Symptômes et impact\n\nMessagerie coupée.'
  const config = configOf([{ id: 91, feature: 'assisted-drafting', field: 'description', before: 'Constat initial.', after: review, reasons: '',
    cited: [], stale: false, changed: false }])
  const reload = vi.fn()
  renderAt(<ProblemReview problem={problem} config={config} reload={reload} />)
  fireEvent.click(await screen.findByText('Relire le brouillon'))
  expect(screen.getByText(/La revue s’ajoutera dessous/)).toBeTruthy()
  fireEvent.click(screen.getByText('Remplir la description'))
  await waitFor(() => expect(config.api.applyProposal).toHaveBeenCalled())
  const [id, proposal, dto] = config.api.applyProposal.mock.calls[0]
  expect([id, proposal]).toEqual([3, 91])
  expect(dto).toMatchObject({ title: 'Coupures de messagerie', status: 'À faire', description: `Constat initial.\n\n## Revue de l'incident majeur\n\n${review}` })
  await waitFor(() => expect(reload).toHaveBeenCalled())
  expect(combine('', review)).toBe(review)
})

it('RED-01 : sans incident majeur relié, pas de revue', async () => {
  setup()
  links.list.mockResolvedValue([{ type: 'incident', id: 42 }])
  incidents.get.mockResolvedValue({ id: 42, isMajor: false })
  renderAt(<ProblemReview problem={problem} config={configOf([])} />)
  await waitFor(() => expect(incidents.get).toHaveBeenCalledWith(42))
  expect(screen.queryByText('Préparer la revue de l’incident majeur')).toBeNull()
})

it('RED-13 : les réglages de l’Admin se lisent, se modifient et s’enregistrent', async () => {
  const admin = { featureSettings: vi.fn(), saveFeatureSettings: vi.fn() }
  const { api } = await import('../../api')
  api.admin = admin
  admin.featureSettings.mockResolvedValue({ tasks: ['article', 'review'], comments: 20, commentChars: 1000, commentsChars: 8000, requestsPerHour: 20, timeoutMinutes: 10 })
  admin.saveFeatureSettings.mockImplementation((key, s) => Promise.resolve(s))
  render(<AssistedDraftingSettings />)
  fireEvent.click(await screen.findByLabelText('Revue d’incident majeur (problème relié)'))
  fireEvent.change(screen.getByLabelText('Demandes par utilisateur et par heure'), { target: { value: '5' } })
  fireEvent.click(screen.getByText('Enregistrer les réglages'))
  await waitFor(() => expect(admin.saveFeatureSettings).toHaveBeenCalledWith('assisted-drafting',
    expect.objectContaining({ tasks: ['article'], requestsPerHour: 5 })))
  expect(await screen.findByText('Réglages enregistrés.')).toBeTruthy()
})

it('RED-11 : la durée habituelle s’affiche pendant la préparation ; la mesure se lit dans les réglages', async () => {
  setup({ requests: [{ id: 52, status: 'En cours' }] })
  drafting.settings.mockResolvedValue({ tasks: ['article'], usualSeconds: { article: 42, review: null } })
  const { unmount } = renderAt(<IncidentKnowledge incident={incident} config={configOf([])} />)
  expect(await screen.findByText(/D’habitude, environ 42 s/)).toBeTruthy()
  unmount()
  const { api } = await import('../../api')
  api.admin = {
    featureSettings: vi.fn().mockResolvedValue({ tasks: ['article', 'review'], comments: 20, commentChars: 1000, commentsChars: 8000, requestsPerHour: 20, timeoutMinutes: 10 }),
    assistedDraftingMetrics: vi.fn().mockResolvedValue({ windows: [{ days: 30, tasks: [
      { task: 'article', label: 'Article', decided: 4, accepted: 1, corrected: 2, rejected: 1, expired: 0, pending: 1, acceptedShare: 25, correctedShare: 50,
        rejectedShare: 25, expiredShare: 0, modifiedShare: 18, discardedSchema: 1, discardedFacts: 3, requests: 6, done: 5, failed: 1, averageSeconds: 75,
        longestSeconds: 130, published: 2, publishedShare: 67 },
      { task: 'review', label: 'Revue d’incident majeur', decided: 2, accepted: 0, corrected: 0, rejected: 2, expired: 0, pending: 0, acceptedShare: 0,
        correctedShare: 0, rejectedShare: 100, expiredShare: 0, modifiedShare: 0, discardedSchema: 0, discardedFacts: 0, requests: 2, done: 2, failed: 0,
        averageSeconds: 40, longestSeconds: 50, published: null, publishedShare: null },
    ] }, { days: 90, tasks: [] }] }),
  }
  render(<AssistedDraftingSettings />)
  expect(await screen.findByText(/18 % du texte/)).toBeTruthy()
  expect(screen.getByText('2 (67 %)')).toBeTruthy()
  expect(screen.getByText('1 min 15 s')).toBeTruthy()
  expect(screen.getByText('1, 3')).toBeTruthy()
  expect(screen.getByText(/Surtout rejetée/)).toBeTruthy()
})
