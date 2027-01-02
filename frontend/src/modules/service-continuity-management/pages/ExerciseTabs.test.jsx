import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

const ex = {
  plan: vi.fn(), dressPlan: vi.fn(() => Promise.resolve({})), planCsv: vi.fn(() => Promise.resolve()), addStep: vi.fn(() => Promise.resolve({})),
  updateStep: vi.fn(() => Promise.resolve({})), removeStep: vi.fn(() => Promise.resolve(null)), realize: vi.fn(() => Promise.resolve({})),
  findings: vi.fn(), addFinding: vi.fn(() => Promise.resolve({})), updateFinding: vi.fn(() => Promise.resolve({})),
  removeFinding: vi.fn(() => Promise.resolve(null)), proposeImprovement: vi.fn(() => Promise.resolve({})), close: vi.fn(() => Promise.resolve({})),
}
let leads = true
vi.mock('../../../api', () => ({
  api: { exercises: new Proxy({}, { get: (_, k) => (...a) => ex[k](...a) }), directory: { search: () => Promise.resolve([{ type: 'User', id: 'fara.rasoa', displayName: 'Fara Rasoa' }]) } },
  getUser: () => ({ username: 'lova.rabe', role: 'Manager' }),
}))
vi.mock('./useLeads', () => ({ default: () => leads }))

import ExercisePlan from './ExercisePlan'
import ExerciseRealization from './ExerciseRealization'
import ExerciseFindings from './ExerciseFindings'

const step = (id, title, wave, extra = {}) => ({
  id, configurationItemId: id + 100, title, hidden: false, free: false, wave, inCycle: false, plannedHours: null, procedureArticleId: null,
  procedureTitle: null, recoverySite: null, assigneeId: null, assigneeDisplayName: null, status: 'À faire', exclusionReason: null, serviceIds: [3], testRecorded: null, ...extra })
const steps = () => [
  step(1, 'CI d\'un autre périmètre', 1, { hidden: true, configurationItemId: null }),
  step(2, 'CI-2026-0007 vm-mail', 2, { plannedHours: 2, recoverySite: 'Salle B', assigneeId: 'fara.rasoa', assigneeDisplayName: 'Fara Rasoa' }),
  step(3, 'CI-2026-0009 appli-b', 2, { status: 'Sans objet', exclusionReason: 'Hors du scénario.' }),
  step(4, 'Prévenir les métiers', 1, { free: true, configurationItemId: null, plannedHours: 0.5 }),
]
const exercise = (extra = {}) => ({
  id: 12, perimeterId: 2, reference: 'EXE-2026-0003', title: 'Reprise de la messagerie', status: 'Préparé', type: 'Reprise', format: 'Simulation',
  updatedAt: '2026-12-21T10:00:00Z', services: [{ id: 3, title: 'Messagerie', rtoHours: 4, recoveryHours: null, dataLossHours: null }],
  participants: [{ principalType: 'User', principalId: 'fara.rasoa', principalDisplayName: 'Fara Rasoa' }, { principalType: 'Group', principalId: 'Astreinte', principalDisplayName: 'Astreinte' }],
  performedOn: null, durationHours: null, result: null, feedback: null, ...extra })
const finding = (id, text, severity, extra = {}) => ({
  id, text, severity, followUp: null, linkedType: null, linkedId: null, linkedReference: null, acceptanceReason: null,
  createdBy: 'fara.rasoa', createdByDisplayName: 'Fara Rasoa', createdAt: '2026-12-21T09:00:00Z', ...extra })

beforeEach(() => {
  ex.plan.mockImplementation(() => Promise.resolve({ id: 12, reference: 'EXE-2026-0003', measured: true, editable: true, waves: 2, steps: steps() }))
  ex.findings.mockImplementation(() => Promise.resolve([finding(1, 'Numéros d\'astreinte périmés.', 'Mineur'), finding(2, 'Aucune cellule de crise.', 'Majeur')]))
})
afterEach(() => { cleanup(); Object.values(ex).forEach(f => f.mockClear()); leads = true })
const wrap = node => render(<MemoryRouter>{node}</MemoryRouter>)
const rowOf = (table, text) => within(table).getAllByRole('row').find(r => r.textContent.includes(text))

