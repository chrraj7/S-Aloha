import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

const update = vi.fn(() => Promise.resolve({}))
const correctPresences = vi.fn(() => Promise.resolve({}))
const search = vi.fn(() => Promise.resolve([{ type: 'Group', id: 'Astreinte', displayName: 'Astreinte' }, { type: 'User', id: 'fara.rasoa', displayName: 'Fara Rasoa' }]))
let user = { username: 'lova.rabe', role: 'User' }
let managed = true
vi.mock('../../../api', () => ({
  api: { exercises: { update: (...a) => update(...a), correctPresences: (...a) => correctPresences(...a) }, directory: { search: (...a) => search(...a) }, services: { list: () => Promise.resolve([]) } },
  getUser: () => user,
}))
vi.mock('../../../core/useManagerOn', () => ({ default: () => managed }))

import { Participants } from './ExerciseDetail'
import { exerciseConfig, exercisePayload, measured } from '../config'

afterEach(() => { cleanup(); update.mockClear(); search.mockClear(); user = { username: 'lova.rabe', role: 'User' }; managed = true })

const services = [{ id: 3, title: 'Messagerie', status: 'En service' }, { id: 4, title: 'Projet', status: 'En conception' }, { id: 5, title: 'Ancien', status: 'Retiré' }]
const config = exerciseConfig(services)
const exercise = (extra = {}) => ({
  id: 12, perimeterId: 2, reference: 'EXE-2026-0003', title: 'Reprise de la messagerie', status: 'Planifié', type: 'Reprise', format: 'Simulation',
  scenarioKind: 'Perte d\'un site', plannedOn: '2027-03-10T00:00:00Z', scenario: '', objectives: '', cancellationReason: null,
  ownerType: 'User', ownerId: 'hery.rakoto', ownerDisplayName: 'Hery Rakoto', services: [{ id: 3, title: 'Messagerie' }],
  participants: [{ principalType: 'User', principalId: 'fara.rasoa', principalDisplayName: 'Fara Rasoa', present: null }], ...extra,
})
const renderFor = e => render(<MemoryRouter><Participants config={config} exercise={e} onChanged={() => {}} /></MemoryRouter>)

it('la configuration propose les services qui se visent et laisse à leurs onglets les étapes à données', () => {
  const field = config.fields.find(f => f.key === 'serviceIds')
  expect(field.options).toEqual([{ value: 3, label: 'Messagerie' }, { value: 5, label: 'Ancien (retiré)' }])
  expect(config.statuses.filter(s => s.ownAction).map(s => s.value)).toEqual(['En cours', 'Réalisé', 'Clos'])
  expect(measured(exercise())).toBe(true)
  expect(measured(exercise({ format: 'Sur table' }))).toBe(false)
  expect(measured(exercise({ type: 'Crise' }))).toBe(false)
  // La fiche telle que l'API l'attend : services visés en identifiants, date du calendrier, statut inchangé.
  expect(exercisePayload(config, exercise())).toMatchObject({
    title: 'Reprise de la messagerie', type: 'Reprise', format: 'Simulation', serviceIds: [3], plannedOn: '2027-03-10T00:00:00.000Z',
    ownerId: 'hery.rakoto', ownerType: 'User', status: 'Planifié',
  })
})

