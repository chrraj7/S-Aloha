import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

const ex = {
  conduct: vi.fn(), start: vi.fn(() => Promise.resolve({})), stepGesture: vi.fn(() => Promise.resolve({})), recover: vi.fn(() => Promise.resolve({})),
  finish: vi.fn(() => Promise.resolve({})), addLog: vi.fn(() => Promise.resolve({})), addStep: vi.fn(() => Promise.resolve({})),
  correctStart: vi.fn(() => Promise.resolve({})), stepTimes: vi.fn(() => Promise.resolve({})),
}
const cis = vi.fn(() => Promise.resolve([{ id: 55, reference: 'CI-2027-0012', title: 'pare-feu' }]))
let leads = true
let user = { username: 'lova.rabe', role: 'User' }
vi.mock('../../../api', () => ({
  api: { exercises: new Proxy({}, { get: (_, k) => (...a) => ex[k](...a) }), configurationItems: { list: (...a) => cis(...a) } }, getUser: () => user,
}))
vi.mock('./useLeads', () => ({ default: () => leads }))

import ExerciseConduct, { PERIOD_MS } from './ExerciseConduct'

const step = (id, title, wave, extra = {}) => ({
  id, title, hidden: false, wave, plannedHours: 1, startedAt: null, assigneeId: null, assigneeDisplayName: null, attempts: 0, beforePrerequisites: false,
  failedPrerequisites: [], status: 'À faire', ...extra })
const table = (extra = {}) => ({
  now: '2027-03-10T11:30:00Z', done: 1, total: 4, waves: [{ wave: 1, done: 1, total: 1 }, { wave: 2, done: 0, total: 3 }],
  ready: [step(3, 'CI-2027-0009 appli-b', 2, { assigneeId: 'Fara.Rasoa', assigneeDisplayName: 'Fara Rasoa' })],
  running: [step(2, 'CI-2027-0007 vm-mail', 2, { status: 'En cours', startedAt: '2027-03-10T09:30:00Z', attempts: 2, beforePrerequisites: true })],
  late: [{ id: 2 }],
  failed: [step(4, 'CI d\'un autre périmètre', 2, { status: 'En échec', hidden: true, failedPrerequisites: ['CI-2027-0001 hote'] })],
  services: [
    { id: 7, reference: 'SVC-2027-0007', title: 'Messagerie', criticality: 'Élevée', rtoHours: 4, elapsedHours: 2.5, projectedAt: '2027-03-10T15:00:00Z', incomplete: false, state: 'en risque', recoveredAt: null, recoveryHours: null, partial: false },
    { id: 8, reference: 'SVC-2027-0008', title: 'Paie', criticality: 'Faible', rtoHours: 8, elapsedHours: 2.5, projectedAt: null, incomplete: false, state: 'repris', recoveredAt: '2027-03-10T10:30:00Z', recoveryHours: 1.5, partial: true }],
  curve: [{ at: '2027-03-10T09:00:00Z', share: 0 }, { at: '2027-03-10T10:30:00Z', share: 25 }], ...extra })
const conduct = (extra = {}) => ({
  exercise: { id: 12, reference: 'EXE-2027-0003', status: 'En cours', measured: true, startedAt: '2027-03-10T09:00:00Z' }, table: table(extra),
  log: [{ id: 2, at: '2027-03-10T09:40:00Z', kind: 'Difficulté', text: 'Étape en échec : vm-mail.', author: 'lova.rabe', authorDisplayName: 'Lova Rabe', automatic: true, enteredAfterwards: false },
    { id: 1, at: '2027-03-10T09:00:00Z', kind: 'Fait marquant', text: 'Départ de l\'opération.', author: 'lova.rabe', authorDisplayName: 'Lova Rabe', automatic: true, enteredAfterwards: false }] })
const exercise = (extra = {}) => ({ id: 12, perimeterId: 2, status: 'En cours', startedAt: '2027-03-10T09:00:00Z', startEnteredAfterwards: false, ...extra })