// #828, point 1 (option A) : le plan imprimé est la feuille de conduite (SCM-12, SCM-18) : trois colonnes vides
// « Début », « Fin », « Issue » à remplir à la main, sans les actions ni l'ajout d'une action libre.
it('#828 : le plan imprimé porte les colonnes à remplir à la main, sans ses actions', async () => {
  wrap(<ExercisePlan exercise={exercise()} onChanged={() => Promise.resolve()} />)
  const table = await screen.findByRole('table', { name: 'Plan d’exécution' })
  const heads = within(table).getAllByRole('columnheader')
  for (const h of ['Début', 'Fin', 'Issue']) {
    const th = heads.find(t => t.textContent === h)
    expect(th, h).toBeDefined()
    expect(th.classList.contains('print-only')).toBe(true)
  }
  const vm = rowOf(table, 'vm-mail')
  expect(vm.querySelectorAll('td.print-only')).toHaveLength(3)
  expect([...vm.querySelectorAll('td.print-only')].every(td => td.textContent === '')).toBe(true)
  expect(heads.find(t => t.textContent === 'Actions').classList.contains('no-print')).toBe(true)
  expect(screen.getByRole('form', { name: 'Ajouter une action libre' }).classList.contains('no-print')).toBe(true)
})

it('SCM-12 : le plan se lit par vagues ; le CI d\'un autre périmètre n\'est pas décrit', async () => {
  wrap(<ExercisePlan exercise={exercise()} onChanged={() => Promise.resolve()} />)
  const table = await screen.findByRole('table', { name: 'Plan d’exécution' })
  expect(ex.plan).toHaveBeenCalledWith(12)
  expect(rowOf(table, 'CI d\'un autre périmètre').querySelector('a')).toBeNull()
  const vm = rowOf(table, 'vm-mail')
  expect(vm.querySelector('a').getAttribute('href')).toBe('/configuration/102')
  expect(vm.textContent).toContain('2 h')
  // Le champ de l'intervenant porte un libellé court, lisible dans la colonne des actions ; son nom complet est dit aux lecteurs d'écran.
  expect(within(vm).getByLabelText('Intervenant de CI-2026-0007 vm-mail').getAttribute('placeholder')).toBe('Remplacer…')
  expect(vm.textContent).toContain('Salle B')
  expect(vm.textContent).toContain('Fara Rasoa')
  expect(rowOf(table, 'appli-b').textContent).toContain('Sans objet Hors du scénario.')
  expect(rowOf(table, 'Prévenir les métiers').textContent).toContain('action libre')
  fireEvent.click(screen.getByRole('button', { name: 'Feuille de conduite (CSV)' }))
  expect(ex.planCsv).toHaveBeenCalledWith(12)
})

