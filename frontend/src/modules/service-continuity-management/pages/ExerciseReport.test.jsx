import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

const exercise = (extra = {}) => ({
  id: 12, reference: 'EXE-2026-0003', title: 'Reprise de la messagerie', status: 'Clos', type: 'Reprise', format: 'Simulation', scenarioKind: 'Perte d\'un site',
  plannedOn: '2026-12-10T00:00:00Z', performedOn: '2026-12-12T00:00:00Z', durationHours: 6, result: 'Partiellement atteint',
  scenario: 'Le site principal est perdu.', objectives: 'Tenir le RTO.', feedback: 'La VM est à refaire.', ownerId: 'lova.rabe', ownerDisplayName: 'Lova Rabe',
  services: [
    { id: 3, reference: 'SVC-2026-0003', title: 'Messagerie', criticality: 'Élevée', rtoHours: 4, recoveryHours: 5.5, dataLossHours: 0.5 },
    { id: 4, reference: 'SVC-2026-0004', title: 'Paie', criticality: 'Moyenne', rtoHours: 8, recoveryHours: 3, dataLossHours: 0 }],
  participants: [{ principalType: 'User', principalId: 'fara.rasoa', principalDisplayName: 'Fara Rasoa', present: true },
    { principalType: 'Group', principalId: 'Astreinte', principalDisplayName: 'Astreinte', present: false }], ...extra })
const plan = { steps: [
  { id: 1, title: 'CI d\'un autre périmètre', wave: 1, plannedHours: null, assigneeDisplayName: null, status: 'Faite', exclusionReason: null, testRecorded: false },
  { id: 2, title: 'CI-2026-0007 vm-mail', wave: 2, plannedHours: 2, assigneeDisplayName: 'Fara Rasoa', status: 'En échec', exclusionReason: null, testRecorded: true }] }
const findings = [
  { id: 1, text: 'Numéros d\'astreinte périmés.', severity: 'Mineur', followUp: 'Accepté', acceptanceReason: 'Liste refaite.', createdBy: 'fara.rasoa', createdByDisplayName: 'Fara Rasoa' },
  { id: 2, text: 'La VM ne redémarre pas.', severity: 'Majeur', followUp: 'Amélioration', linkedReference: 'AMI-2026-0041', createdBy: 'lova.rabe', createdByDisplayName: '' }]
const ex = { get: vi.fn(() => Promise.resolve(exercise())), plan: vi.fn(() => Promise.resolve(plan)), findings: vi.fn(() => Promise.resolve(findings)) }
vi.mock('../../../api', () => ({ api: { exercises: new Proxy({}, { get: (_, k) => (...a) => ex[k](...a) }) }, getUser: () => ({ role: 'User' }) }))

import ExerciseReport, { gapToRto } from './ExerciseReport'

afterEach(() => { cleanup(); Object.values(ex).forEach(f => f.mockClear()) })
const renderAt = () => render(<MemoryRouter initialEntries={['/continuity/exercises/12/report']}><Routes><Route path="/continuity/exercises/:id/report" element={<ExerciseReport />} /></Routes></MemoryRouter>)
const rows = name => within(screen.getByRole('table', { name })).getAllByRole('row').slice(1).map(r => [...r.children].map(c => c.textContent))

it('l\'écart d\'un temps de reprise à son RTO cible se dit en mots', () => {
  expect(gapToRto({ recoveryHours: 5.5, rtoHours: 4 })).toBe('RTO cible dépassé de 1,5 h')
  expect(gapToRto({ recoveryHours: 4, rtoHours: 4 })).toBe('Dans le RTO cible')
  expect(gapToRto({ recoveryHours: null, rtoHours: 4 })).toBeNull()
})

it('SCM-11 : le rapport réunit le déroulé, les mesures, les constats et le retour d\'expérience', async () => {
  const print = vi.spyOn(window, 'print').mockImplementation(() => {})
  renderAt()
  const report = await screen.findByRole('article', { name: 'Rapport d’exercice' })
  expect(ex.get).toHaveBeenCalledWith('12')
  expect(report.textContent).toContain('Rapport d’exercice : Reprise de la messagerie')
  expect(report.textContent).toContain('EXE-2026-0003 · Reprise, Simulation · Perte d\'un site · statut : Clos')
  expect(report.textContent).toContain('Le site principal est perdu.')
  expect(report.textContent).toContain('La VM est à refaire.')
  expect(rows('Participants')).toEqual([['Fara Rasoa', 'Présent'], ['Astreinte', 'Absent']])
  expect(rows('Services visés')).toEqual([
    ['SVC-2026-0003 Messagerie', 'Élevée', '4 h', '5,5 h', '0,5 h', 'RTO cible dépassé de 1,5 h'],
    ['SVC-2026-0004 Paie', 'Moyenne', '8 h', '3 h', '0 h', 'Dans le RTO cible']])
  expect(rows('Plan d’exécution')).toEqual([
    ['1', 'CI d\'un autre périmètre', '—', '—', 'Faite — test de restauration non enregistré'],
    ['2', 'CI-2026-0007 vm-mail', '2 h', 'Fara Rasoa', 'En échec']])
  expect(rows('Constats et suites')).toEqual([
    ['Numéros d\'astreinte périmés.', 'Mineur', 'Accepté : Liste refaite.', 'Fara Rasoa'],
    ['La VM ne redémarre pas.', 'Majeur', 'Amélioration AMI-2026-0041', 'lova.rabe']])
  expect(screen.queryByText(/ce rapport est provisoire/)).toBeNull()
  fireEvent.click(screen.getByRole('button', { name: 'Imprimer' }))
  expect(print).toHaveBeenCalled()
  print.mockRestore()
})

it('SCM-11 : un exercice sans mesure n\'a pas de plan ; pas encore réalisé, le rapport se dit provisoire', async () => {
  ex.get.mockImplementationOnce(() => Promise.resolve(exercise({ status: 'Préparé', type: 'Crise', format: 'Sur table', services: [], performedOn: null, durationHours: null, result: null, feedback: null })))
  ex.findings.mockImplementationOnce(() => Promise.resolve([]))
  renderAt()
  expect(await screen.findByText(/ce rapport est provisoire/)).toBeTruthy()
  expect(ex.plan).not.toHaveBeenCalled()
  expect(screen.queryByRole('table', { name: 'Plan d’exécution' })).toBeNull()
  expect(screen.queryByRole('table', { name: 'Services visés' })).toBeNull()
  expect(screen.getByText('Aucun constat.')).toBeTruthy()
})

it('dit l\'erreur quand l\'exercice ne se lit pas', async () => {
  ex.get.mockImplementationOnce(() => Promise.reject(new Error('Introuvable')))
  renderAt()
  expect((await screen.findByRole('alert')).textContent).toBe('Introuvable')
})