beforeEach(() => { ex.conduct.mockImplementation(() => Promise.resolve(conduct())) })
afterEach(() => { cleanup(); vi.useRealTimers(); Object.values(ex).forEach(f => f.mockClear()); cis.mockClear(); leads = true; user = { username: 'lova.rabe', role: 'User' } })
const wrap = (e = exercise(), onChanged = vi.fn(() => Promise.resolve())) => render(<MemoryRouter><ExerciseConduct exercise={e} onChanged={onChanged} /></MemoryRouter>)
const rowOf = (name, text) => within(screen.getByRole('table', { name })).getAllByRole('row').find(r => r.textContent.includes(text))

it('SCM-13 : préparé, l\'exercice se démarre par qui le mène, après confirmation', async () => {
  const onChanged = vi.fn(() => Promise.resolve())
  wrap(exercise({ status: 'Préparé', startedAt: null }), onChanged)
  expect(ex.conduct).not.toHaveBeenCalled()
  fireEvent.click(screen.getByRole('button', { name: 'Démarrer l’opération' }))
  fireEvent.click(await screen.findByRole('button', { name: 'Démarrer' }))
  await waitFor(() => expect(ex.start).toHaveBeenCalledWith(12))
  await waitFor(() => expect(onChanged).toHaveBeenCalled())
  cleanup()
  leads = false
  wrap(exercise({ status: 'Préparé', startedAt: null }))
  expect(screen.queryByRole('button', { name: 'Démarrer l’opération' })).toBeNull()
})

it('#801 : une reprise projetée un autre jour que la lecture porte sa date ; le détail des vagues ne se coupe qu’entre deux vagues', async () => {
  const services = table().services.map(x => (x.id === 7 ? { ...x, projectedAt: '2027-03-12T15:00:00Z' } : x))
  ex.conduct.mockImplementation(() => Promise.resolve(conduct({ services })))
  wrap()
  await screen.findByText('Étapes faites')
  const cell = rowOf('Services visés', 'Messagerie').querySelector('td[data-label="Reprise projetée"]')
  expect(cell.textContent).toMatch(/^12\/03\/2027 \d{2}:\d{2}/)
  // Une vague se lit d'un seul tenant : espaces insécables dans la vague, l'espace ordinaire seulement autour de « · ».
  const sub = screen.getByText(/^vague 1/)
  expect(sub.textContent.split(' · ')).toEqual(['vague\u00a01\u00a0:\u00a01/1', 'vague\u00a02\u00a0:\u00a00/3'])
})

it('SCM-25 : le tableau de conduite — avancement, états des services, étapes en retard, en échec, avant leurs prérequis', async () => {
  wrap()
  expect(await screen.findByText('Étapes faites')).toBeTruthy()
  expect(ex.conduct).toHaveBeenCalledWith(12)
  expect(screen.getByText('1 / 4')).toBeTruthy()
  expect(screen.getByText('vague 1 : 1/1 · vague 2 : 0/3')).toBeTruthy()
  expect(screen.getByText('1 en retard')).toBeTruthy()
  const mail = rowOf('Services visés', 'Messagerie')
  expect(mail.textContent).toContain('en risque')
  expect(mail.textContent).toContain('2,5 h')
  const pay = rowOf('Services visés', 'Paie')
  expect(pay.textContent).toContain('repris en 1,5 h')
  expect(pay.textContent).toContain('partielle')
  // Un service repris n'offre plus de reprise à prononcer.
  expect(within(pay).queryByRole('button', { name: 'Prononcer la reprise' })).toBeNull()
  const vm = rowOf('Étapes en cours', 'vm-mail')
  expect(vm.textContent).toContain('en retard')
  expect(vm.textContent).toContain('avant ses prérequis')
  expect(vm.textContent).toContain('tentative 2')
  expect(rowOf('Étapes en échec', 'CI d\'un autre périmètre').textContent).toContain('prérequis en échec')
  expect(screen.getByRole('region', { name: 'Journal' }).textContent).toContain('Étape en échec : vm-mail.')
})

