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
  getUser: () => ({ username: 'gest.siege', displayName: 'Manager', role: 'User' }),
}))
vi.mock('../useManagerOn', () => ({ default: () => true }))

const { IncidentKnowledge, ProblemReview, combine } = await import('./AssistedDraft')
const { default: AssistedDraftingSettings } = await import('../pages/admin/AssistedDraftingSettings')

afterEach(() => { cleanup(); vi.clearAllMocks() })

const incident = { id: 7, reference: 'INC-2026-0007', title: 'Impression bloquée', status: 'Resolved', perimeterId: 1,
  description: 'Plus nonee impression.', resolution: 'Spouleur redémarré.', resolutionCode: 'Fix applied', updatedAt: '2026-12-08T08:00:00Z' }
const problem = { id: 3, reference: 'PRB-2026-0003', title: 'Coupures de messagerie', status: 'To do', perimeterId: 1,
  description: 'Finding initial.', updatedAt: '2026-12-08T08:00:00Z' }

const configOf = proposals => ({
  fields: [{ key: 'title', label: 'Title' }, { key: 'description', label: 'Description', type: 'textarea' }],
  api: {
    proposals: vi.fn(() => Promise.resolve(proposals)),
    applyProposal: vi.fn(() => Promise.resolve({})),
    rejectProposal: vi.fn(() => Promise.resolve(null)),
  },
})

const setup = ({ tasks = ['article', 'review'], requests = [], articles = [] } = {}) => {
  drafting.settings.mockResolvedValue({ tasks })
  drafting.list.mockResolvedValue(requests)
  drafting.request.mockResolvedValue({ id: 51, status: 'Requested' })
  links.list.mockResolvedValue(articles)
}

const renderAt = ui => render(<MemoryRouter initialEntries={['/x']}>
  <Routes><Route path="/x" element={ui} /><Route path="/knowledge/:id" element={<p>Article ouvert</p>} /></Routes>
</MemoryRouter>)

const article = { id: 90, feature: 'assisted-drafting', field: 'article', before: null, cited: [], stale: false, changed: true,
  reasons: 'Ce brouillon cite 1 nom d’hôte du périmètre Siège; publié, l’article sera lu par toute l’organisation.\nCe brouillon s’appuie sur des notes de travail; publié, l’article sera lu par toute l’organisation.',
  after: JSON.stringify({ type: 'Solution', title: 'Impression bloquée', summary: 'L’utilisateur ne pouvait plus imprimer.', content: '1. Redémarrer le spouleur.', keywords: ['impression'] }) }

it('RED-02: a resolved incident without an article invites to prepare a draft, without calling the model before the click', async () => {
  setup()
  const config = configOf([])
  renderAt(<IncidentKnowledge incident={incident} config={config} />)
  expect(await screen.findByText('This resolved incident has no article: prepare a draft?')).toBeTruthy()
  expect(screen.getByText('Assisted')).toBeTruthy()
  expect(drafting.request).not.toHaveBeenCalled()
  fireEvent.click(screen.getByText('Prepare a draft'))
  await waitFor(() => expect(drafting.request).toHaveBeenCalledWith('article', 'incident', 7))
  expect(await screen.findByRole('status')).toBeTruthy()
  expect(screen.getByText(/Being prepared…/)).toBeTruthy()
})

it('RED-02: an open incident, or one already linked to an article, does not show the invitation', async () => {
  setup({ articles: [{ type: 'article', id: 12, reference: 'KB-2026-0012', title: 'Spouleur', status: 'Published' }] })
  const { unmount } = renderAt(<IncidentKnowledge incident={incident} config={configOf([])} />)
  expect(await screen.findByText('KB-2026-0012')).toBeTruthy()
  // The panel loads its proposals, requests and settings after the list of articles: wait for its button.
  expect(await screen.findByText('Prepare a draft')).toBeTruthy()
  expect(screen.queryByText(/n’a pas d’article/)).toBeNull()
  unmount()
  renderAt(<IncidentKnowledge incident={{ ...incident, status: 'In progress' }} config={configOf([])} />)
  await new Promise(r => setTimeout(r, 0))
  expect(screen.queryByText('Prepare a draft')).toBeNull()
})

