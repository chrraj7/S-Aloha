import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

const drafting = vi.hoisted(() => ({ settings: vi.fn(), request: vi.fn(), list: vi.fn() }))
const exercises = vi.hoisted(() => ({ addLog: vi.fn(() => Promise.resolve({})), saveFeedback: vi.fn(() => Promise.resolve({})) }))
let user = { username: 'lova.rabe', role: 'User' }
let managed = true
// OPT-04 : la rédaction assistée active, sauf dans le test qui la coupe.
let enabled = ['assisted-drafting']
const features = vi.hoisted(() => vi.fn())
vi.mock('../../../api', () => ({ api: { assistedDrafting: drafting, exercises, features }, getUser: () => user }))
vi.mock('../../../core/useManagerOn', () => ({ default: () => managed }))

const { default: ExerciseDraft } = await import('./ExerciseDraft')
const { exerciseConfig } = await import('../config')
const { resetFeatures } = await import('../../../core/features')

afterEach(() => {
  cleanup(); vi.clearAllMocks(); resetFeatures()
  user = { username: 'lova.rabe', role: 'User' }; managed = true; enabled = ['assisted-drafting']
})

const exercise = (extra = {}) => ({
  id: 12, perimeterId: 2, reference: 'EXE-2027-0003', title: 'Reprise de la messagerie', status: 'Planifié', type: 'Reprise', format: 'Simulation',
  scenarioKind: 'Perte d\'un site', plannedOn: '2027-03-10T00:00:00Z', scenario: '', objectives: '', cancellationReason: null,
  ownerType: 'User', ownerId: 'hery.rakoto', ownerDisplayName: 'Hery Rakoto', services: [{ id: 3, title: 'Messagerie' }], participants: [],
  updatedAt: '2027-03-01T08:00:00Z', ...extra,
})

const setup = ({ task = 'exercise-scenario', record = exercise(), proposals = [], requests = [], tasks = ['exercise-scenario', 'situation-report', 'exercise-feedback'] } = {}) => {
  features.mockResolvedValue(enabled)
  drafting.settings.mockResolvedValue({ tasks, usualSeconds: { [task]: 45 } })
  drafting.list.mockResolvedValue(requests)
  drafting.request.mockResolvedValue({ id: 51, task, status: 'Demandée' })
  const config = {
    ...exerciseConfig([{ id: 3, title: 'Messagerie', status: 'En service' }]),
    api: {
      proposals: vi.fn(() => Promise.resolve(proposals)), applyProposal: vi.fn(() => Promise.resolve({})), rejectProposal: vi.fn(() => Promise.resolve(null)),
    },
  }
  const onChanged = vi.fn()
  render(<MemoryRouter><ExerciseDraft task={task} exercise={record} config={config} onChanged={onChanged} /></MemoryRouter>)
  return { config, onChanged }
}

const draft = (field, after, extra = {}) => ({ id: 9, feature: 'assisted-drafting', field, after, reasons: '', changed: false, ...extra })

it('la tâche proposée se demande d’un clic, puis attend son brouillon', async () => {
  setup()
  fireEvent.click(await screen.findByRole('button', { name: 'Préparer le scénario' }))
  expect(drafting.request).toHaveBeenCalledWith('exercise-scenario', 'exercise', 12)
  expect((await screen.findByRole('status')).textContent).toContain('En préparation… D’habitude, environ 45 s.')
})

it('rien ne s’affiche à qui ne mène pas l’exercice, ni hors de l’état voulu, ni pour une tâche que l’Admin ne propose pas', async () => {
  managed = false
  const first = setup()
  await waitFor(() => expect(first.config.api.proposals).not.toHaveBeenCalled())
  expect(screen.queryByText('Scénario assisté')).toBeNull()
  cleanup()

  managed = true
  setup({ record: exercise({ status: 'Préparé' }) })
  await waitFor(() => expect(drafting.settings).toHaveBeenCalled())
  expect(screen.queryByRole('button', { name: 'Préparer le scénario' })).toBeNull()
  cleanup()

  setup({ tasks: ['article', 'review'] })
  await waitFor(() => expect(drafting.settings).toHaveBeenCalledTimes(2))
  expect(screen.queryByRole('button', { name: 'Préparer le scénario' })).toBeNull()
})