it('SCM-13 : chaque geste sur une étape est sa propre requête, puis le tableau se relit', async () => {
  wrap()
  await screen.findByText('Étapes faites')
  fireEvent.click(screen.getByRole('button', { name: 'Terminer : CI-2027-0007 vm-mail' }))
  await waitFor(() => expect(ex.stepGesture).toHaveBeenCalledWith(12, 2, 'finish'))
  await waitFor(() => expect(ex.conduct).toHaveBeenCalledTimes(2))
  fireEvent.click(screen.getByRole('button', { name: 'Lancer : CI-2027-0009 appli-b' }))
  await waitFor(() => expect(ex.stepGesture).toHaveBeenCalledWith(12, 3, 'start'))
  fireEvent.click(screen.getByRole('button', { name: 'Reprendre : CI d\'un autre périmètre' }))
  await waitFor(() => expect(ex.stepGesture).toHaveBeenCalledWith(12, 4, 'start'))
})

it('SCM-13 : un intervenant n\'agit que sur son étape ; il écrit au journal, sans terminer l\'opération', async () => {
  leads = false
  user = { username: 'fara.rasoa', role: 'User' }
  wrap()
  await screen.findByText('Étapes faites')
  expect(screen.getByRole('button', { name: 'Lancer : CI-2027-0009 appli-b' })).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Terminer : CI-2027-0007 vm-mail' })).toBeNull()
  expect(screen.queryByRole('form', { name: 'Fin de l’opération' })).toBeNull()
  expect(screen.queryByText('Saisir après coup')).toBeNull()
  fireEvent.change(screen.getByLabelText('Nature de l’entrée'), { target: { value: 'Décision' } })
  fireEvent.change(screen.getByLabelText('Entrée du journal'), { target: { value: 'On bascule.' } })
  fireEvent.click(screen.getByRole('button', { name: 'Inscrire au journal' }))
  await waitFor(() => expect(ex.addLog).toHaveBeenCalledWith(12, { kind: 'Décision', text: 'On bascule.' }))
})

it('SCM-14 : la reprise d\'un service se prononce avec la perte de données, ou l\'on y renonce avec un motif', async () => {
  wrap()
  await screen.findByText('Étapes faites')
  fireEvent.click(within(rowOf('Services visés', 'Messagerie')).getByRole('button', { name: 'Prononcer la reprise' }))
  fireEvent.change(screen.getByLabelText('Perte de données constatée de Messagerie, en heures'), { target: { value: '0.5' } })
  fireEvent.click(screen.getByRole('button', { name: 'Reprise prononcée' }))
  await waitFor(() => expect(ex.recover).toHaveBeenCalledWith(12, 7, { dataLossHours: 0.5, comment: null }))
  fireEvent.click(within(rowOf('Services visés', 'Messagerie')).getByRole('button', { name: 'Non repris' }))
  fireEvent.change(screen.getByLabelText('Motif pour ne pas reprendre Messagerie'), { target: { value: 'Hors de portée.' } })
  fireEvent.click(screen.getByRole('button', { name: 'Marquer non repris' }))
  await waitFor(() => expect(ex.recover).toHaveBeenCalledWith(12, 7, { notRecovered: true, reason: 'Hors de portée.' }))
  // Le refus de l'API (qui n'a pas autorité sur le service) se lit.
  ex.recover.mockImplementationOnce(() => Promise.reject(new Error('Accès réservé')))
  fireEvent.click(within(rowOf('Services visés', 'Messagerie')).getByRole('button', { name: 'Non repris' }))
  fireEvent.change(screen.getByLabelText('Motif pour ne pas reprendre Messagerie'), { target: { value: 'x' } })
  fireEvent.click(screen.getByRole('button', { name: 'Marquer non repris' }))
  expect((await screen.findByRole('alert')).textContent).toBe('Accès réservé')
})