it('RED-04: a failed request states its reason and offers to retry; a withdrawn task is no longer offered', async () => {
  setup({ requests: [{ id: 50, status: 'Failed', reason: 'Pas de réponse du modèle en 120 s.' }] })
  const { unmount } = renderAt(<IncidentKnowledge incident={incident} config={configOf([])} />)
  expect(await screen.findByText('The preparation failed: Pas de réponse du modèle en 120 s.')).toBeTruthy()
  fireEvent.click(screen.getByText('Try again'))
  await waitFor(() => expect(drafting.request).toHaveBeenCalled())
  unmount()
  setup({ tasks: ['review'] })
  renderAt(<IncidentKnowledge incident={incident} config={configOf([])} />)
  await waitFor(() => expect(drafting.settings).toHaveBeenCalled())
  await new Promise(r => setTimeout(r, 0))
  expect(screen.queryByText('Prepare a draft')).toBeNull()
})

it('RED-08, RED-09: side-by-side review, warnings and changed record; the edited draft creates the article', async () => {
  setup()
  drafting.acceptArticle.mockResolvedValue({ id: 31 })
  renderAt(<IncidentKnowledge incident={incident} config={configOf([article])} />)
  fireEvent.click(await screen.findByText('Review the draft'))
  expect(screen.getByText(/The record has changed since this draft/)).toBeTruthy()
  expect(screen.getByText(/cite 1 nom d’hôte du périmètre Siège/)).toBeTruthy()
  expect(screen.getByText(/s’appuie sur des notes de travail/)).toBeTruthy()
  expect(screen.getByRole('region', { name: 'Sources' }).textContent).toContain('Spouleur redémarré.')
  fireEvent.change(screen.getByLabelText('Title'), { target: { value: 'Imprimante bloquée' } })
  fireEvent.change(screen.getByLabelText('Keywords'), { target: { value: 'impression, spouleur' } })
  fireEvent.click(screen.getByText('Create the article draft'))
  await waitFor(() => expect(drafting.acceptArticle).toHaveBeenCalledWith(90, {
    type: 'Solution', title: 'Imprimante bloquée', summary: 'L’utilisateur ne pouvait plus imprimer.', content: '1. Redémarrer le spouleur.',
    keywords: ['impression', 'spouleur'],
  }))
  expect(await screen.findByText('Article ouvert')).toBeTruthy()
})

it('RED-09: "Discard" rejects the draft; "Redo" rejects it and requests again', async () => {
  setup()
  const config = configOf([article])
  renderAt(<IncidentKnowledge incident={incident} config={config} />)
  fireEvent.click(await screen.findByText('Review the draft'))
  fireEvent.click(screen.getByText('Redo'))
  await waitFor(() => expect(config.api.rejectProposal).toHaveBeenCalledWith(7, 90))
  await waitFor(() => expect(drafting.request).toHaveBeenCalledWith('article', 'incident', 7))
})

it('RED-01, RED-09: the review fills in the description, added under its subheading when it already exists', async () => {
  setup()
  links.list.mockResolvedValue([{ type: 'incident', id: 41, reference: 'INC-2026-0041' }, { type: 'incident', id: 42, reference: 'INC-2026-0042' }])
  incidents.get.mockImplementation(id => Promise.resolve({ id, isMajor: id === 41 }))
  const review = '### Symptômes et impact\n\nMessagerie coupée.'
  const config = configOf([{ id: 91, feature: 'assisted-drafting', field: 'description', before: 'Finding initial.', after: review, reasons: '',
    cited: [], stale: false, changed: false }])
  const reload = vi.fn()
  renderAt(<ProblemReview problem={problem} config={config} reload={reload} />)
  fireEvent.click(await screen.findByText('Review the draft'))
  expect(screen.getByText(/The review will be added below/)).toBeTruthy()
  fireEvent.click(screen.getByText('Fill in the description'))
  await waitFor(() => expect(config.api.applyProposal).toHaveBeenCalled())
  const [id, proposal, dto] = config.api.applyProposal.mock.calls[0]
  expect([id, proposal]).toEqual([3, 91])
  expect(dto).toMatchObject({ title: 'Coupures de messagerie', status: 'To do', description: `Finding initial.\n\n## Major incident review\n\n${review}` })
  await waitFor(() => expect(reload).toHaveBeenCalled())
  expect(combine('', review)).toBe(review)
})

