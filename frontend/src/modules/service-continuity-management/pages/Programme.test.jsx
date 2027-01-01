import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

const answer = {
  year: 2026,
  counts: { total: 3, done: 1, cancelled: 1, late: 1, realizationRate: 50, participationRate: 75 },
  exercises: [
    { id: 1, reference: 'EXE-2026-0001', title: 'Reprise de la messagerie', type: 'Reprise', format: 'Sur table', status: 'Réalisé', plannedOn: '2026-03-10T00:00:00Z', performedOn: '2026-03-12T00:00:00Z', late: false },
    { id: 2, reference: 'EXE-2026-0002', title: 'Crise cyber', type: 'Crise', format: 'Sur table', status: 'Planifié', plannedOn: '2026-06-01T00:00:00Z', performedOn: null, late: true }],
  activations: [],
  services: [
    { id: 3, reference: 'SVC-2026-0003', title: 'Messagerie', criticality: 'Élevée', rtoHours: 4, lastRecoveryOn: '2026-03-12T00:00:00Z', lastRecoveryFormat: 'Sur table', lastRecoveryExerciseId: 1, lastRecoveryReference: 'EXE-2026-0001' },
    { id: 4, reference: 'SVC-2026-0004', title: 'Paie', criticality: 'Moyenne', rtoHours: 8, lastRecoveryOn: null, lastRecoveryFormat: null, lastRecoveryExerciseId: null, lastRecoveryReference: null }],
  perimeters: [{ id: 2, name: 'Siège', lastCrisisOn: null }],
  scenarios: [{ kind: 'Perte d\'un site', lastPlayedOn: '2026-03-12T00:00:00Z', recent: true }, { kind: 'Panne matérielle majeure', lastPlayedOn: '2021-01-05T00:00:00Z', recent: false }, { kind: 'Autre', lastPlayedOn: null, recent: false }],
}
const programme = vi.fn(() => Promise.resolve(answer))
const programmeCsv = vi.fn(() => Promise.resolve())
let perimeters = []
vi.mock('../../../api', () => ({ api: { exercises: { programme: (...a) => programme(...a), programmeCsv: (...a) => programmeCsv(...a) } }, getUser: () => ({ role: 'User' }) }))
vi.mock('../../../core/usePerimeters', () => ({ default: () => perimeters }))
vi.mock('../../../core/fields', async original => ({ ...(await original()), todayIso: () => '2026-12-21' }))

import Programme from './Programme'

afterEach(() => { cleanup(); programme.mockClear(); programmeCsv.mockClear(); perimeters = [] })
const renderAt = (url = '/continuity/programme') => render(<MemoryRouter initialEntries={[url]}><Programme /></MemoryRouter>)
const tile = label => screen.getByText(label).closest('.kpi')
const rows = name => within(screen.getByRole('table', { name })).getAllByRole('row').slice(1)

it('SCM-10 : les exercices de l\'année, le taux de réalisation, les retards et la participation', async () => {
  renderAt()
  expect(await screen.findByText('Exercices prévus')).toBeTruthy()
  expect(programme).toHaveBeenCalledWith(2026, '')
  expect(within(tile('Exercices prévus')).getByText('3')).toBeTruthy()
  expect(within(tile('Exercices prévus')).getByText('1 annulé')).toBeTruthy()
  expect(within(tile('Taux de réalisation')).getByText('50')).toBeTruthy()
  expect(within(tile('En retard')).getByText('Date prévue passée')).toBeTruthy()
  expect(within(tile('Participation')).getByText('75')).toBeTruthy()
  const list = rows('Exercices de 2026')
  expect(list.map(r => r.querySelector('a').textContent)).toEqual(['EXE-2026-0001 Reprise de la messagerie', 'EXE-2026-0002 Crise cyber'])
  expect(list[0].querySelector('a').getAttribute('href')).toBe('/continuity/exercises/1')
  expect(list[1].textContent).toContain('01/06/2026en retard')
  expect(list[0].textContent).toContain('12/03/2026')
})

it('SCM-10 : la dernière Reprise de chaque service, la dernière Crise de chaque périmètre, les natures de scénario jouées', async () => {
  renderAt()
  await screen.findByText('Exercices prévus')
  const services = rows('Dernière Reprise de chaque service')
  expect(services[0].textContent).toContain('12/03/2026, Sur table (EXE-2026-0001)')
  expect(services[1].textContent).toContain('Jamais exercé')
  expect(rows('Dernière Crise de chaque périmètre')[0].textContent).toBe('SiègeJamais exercé')
  expect(rows('Natures de scénario jouées').map(r => r.textContent)).toEqual(['Perte d\'un site12/03/2026', 'Panne matérielle majeure05/01/2021plus de 36 mois', 'AutreJamais jouée'])
})

it('change d\'année et de périmètre dans l\'adresse, et exporte le programme affiché', async () => {
  perimeters = [{ id: 2, name: 'Siège' }, { id: 5, name: 'Agences' }]
  renderAt('/continuity/programme?year=2025&perimeter=5')
  await screen.findByText('Exercices prévus')
  expect(programme).toHaveBeenCalledWith(2025, '5')
  fireEvent.click(screen.getByRole('button', { name: 'Exporter (CSV)' }))
  expect(programmeCsv).toHaveBeenCalledWith(2025, '5')
  fireEvent.click(screen.getByRole('button', { name: 'Année 2024' }))
  await screen.findByText('Exercices prévus')
  expect(programme).toHaveBeenLastCalledWith(2024, '5')
  fireEvent.change(screen.getByLabelText('Périmètre'), { target: { value: '' } })
  await screen.findByText('Exercices prévus')
  expect(programme).toHaveBeenLastCalledWith(2024, '')
})

it('sans exercice ni taux, le dit ; une erreur s\'affiche', async () => {
  programme.mockImplementationOnce(() => Promise.resolve({ ...answer, counts: { total: 0, done: 0, cancelled: 0, late: 0, realizationRate: null, participationRate: null }, exercises: [], services: [] }))
  renderAt()
  expect(await screen.findByText('Aucun exercice prévu en 2026.')).toBeTruthy()
  expect(within(tile('Taux de réalisation')).getByText('—')).toBeTruthy()
  expect(screen.getByText('Aucun service En service avec un RTO cible.')).toBeTruthy()
  cleanup()
  programme.mockImplementationOnce(() => Promise.reject(new Error('Accès réservé')))
  renderAt()
  expect((await screen.findByRole('alert')).textContent).toBe('Accès réservé')
})

it('affiche une erreur lorsque l\'export CSV du programme échoue', async () => {
  programmeCsv.mockImplementationOnce(() => Promise.reject(new Error('Export refusé')))
  renderAt()
  await screen.findByText('Exercices prévus')
  fireEvent.click(screen.getByRole('button', { name: 'Exporter (CSV)' }))
  expect((await screen.findByRole('alert')).textContent).toBe('Export refusé')
})