// #829, point 1 : à quatre yeux, l'organisateur n'a plus de bouton qui ouvre une saisie qu'on lui refuserait ; il le lit,
// et « Non repris » lui reste.
it('#829 : à quatre yeux, l\'organisateur lit que la reprise se prononce par un autre ; « Non repris » lui reste', async () => {
  ex.conduct.mockImplementation(() => Promise.resolve({ ...conduct(), exercise: { ...conduct().exercise, organizerBarredFromRecovery: true } }))
  wrap()
  await screen.findByText('Étapes faites')
  const row = within(rowOf('Services visés', 'Messagerie'))
  expect(row.queryByRole('button', { name: 'Prononcer la reprise' })).toBeNull()
  expect(row.getByText(/À quatre yeux : la reprise se prononce par un autre que l’organisateur/)).toBeTruthy()
  fireEvent.click(row.getByRole('button', { name: 'Non repris' }))
  fireEvent.change(screen.getByLabelText('Motif pour ne pas reprendre Messagerie'), { target: { value: 'En attente du second regard.' } })
  fireEvent.click(screen.getByRole('button', { name: 'Marquer non repris' }))
  await waitFor(() => expect(ex.recover).toHaveBeenCalledWith(12, 7, { notRecovered: true, reason: 'En attente du second regard.' }))
})

it('SCM-14 : au clavier, le formulaire de reprise prend le foyer à son ouverture et le rend au bouton à sa fermeture', async () => {
  wrap()
  await screen.findByText('Étapes faites')
  const row = () => within(rowOf('Services visés', 'Messagerie'))
  fireEvent.click(row().getByRole('button', { name: 'Prononcer la reprise' }))
  await waitFor(() => expect(document.activeElement).toBe(screen.getByLabelText('Perte de données constatée de Messagerie, en heures')))
  fireEvent.click(row().getByRole('button', { name: 'Annuler' }))
  await waitFor(() => expect(document.activeElement).toBe(row().getByRole('button', { name: 'Prononcer la reprise' })))
  fireEvent.click(row().getByRole('button', { name: 'Non repris' }))
  await waitFor(() => expect(document.activeElement).toBe(screen.getByLabelText('Motif pour ne pas reprendre Messagerie')))
  fireEvent.click(row().getByRole('button', { name: 'Annuler' }))
  await waitFor(() => expect(document.activeElement).toBe(row().getByRole('button', { name: 'Non repris' })))
})

it('SCM-13, SCM-17 : une dépendance découverte s\'ajoute par la référence de son CI ; la fin demande le résultat', async () => {
  const onChanged = vi.fn(() => Promise.resolve())
  wrap(exercise(), onChanged)
  await screen.findByText('Étapes faites')
  fireEvent.change(screen.getByLabelText('Étape à ajouter'), { target: { value: 'ci-2027-0012' } })
  fireEvent.click(screen.getByRole('button', { name: 'Ajouter l’étape' }))
  await waitFor(() => expect(ex.addStep).toHaveBeenCalledWith(12, { configurationItemId: 55 }))
  expect(cis).toHaveBeenCalledWith({ q: 'CI-2027-0012' })
  fireEvent.change(screen.getByLabelText('Étape à ajouter'), { target: { value: 'Prévenir la direction' } })
  fireEvent.click(screen.getByRole('button', { name: 'Ajouter l’étape' }))
  await waitFor(() => expect(ex.addStep).toHaveBeenCalledWith(12, { title: 'Prévenir la direction' }))
  fireEvent.change(screen.getByLabelText('Résultat, au regard des objectifs'), { target: { value: 'Partiellement atteint' } })
  // La fin se confirme : annulée, rien ne part.
  fireEvent.click(screen.getByRole('button', { name: 'Terminer l’opération' }))
  fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Annuler' }))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
  expect(ex.finish).not.toHaveBeenCalled()
  fireEvent.click(screen.getByRole('button', { name: 'Terminer l’opération' }))
  fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Terminer l’opération' }))
  await waitFor(() => expect(ex.finish).toHaveBeenCalledWith(12, 'Partiellement atteint', expect.any(Array)))
  await waitFor(() => expect(onChanged).toHaveBeenCalled())
})