it('RED-01: without a linked major incident, no review', async () => {
  setup()
  links.list.mockResolvedValue([{ type: 'incident', id: 42 }])
  incidents.get.mockResolvedValue({ id: 42, isMajor: false })
  renderAt(<ProblemReview problem={problem} config={configOf([])} />)
  await waitFor(() => expect(incidents.get).toHaveBeenCalledWith(42))
  expect(screen.queryByText('Prepare the major incident review')).toBeNull()
})

it("RED-13: the Admin's settings are read, edited and saved", async () => {
  const admin = { featureSettings: vi.fn(), saveFeatureSettings: vi.fn() }
  const { api } = await import('../../api')
  api.admin = admin
  admin.featureSettings.mockResolvedValue({ tasks: ['article', 'review'], comments: 20, commentChars: 1000, commentsChars: 8000, requestsPerHour: 20, timeoutMinutes: 10 })
  admin.saveFeatureSettings.mockImplementation((key, s) => Promise.resolve(s))
  render(<AssistedDraftingSettings />)
  fireEvent.click(await screen.findByLabelText('Major incident review (linked problem)'))
  fireEvent.change(screen.getByLabelText('Requests per user per hour'), { target: { value: '5' } })
  fireEvent.click(screen.getByText('Save the settings'))
  await waitFor(() => expect(admin.saveFeatureSettings).toHaveBeenCalledWith('assisted-drafting',
    expect.objectContaining({ tasks: ['article'], requestsPerHour: 5 })))
  expect(await screen.findByText('Settings saved.')).toBeTruthy()
})

it('RED-11: the usual duration shows during preparation; the measurement is read in the settings', async () => {
  setup({ requests: [{ id: 52, status: 'In progress' }] })
  drafting.settings.mockResolvedValue({ tasks: ['article'], usualSeconds: { article: 42, review: null } })
  const { unmount } = renderAt(<IncidentKnowledge incident={incident} config={configOf([])} />)
  expect(await screen.findByText(/Usually about 42 s/)).toBeTruthy()
  unmount()
  const { api } = await import('../../api')
  api.admin = {
    featureSettings: vi.fn().mockResolvedValue({ tasks: ['article', 'review'], comments: 20, commentChars: 1000, commentsChars: 8000, requestsPerHour: 20, timeoutMinutes: 10 }),
    assistedDraftingMetrics: vi.fn().mockResolvedValue({ windows: [{ days: 30, tasks: [
      { task: 'article', label: 'Article', decided: 4, accepted: 1, corrected: 2, rejected: 1, expired: 0, pending: 1, acceptedShare: 25, correctedShare: 50,
        rejectedShare: 25, expiredShare: 0, modifiedShare: 18, discardedSchema: 1, discardedFacts: 3, requests: 6, done: 5, failed: 1, averageSeconds: 75,
        longestSeconds: 130, published: 2, publishedShare: 67 },
      { task: 'review', label: 'Revue d’major incident', decided: 2, accepted: 0, corrected: 0, rejected: 2, expired: 0, pending: 0, acceptedShare: 0,
        correctedShare: 0, rejectedShare: 100, expiredShare: 0, modifiedShare: 0, discardedSchema: 0, discardedFacts: 0, requests: 2, done: 2, failed: 0,
        averageSeconds: 40, longestSeconds: 50, published: null, publishedShare: null },
    ] }, { days: 90, tasks: [] }] }),
  }
  render(<AssistedDraftingSettings />)
  expect(await screen.findByText(/18 % of the text/)).toBeTruthy()
  expect(screen.getByText('2 (67 %)')).toBeTruthy()
  expect(screen.getByText('1 min 15 s')).toBeTruthy()
  expect(screen.getByText('1, 3')).toBeTruthy()
  expect(screen.getByText(/Mostly rejected/)).toBeTruthy()
})