it('un gestionnaire ajoute et retire un participant, enregistré aussitôt avec le reste de la fiche', async () => {
  renderFor(exercise())
  expect(screen.getByText('Fara Rasoa')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Ajouter un participant'), { target: { value: 'as' } })
  fireEvent.click(await screen.findByText('Astreinte'))
  expect(update).toHaveBeenCalledWith(12, expect.objectContaining({
    status: 'Planifié', serviceIds: [3],
    participants: [expect.objectContaining({ principalId: 'fara.rasoa' }), { principalType: 'Group', principalId: 'Astreinte', principalDisplayName: 'Astreinte' }],
  }))
  // Déjà participant : rien n'est renvoyé.
  update.mockClear()
  fireEvent.change(screen.getByLabelText('Ajouter un participant'), { target: { value: 'fa' } })
  fireEvent.click((await screen.findAllByText('Fara Rasoa')).at(-1))
  expect(update).not.toHaveBeenCalled()
  fireEvent.click(screen.getByRole('button', { name: 'Retirer Fara Rasoa' }))
  expect(update).toHaveBeenCalledWith(12, expect.objectContaining({ participants: [] }))
})

it('l\'organisateur mène l\'exercice sans être gestionnaire ; un autre membre le lit seulement', () => {
  managed = false
  renderFor(exercise())
  expect(screen.queryByLabelText('Ajouter un participant')).toBeNull()
  expect(screen.queryByRole('button', { name: 'Retirer Fara Rasoa' })).toBeNull()
  cleanup()
  user = { username: 'Hery.Rakoto', role: 'User' }
  renderFor(exercise())
  expect(screen.getByLabelText('Ajouter un participant')).toBeTruthy()
})

it('clos, l\'exercice est figé ; sans participant, la fiche dit qu\'il en faut un ; la présence se lit', () => {
  renderFor(exercise({ status: 'Clos', participants: [{ principalType: 'User', principalId: 'fara.rasoa', principalDisplayName: 'Fara Rasoa', present: false }] }))
  expect(screen.queryByLabelText('Ajouter un participant')).toBeNull()
  expect(screen.getByText('· absent')).toBeTruthy()
  cleanup()
  renderFor(exercise({ participants: [] }))
  expect(screen.getByText(/Aucun participant désigné/)).toBeTruthy()
})

it('SCM-12, SCM-04 : démarré, l’exercice fige type, format et services ; un participant à la présence notée ne se retire plus', () => {
  const ro = (key, e) => config.fields.find(f => f.key === key).readOnly({}, e)
  for (const status of ['Planifié', 'Préparé']) expect(['type', 'format', 'serviceIds'].map(k => ro(k, exercise({ status })))).toEqual([false, false, false])
  for (const status of ['En cours', 'Réalisé']) expect(['type', 'format', 'serviceIds'].map(k => ro(k, exercise({ status })))).toEqual([true, true, true])
  // SCM-16 : une activation réelle En cours ajoute des services.
  expect(ro('serviceIds', exercise({ status: 'En cours', format: 'Activation réelle' }))).toBe(false)
  expect(ro('serviceIds', exercise({ status: 'Réalisé', format: 'Activation réelle' }))).toBe(true)
  renderFor(exercise({ status: 'Réalisé', participants: [
    { principalType: 'User', principalId: 'fara.rasoa', principalDisplayName: 'Fara Rasoa', present: false },
    { principalType: 'Group', principalId: 'Astreinte', principalDisplayName: 'Astreinte', present: null },
  ] }))
  expect(screen.queryByRole('button', { name: 'Retirer Fara Rasoa' })).toBeNull()
  expect(screen.getByRole('button', { name: 'Retirer Astreinte' })).toBeTruthy()
})

it('SCM-04 : une présence notée ne se corrige que par l’Admin, sur un exercice Réalisé, avec un motif', async () => {
  const realized = exercise({ status: 'Réalisé', participants: [{ principalType: 'User', principalId: 'fara.rasoa', principalDisplayName: 'Fara Rasoa', present: false }] })
  renderFor(realized)
  expect(screen.queryByRole('form', { name: 'Corriger une présence' })).toBeNull()
  cleanup()
  user = { username: 'admin', role: 'Admin' }
  renderFor(exercise())
  expect(screen.queryByRole('form', { name: 'Corriger une présence' })).toBeNull()   // Planifié : rien à corriger
  cleanup()
  renderFor(realized)
  fireEvent.change(screen.getByLabelText('Participant'), { target: { value: 'User:fara.rasoa' } })
  fireEvent.change(screen.getByLabelText('Motif de la correction'), { target: { value: 'Noté absent à tort.' } })
  fireEvent.click(screen.getByRole('button', { name: 'Corriger la présence' }))
  expect(correctPresences).toHaveBeenCalledWith(12, [{ principalType: 'User', principalId: 'fara.rasoa', present: true }], 'Noté absent à tort.')
})