it('SCM-12 : qui mène l\'exercice redresse le plan, écarte une étape avec un motif, la remet, ajoute et retire une action libre', async () => {
  wrap(<ExercisePlan exercise={exercise()} onChanged={() => Promise.resolve()} />)
  const table = await screen.findByRole('table', { name: 'Plan d’exécution' })
  fireEvent.click(screen.getByRole('button', { name: 'Redresser le plan' }))
  await waitFor(() => expect(ex.dressPlan).toHaveBeenCalledWith(12))
  expect(await screen.findByText('Plan dressé depuis la cartographie.')).toBeTruthy()

  fireEvent.click(within(rowOf(screen.getByRole('table', { name: 'Plan d’exécution' }), 'vm-mail')).getByRole('button', { name: 'Écarter du champ' }))
  fireEvent.change(screen.getByLabelText('Motif pour écarter CI-2026-0007 vm-mail'), { target: { value: 'Déjà testée.' } })
  fireEvent.click(screen.getByRole('button', { name: 'Écarter' }))
  await waitFor(() => expect(ex.updateStep).toHaveBeenCalledWith(12, 2, { excluded: true, exclusionReason: 'Déjà testée.' }))
  fireEvent.click(await screen.findByRole('button', { name: 'Remettre dans le champ' }))
  await waitFor(() => expect(ex.updateStep).toHaveBeenCalledWith(12, 3, { excluded: false }))

  fireEvent.change(await screen.findByLabelText('Action libre'), { target: { value: 'Ouvrir la salle' } })
  fireEvent.change(screen.getByLabelText('Vague'), { target: { value: '2' } })
  fireEvent.click(screen.getByRole('button', { name: 'Ajouter l’action' }))
  await waitFor(() => expect(ex.addStep).toHaveBeenCalledWith(12, { title: 'Ouvrir la salle', wave: 2, plannedHours: null }))
  // #1078 : le retrait d'une action libre se confirme, l'action nommée ; « Annuler » ne retire rien.
  fireEvent.click(await screen.findByRole('button', { name: 'Retirer l’action' }))
  let box = await screen.findByRole('alertdialog', { name: 'Retirer l’action « Prévenir les métiers » ?' })
  fireEvent.click(within(box).getByRole('button', { name: 'Annuler' }))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
  expect(ex.removeStep).not.toHaveBeenCalled()
  fireEvent.click(screen.getByRole('button', { name: 'Retirer l’action' }))
  box = await screen.findByRole('alertdialog', { name: 'Retirer l’action « Prévenir les métiers » ?' })
  const ok = within(box).getByRole('button', { name: 'Retirer' })
  expect(ok.classList.contains('danger')).toBe(true)
  fireEvent.click(ok)
  await waitFor(() => expect(ex.removeStep).toHaveBeenCalledWith(12, 4))
  expect(table).toBeTruthy()
})