it('SCM-18 : T0 et les instants d\'une étape se saisissent après coup, à l\'heure de l\'organisation', async () => {
  wrap()
  await screen.findByText('Étapes faites')
  fireEvent.change(screen.getByLabelText('Départ (T0)'), { target: { value: '2027-03-10T08:00' } })
  fireEvent.change(screen.getByLabelText('Motif de la correction du départ'), { target: { value: 'Sur le papier.' } })
  fireEvent.click(screen.getByRole('button', { name: 'Corriger le départ' }))
  await waitFor(() => expect(ex.correctStart).toHaveBeenCalled())
  expect(ex.correctStart.mock.calls[0][1]).toMatchObject({ reason: 'Sur le papier.' })
  expect(ex.correctStart.mock.calls[0][1].startedAt).toMatch(/^2027-03-1\dT\d\d:00:00\.000Z$/)
  fireEvent.change(screen.getByLabelText('Étape'), { target: { value: '3' } })
  fireEvent.change(screen.getByLabelText('Début'), { target: { value: '2027-03-10T10:00' } })
  fireEvent.change(screen.getByLabelText('Fin'), { target: { value: '2027-03-10T11:00' } })
  fireEvent.change(screen.getByLabelText('Issue'), { target: { value: 'En échec' } })
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer les instants' }))
  await waitFor(() => expect(ex.stepTimes).toHaveBeenCalled())
  expect(ex.stepTimes.mock.calls[0].slice(0, 2)).toEqual([12, 3])
  expect(ex.stepTimes.mock.calls[0][2].outcome).toBe('En échec')
})

it('SCM-26 : le tableau se relit toutes les 15 secondes tant que la page est à l\'écran, et dit quand le serveur ne répond plus', async () => {
  vi.useFakeTimers()
  wrap()
  await act(async () => { await vi.advanceTimersByTimeAsync(0) })
  expect(ex.conduct).toHaveBeenCalledTimes(1)
  expect(screen.getByText(/Relu toutes les 15 secondes/)).toBeTruthy()
  ex.conduct.mockImplementation(() => Promise.resolve(conduct({ done: 2 })))
  await act(async () => { await vi.advanceTimersByTimeAsync(PERIOD_MS) })
  expect(ex.conduct).toHaveBeenCalledTimes(2)
  expect(screen.getByText('2 / 4')).toBeTruthy()
  Object.defineProperty(document, 'hidden', { configurable: true, value: true })
  await act(async () => { await vi.advanceTimersByTimeAsync(4 * PERIOD_MS) })
  expect(ex.conduct).toHaveBeenCalledTimes(2)
  Object.defineProperty(document, 'hidden', { configurable: true, value: false })
  ex.conduct.mockImplementation(() => Promise.reject(new Error('Une erreur est survenue (503)')))
  await act(async () => { document.dispatchEvent(new Event('visibilitychange')); await vi.advanceTimersByTimeAsync(0) })
  expect(ex.conduct).toHaveBeenCalledTimes(3)
  expect(screen.getByText(/Le serveur ne répond plus \(Une erreur est survenue \(503\)\)\. Le tableau date de/)).toBeTruthy()
  expect(screen.getByText('2 / 4')).toBeTruthy()
})

it('terminée, l\'opération se lit sans geste ; close, sans journal à écrire', async () => {
  ex.conduct.mockImplementation(() => Promise.resolve({ ...conduct({ running: [], late: [], ready: [] }), exercise: { id: 12, status: 'Réalisé', measured: true } }))
  wrap(exercise({ status: 'Réalisé' }))
  expect(await screen.findByText(/L’opération est terminée/)).toBeTruthy()
  expect(screen.queryByRole('button', { name: /^Reprendre/ })).toBeNull()
  expect(screen.queryByRole('form', { name: 'Fin de l’opération' })).toBeNull()
  // Jusqu'à la clôture, le journal et les instants se complètent encore.
  expect(screen.getByLabelText('Entrée du journal')).toBeTruthy()
  expect(screen.getByText('Saisir après coup')).toBeTruthy()
  cleanup()
  wrap(exercise({ status: 'Clos' }))
  await screen.findByText(/L’opération est terminée/)
  expect(screen.queryByLabelText('Entrée du journal')).toBeNull()
  expect(screen.queryByText('Saisir après coup')).toBeNull()
})