it('la rédaction assistée coupée, ni demande ni réglages ne se lisent ; un brouillon déjà là reste à décider (#802)', async () => {
  enabled = ['mcp-server']
  const first = setup()
  await waitFor(() => expect(first.config.api.proposals).toHaveBeenCalled())
  await new Promise(r => setTimeout(r, 20))
  expect(drafting.list).not.toHaveBeenCalled()
  expect(drafting.settings).not.toHaveBeenCalled()
  expect(screen.queryByRole('button', { name: 'Préparer le scénario' })).toBeNull()
  cleanup()

  resetFeatures()
  setup({ proposals: [draft('scenario', JSON.stringify({ scenario: 'Le site est perdu.', objectives: '' }))] })
  expect(await screen.findByRole('button', { name: 'Relire le brouillon' })).toBeTruthy()
  expect(drafting.list).not.toHaveBeenCalled()
  expect(drafting.settings).not.toHaveBeenCalled()
})

it('une préparation en échec montre son motif et se réessaie ; la demande d’une autre tâche ne compte pas', async () => {
  setup({ requests: [{ id: 7, task: 'exercise-feedback', status: 'En cours' }, { id: 6, task: 'exercise-scenario', status: 'En échec', reason: 'Brouillon écarté deux fois : fait absent des sources.' }] })
  expect((await screen.findByRole('alert')).textContent).toContain('fait absent des sources')
  expect(screen.getByRole('button', { name: 'Réessayer' })).toBeTruthy()
})

it('le scénario relu remplit le scénario et les objectifs par la modification de l’exercice, le reste de la fiche gardé', async () => {
  const { config, onChanged } = setup({
    record: exercise({ scenario: 'Ancien scénario.' }),
    proposals: [draft('scenario', JSON.stringify({ scenario: 'Le site est perdu.\n\n### Chronologie des événements\n\n- Perte du site.', objectives: '- Tenir le RTO cible de 4 h.' }))],
  })
  fireEvent.click(await screen.findByRole('button', { name: 'Relire le brouillon' }))
  expect(screen.getByText('Le scénario et les objectifs déjà saisis seront remplacés par ce brouillon.')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Objectifs'), { target: { value: '- Tenir le RTO cible de 4 h.\n- Vérifier la bascule.' } })
  fireEvent.click(screen.getByRole('button', { name: 'Remplir le scénario et les objectifs' }))
  await waitFor(() => expect(config.api.applyProposal).toHaveBeenCalledWith(12, 9, expect.objectContaining({
    title: 'Reprise de la messagerie', serviceIds: [3], status: 'Planifié',
    scenario: 'Le site est perdu.\n\n### Chronologie des événements\n\n- Perte du site.', objectives: '- Tenir le RTO cible de 4 h.\n- Vérifier la bascule.',
  })))
  await waitFor(() => expect(onChanged).toHaveBeenCalled())
})

it('le point de situation relu s’inscrit au journal sous la nature « Point de situation »', async () => {
  setup({
    task: 'situation-report', record: exercise({ status: 'En cours', startedAt: '2027-03-10T08:00:00Z' }),
    proposals: [draft('situationReport', 'Une étape faite sur trois ; la messagerie est en risque.', { changed: true })],
  })
  expect((await screen.findByText(/Un brouillon vous attend/)).textContent).toContain('l’exercice a changé depuis')
  fireEvent.click(screen.getByRole('button', { name: 'Relire le brouillon' }))
  fireEvent.click(screen.getByRole('button', { name: 'Inscrire au journal' }))
  await waitFor(() => expect(exercises.addLog).toHaveBeenCalledWith(12, { kind: 'Point de situation', text: 'Une étape faite sur trois ; la messagerie est en risque.' }, 9))
})

it('le retour d’expérience relu se garde sur l’exercice, s’écarte ou se refait', async () => {
  const feedback = '### Ce qui a marché\n\nLa bascule.\n\n### Ce qui a manqué\n\nRien.\n\n### Ce qui change\n\nRien.'
  const { config } = setup({ task: 'exercise-feedback', record: exercise({ status: 'Réalisé' }), proposals: [draft('feedback', feedback)] })
  fireEvent.click(await screen.findByRole('button', { name: 'Relire le brouillon' }))
  fireEvent.click(screen.getByRole('button', { name: 'Aperçu' }))
  expect(screen.getByRole('heading', { name: 'Ce qui a marché' })).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Garder ce retour d’expérience' }))
  await waitFor(() => expect(exercises.saveFeedback).toHaveBeenCalledWith(12, feedback, 9))

  fireEvent.click(await screen.findByRole('button', { name: 'Relire le brouillon' }))
  fireEvent.click(screen.getByRole('button', { name: 'Refaire' }))
  await waitFor(() => expect(config.api.rejectProposal).toHaveBeenCalledWith(12, 9))
  await waitFor(() => expect(drafting.request).toHaveBeenCalledWith('exercise-feedback', 'exercise', 12))
})