it('SCM-12 : un plan figé, ou lu par qui ne mène pas l\'exercice, n\'offre aucune action ; sans étape, il se dresse', async () => {
  leads = false
  wrap(<ExercisePlan exercise={exercise()} onChanged={() => Promise.resolve()} />)
  await screen.findByRole('table', { name: 'Plan d’exécution' })
  expect(screen.queryByRole('button', { name: 'Redresser le plan' })).toBeNull()
  expect(screen.queryByRole('button', { name: 'Écarter du champ' })).toBeNull()
  cleanup()
  leads = true
  ex.plan.mockImplementation(() => Promise.resolve({ id: 12, measured: true, editable: false, waves: 2, steps: [step(2, 'vm', 1, { status: 'Faite', testRecorded: false })] }))
  wrap(<ExercisePlan exercise={exercise({ status: 'Réalisé' })} onChanged={() => Promise.resolve()} />)
  expect(await screen.findByText('test non enregistré')).toBeTruthy()
  expect(screen.getByText(/Le plan est figé\./)).toBeTruthy()
  expect(screen.queryByLabelText('Action libre')).toBeNull()
  cleanup()
  ex.plan.mockImplementation(() => Promise.resolve({ id: 12, measured: true, editable: true, waves: 0, steps: [] }))
  wrap(<ExercisePlan exercise={exercise({ status: 'Planifié' })} onChanged={() => Promise.resolve()} />)
  expect(await screen.findByText('Le plan n’est pas encore dressé.')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Dresser le plan' })).toBeTruthy()
})

it('SCM-05 : la réalisation d\'une Reprise mesurée envoie mesures, issues et présences', async () => {
  const onChanged = vi.fn()
  wrap(<ExerciseRealization exercise={exercise()} onChanged={onChanged} />)
  // Les étapes déjà écartées du champ n'attendent pas d'issue.
  await screen.findByLabelText('Issue de CI-2026-0007 vm-mail')
  expect(screen.queryByLabelText('Issue de CI-2026-0009 appli-b')).toBeNull()
  fireEvent.change(screen.getByLabelText('Date de réalisation *'), { target: { value: '2026-12-20' } })
  fireEvent.change(screen.getByLabelText('Durée (heures) *'), { target: { value: '6' } })
  fireEvent.change(screen.getByLabelText('Résultat, au regard des objectifs *'), { target: { value: 'Atteint' } })
  fireEvent.click(screen.getByLabelText('Astreinte'))   // absente
  fireEvent.change(screen.getByLabelText('Temps de reprise mesuré de Messagerie'), { target: { value: '3.5' } })
  fireEvent.change(screen.getByLabelText('Perte de données constatée de Messagerie'), { target: { value: '0.5' } })
  fireEvent.change(screen.getByLabelText('Issue de CI d\'un autre périmètre'), { target: { value: 'Faite' } })
  fireEvent.change(screen.getByLabelText('Issue de CI-2026-0007 vm-mail'), { target: { value: 'En échec' } })
  fireEvent.change(screen.getByLabelText('Issue de Prévenir les métiers'), { target: { value: 'Sans objet' } })
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer la réalisation' }))
  await waitFor(() => expect(ex.realize).toHaveBeenCalledWith(12, {
    performedOn: '2026-12-20', durationHours: 6, result: 'Atteint',
    presences: [{ principalType: 'User', principalId: 'fara.rasoa', present: true }, { principalType: 'Group', principalId: 'Astreinte', present: false }],
    services: [{ serviceId: 3, recoveryHours: 3.5, dataLossHours: 0.5 }],
    steps: [{ stepId: 1, outcome: 'Faite' }, { stepId: 2, outcome: 'En échec' }, { stepId: 4, outcome: 'Sans objet' }],
  }))
  await waitFor(() => expect(onChanged).toHaveBeenCalled())
})

it('SCM-05 : un exercice Sur table ne porte aucune mesure ; réalisé, l\'onglet en rend compte ; planifié, il renvoie à la préparation', async () => {
  wrap(<ExerciseRealization exercise={exercise({ format: 'Sur table' })} onChanged={() => {}} />)
  expect(screen.getByText(/Rien n’y est exécuté/)).toBeTruthy()
  expect(screen.queryByText('Mesures par service')).toBeNull()
  expect(ex.plan).not.toHaveBeenCalled()
  fireEvent.change(screen.getByLabelText('Durée (heures) *'), { target: { value: '2' } })
  fireEvent.change(screen.getByLabelText('Résultat, au regard des objectifs *'), { target: { value: 'Non atteint' } })
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer la réalisation' }))
  await waitFor(() => expect(ex.realize).toHaveBeenCalled())
  expect(Object.keys(ex.realize.mock.calls[0][1])).toEqual(['performedOn', 'durationHours', 'result', 'presences'])
  cleanup()

  wrap(<ExerciseRealization onChanged={() => {}} exercise={exercise({ status: 'Réalisé', performedOn: '2026-12-20T00:00:00Z', durationHours: 6, result: 'Atteint',
    services: [{ id: 3, title: 'Messagerie', rtoHours: 4, recoveryHours: 3.5, dataLossHours: 0.5 }] })} />)
  const report = screen.getByRole('region', { name: 'Réalisation' })
  expect(report.textContent).toContain('20/12/2026')
  expect(report.textContent).toContain('Atteint')
  expect(within(screen.getByRole('table', { name: 'Mesures par service' })).getAllByRole('row')[1].textContent).toBe('Messagerie4 h3,5 h0,5 h—')
  cleanup()

  wrap(<ExerciseRealization exercise={exercise({ status: 'Planifié' })} onChanged={() => {}} />)
  expect(screen.getByText(/déclarez-le préparé d’abord/)).toBeTruthy()
})

it('SCM-07 : chaque constat reçoit sa suite — amélioration proposée, enregistrement relié, acceptation d\'un Mineur seulement', async () => {
  wrap(<ExerciseFindings exercise={exercise({ status: 'Réalisé' })} onChanged={() => {}} />)
  const [minor, major] = (await screen.findAllByRole('listitem'))
  expect(minor.textContent).toContain('Sans suite')
  // Un constat Majeur ne s'accepte pas : le bouton n'est pas offert.
  expect(within(major).queryByRole('button', { name: 'Accepter' })).toBeNull()
  fireEvent.click(within(major).getByRole('button', { name: 'Proposer une amélioration' }))
  await waitFor(() => expect(ex.proposeImprovement).toHaveBeenCalledWith(12, 2))
  expect(await screen.findByText('Amélioration proposée au registre d’amélioration continue.')).toBeTruthy()

  fireEvent.click(within(screen.getAllByRole('listitem')[0]).getByRole('button', { name: 'Accepter' }))
  fireEvent.change(screen.getByLabelText('Motif de l’acceptation'), { target: { value: 'Liste refaite.' } })
  fireEvent.click(screen.getByRole('button', { name: 'Accepter' }))
  await waitFor(() => expect(ex.updateFinding).toHaveBeenCalledWith(12, 1, { accepted: true, acceptanceReason: 'Liste refaite.' }))
  fireEvent.click(within((await screen.findAllByRole('listitem'))[0]).getByRole('button', { name: 'Relier un problème ou un changement' }))
  fireEvent.change(screen.getByLabelText('Référence à relier'), { target: { value: 'PRB-2027-0004' } })
  fireEvent.click(screen.getByRole('button', { name: 'Relier' }))
  await waitFor(() => expect(ex.updateFinding).toHaveBeenCalledWith(12, 1, { linkedReference: 'PRB-2027-0004' }))

  fireEvent.change(screen.getByLabelText('Constat'), { target: { value: 'Salle fermée à clé.' } })
  fireEvent.change(screen.getByLabelText('Gravité'), { target: { value: 'Majeur' } })
  fireEvent.click(screen.getByRole('button', { name: 'Ajouter le constat' }))
  await waitFor(() => expect(ex.addFinding).toHaveBeenCalledWith(12, { text: 'Salle fermée à clé.', severity: 'Majeur' }))
})

it('SCM-08 : la clôture attend une suite à chaque constat et le retour d\'expérience ; clos, l\'exercice est figé', async () => {
  const onChanged = vi.fn()
  wrap(<ExerciseFindings exercise={exercise({ status: 'Réalisé' })} onChanged={onChanged} />)
  expect(await screen.findByText(/2 constats n’ont pas encore de suite\./)).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Clore l’exercice' }).disabled).toBe(true)
  cleanup()

  ex.findings.mockImplementation(() => Promise.resolve([
    finding(1, 'Numéros périmés.', 'Mineur', { followUp: 'Accepté', acceptanceReason: 'Liste refaite.' }),
    finding(2, 'Aucune cellule de crise.', 'Majeur', { followUp: 'Amélioration', linkedType: 'improvement', linkedId: 41, linkedReference: 'AMI-2026-0041' })]))
  wrap(<ExerciseFindings exercise={exercise({ status: 'Réalisé' })} onChanged={onChanged} />)
  const items = await screen.findAllByRole('listitem')
  expect(items[0].textContent).toContain('Accepté Liste refaite.')
  expect(within(items[1]).getByRole('link', { name: 'AMI-2026-0041' }).getAttribute('href')).toBe('/improvements/41')
  fireEvent.change(screen.getByLabelText('Retour d’expérience *'), { target: { value: 'La cellule est désignée.' } })
  // La clôture se confirme : annulée, rien ne part.
  fireEvent.click(screen.getByRole('button', { name: 'Clore l’exercice' }))
  fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Annuler' }))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
  expect(ex.close).not.toHaveBeenCalled()
  fireEvent.click(screen.getByRole('button', { name: 'Clore l’exercice' }))
  fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Clore l’exercice' }))
  await waitFor(() => expect(ex.close).toHaveBeenCalledWith(12, 'La cellule est désignée.'))
  await waitFor(() => expect(onChanged).toHaveBeenCalled())
  cleanup()

  wrap(<ExerciseFindings exercise={exercise({ status: 'Clos', feedback: 'La cellule est désignée.' })} onChanged={onChanged} />)
  expect(await screen.findByText('La cellule est désignée.')).toBeTruthy()
  expect(screen.queryByLabelText('Constat')).toBeNull()
  expect(screen.queryByRole('button', { name: 'Retirer la suite' })).toBeNull()
  expect(screen.queryByRole('button', { name: 'Clore l’exercice' })).toBeNull()
})

it('un simple lecteur ajoute un constat s\'il participe, sans décider des suites ni clore', async () => {
  leads = false
  wrap(<ExerciseFindings exercise={exercise({ status: 'Réalisé' })} onChanged={() => {}} />)
  await screen.findAllByRole('listitem')
  expect(screen.getByLabelText('Constat')).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Proposer une amélioration' })).toBeNull()
  expect(screen.queryByRole('button', { name: 'Clore l’exercice' })).toBeNull()
})
