import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import CapacityHistory, { trace } from './CapacityHistory'

const week = (weekOf, index, byLevel) => ({ weekOf: weekOf + 'T00:00:00Z', index, weightedLevel: index / 20, services: 2, byLevel, formulaVersion: 1 })
// Trois relevés : le premier, celui d'il y a plus de trois mois, le dernier ; Paie monte de 1 à 3, Archives arrive au deuxième.
const answer = {
  weeks: [week('2026-06-01', 20, [0, 1, 0, 0, 0, 0]), week('2026-08-03', 25, [1, 0, 1, 0, 0, 0]), week('2026-12-14', 50, [0, 1, 0, 1, 0, 0])],
  comparison: { weekOf: '2026-08-03T00:00:00Z', index: 25, gap: 25 },
  target: { index: 60, dueOn: '2027-03-01T00:00:00Z' },
  services: [
    { id: 1, reference: 'SVC-2026-0001', title: 'Paie', criticality: 'Élevée', levels: [1, 2, 3] },
    { id: 3, reference: 'SVC-2026-0003', title: 'Archives', criticality: 'Faible', levels: [null, 0, 1] },
    { id: 4, reference: 'SVC-2026-0004', title: 'Ancien portail', criticality: 'Faible', levels: [2, 2, null] }],
}
const history = vi.fn(() => Promise.resolve(answer))
vi.mock('../../../api', () => ({ api: { continuity: { history: (...a) => history(...a) } } }))
afterEach(() => { cleanup(); history.mockClear() })

const renderFor = (perimeter = '3') => render(<MemoryRouter><CapacityHistory perimeter={perimeter} /></MemoryRouter>)

it('trace les niveaux successifs sans répéter une semaine inchangée', () => {
  expect(trace([1, 1, 2, 2, 3])).toBe('1 → 2 → 3')
  expect(trace([null, 0, 0])).toBe('0')
  expect(trace([2, 1, 2])).toBe('2 → 1 → 2')
})

it('montre l\'écart avec le relevé d\'il y a trois mois, l\'indice face à l\'objectif et la répartition par niveau', async () => {
  renderFor()
  const section = await screen.findByRole('region', { name: 'Évolution' })
  expect(history).toHaveBeenCalledWith('3')
  expect(section.textContent).toContain('Depuis le relevé du 3 août 2026 : +25 points (25 → 50).')
  expect(section.textContent).toContain('3 relevés, le dernier du 14 décembre 2026.')
  // La courbe dit ses dernières valeurs aux lecteurs d'écran, l'objectif compris.
  expect(within(section).getByRole('img').getAttribute('aria-label')).toBe('Indice de capacité de reconstruction, relevé chaque lundi : Indice 50, Objectif 60')
  // Vue tableau de la courbe : une ligne par semaine, datée de son lundi.
  fireEvent.click(within(section).getByRole('button', { name: 'Voir les données' }))
  expect(within(section).getByRole('columnheader', { name: 'Semaine du' })).toBeTruthy()
  expect(section.textContent).toContain('01/06')

  const marks = within(screen.getByRole('table', { name: 'Répartition des services par niveau, relevé par relevé' })).getAllByRole('row').slice(1)
  expect(marks.map(r => r.querySelector('th').textContent)).toEqual(['Premier relevé (01/06)', 'Il y a trois mois (03/08)', 'Dernier relevé (14/12)'])
  expect([...marks[2].querySelectorAll('td')].map(c => c.textContent)).toEqual(['50', '0', '1', '0', '1', '0', '0'])
})

it('raconte chaque service : ses niveaux relevés, le dernier et la variation', async () => {
  renderFor()
  const rows = within(await screen.findByRole('table', { name: 'Histoire de chaque service' })).getAllByRole('row').slice(1)
  const cells = r => [...r.querySelectorAll('td')].map(c => c.textContent)
  expect(cells(rows[0])).toEqual(['SVC-2026-0001 Paie', 'Élevée', '1 → 2 → 3', '', '3', '+2'])
  expect(rows[0].querySelector('.history-spark').classList.contains('is-up')).toBe(true)
  // Arrivé au deuxième relevé : sa variation part de son premier niveau relevé.
  expect(cells(rows[1])).toEqual(['SVC-2026-0003 Archives', 'Faible', '0 → 1', '', '1', '+1'])
  // Sorti du dernier relevé : dit absent, sans variation.
  expect(cells(rows[2])).toEqual(['SVC-2026-0004 Ancien portail', 'Faible', '2', '', 'absent', '—'])
  expect(rows[0].querySelector('a').getAttribute('href')).toBe('/services/1')
})

it('sans relevé vieux de trois mois, le dit ; sans aucun relevé, dit quand viendra le premier', async () => {
  history.mockImplementationOnce(() => Promise.resolve({ ...answer, weeks: [answer.weeks[2]], comparison: null, target: null,
    services: [{ ...answer.services[0], levels: [3] }] }))
  renderFor()
  const section = await screen.findByRole('region', { name: 'Évolution' })
  expect(await within(section).findByText(/Pas encore de relevé vieux de trois mois/)).toBeTruthy()
  expect(section.textContent).toContain('1 relevé, le dernier du 14 décembre 2026.')
  expect(within(section).getByRole('img').getAttribute('aria-label')).toBe('Indice de capacité de reconstruction, relevé chaque lundi : Indice 50')
  cleanup()

  history.mockImplementationOnce(() => Promise.resolve({ weeks: [], comparison: null, target: null, services: [] }))
  renderFor('')
  expect(await screen.findByText(/Aucun relevé encore\. La capacité de reconstruction est relevée chaque lundi/)).toBeTruthy()
  expect(history).toHaveBeenLastCalledWith('')
  expect(screen.queryByRole('table')).toBeNull()
})

it('dit l\'erreur quand les relevés ne se lisent pas', async () => {
  history.mockImplementationOnce(() => Promise.reject(new Error('Une erreur est survenue (500)')))
  renderFor()
  expect((await screen.findByRole('alert')).textContent).toBe('Une erreur est survenue (500)')
})
