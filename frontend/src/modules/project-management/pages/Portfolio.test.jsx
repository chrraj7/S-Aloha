import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Portfolio from './Portfolio'

const project = (id, method, status, progress, time, cost) => ({
  id, reference: `PRJ-2026-000${id}`, title: `Projet ${id}`, method, status, progress, tolerance: { time, cost } })
const answer = {
  kpis: { projectsProgress: 45, activeProjects: 3 },
  projects: [
    project(1, 'Scrum', 'En cours', 40, 'Dans la cible', 'Dans la cible'),
    project(2, 'Kanban', 'Suspendu', null, 'À surveiller', 'Sans objet'),
    project(3, 'Scrum', 'En cours', 50, 'Hors tolérance', 'Dans la cible'),
  ],
  riskMatrix: [
    { probability: 4, impact: 4, count: 2, risks: [{ title: 'Retard du fournisseur', project: 'PRJ-2026-0003' }] },
    { probability: 2, impact: 3, count: 1, risks: [{ title: 'Congés', project: 'PRJ-2026-0001' }] },
  ],
}
const dashboard = vi.fn(() => Promise.resolve(answer))
let perimeters = []
vi.mock('../../../api', () => ({ api: { reports: { dashboard: (...a) => dashboard(...a) } } }))
vi.mock('../../../core/usePerimeters', () => ({ default: () => perimeters }))

afterEach(() => { cleanup(); dashboard.mockClear(); perimeters = [] })

const renderAt = (url = '/projects/portfolio') => render(<MemoryRouter initialEntries={[url]}><Portfolio /></MemoryRouter>)
const tile = (label) => screen.getByText(label).closest('.kpi')

it('résume le portefeuille : projets, avancement, hors tolérance, risques critiques (PRJ-35)', async () => {
  renderAt()
  expect(await screen.findByText('Projets en cours ou suspendus')).toBeTruthy()
  expect(dashboard).toHaveBeenCalledWith('changes-projects', {})
  expect(within(tile('Projets en cours ou suspendus')).getByText('3')).toBeTruthy()
  expect(within(tile('Projets en cours ou suspendus')).getByText('1 suspendu(s)')).toBeTruthy()
  expect(within(tile('Avancement moyen')).getByText('45')).toBeTruthy()
  expect(within(tile('Projets hors tolérance')).getByText('1')).toBeTruthy()
  expect(within(tile('Projets hors tolérance')).getByText('Délai : 1 · coût : 0')).toBeTruthy()
  expect(within(tile('Risques ouverts')).getByText('3')).toBeTruthy()
  expect(within(tile('Risques ouverts')).getByText('2 critiques')).toBeTruthy()
})

it('classe les projets hors tolérance d\'abord, puis à surveiller, et compte par méthode', async () => {
  renderAt()
  const rows = (await screen.findAllByRole('row')).filter(r => r.querySelector('td a'))
  expect(rows.map(r => r.querySelector('a').textContent)).toEqual(['PRJ-2026-0003', 'PRJ-2026-0002', 'PRJ-2026-0001'])
  expect(rows[1].textContent).toContain('Suspendu')
  expect(rows[0].querySelector('a').getAttribute('href')).toBe('/projects/3')
  const methods = screen.getByText('Projets par méthode').closest('figure')
  expect([...methods.querySelectorAll('.bar-row')].map(r => r.textContent)).toEqual(['Kanban1', 'Scrum2'])
})

it('ne propose le périmètre que si l\'on en a plusieurs, et le passe à l\'API', async () => {
  renderAt()
  await screen.findByText('Projets par méthode')
  expect(screen.queryByLabelText('Périmètre')).toBeNull()
  cleanup()
  perimeters = [{ id: 1, name: 'Siège' }, { id: 2, name: 'Agences' }]
  renderAt('/projects/portfolio?perimeter=2')
  await screen.findByText('Projets par méthode')
  expect(screen.getByLabelText('Périmètre').value).toBe('2')
  expect(dashboard).toHaveBeenLastCalledWith('changes-projects', { perimeter: '2' })
})

it('dit quand aucun projet n\'est en cours', async () => {
  dashboard.mockImplementationOnce(() => Promise.resolve({ kpis: { projectsProgress: null, activeProjects: 0 }, projects: [], riskMatrix: [] }))
  renderAt()
  expect(await screen.findByText('Aucun projet en cours')).toBeTruthy()
  expect(screen.getAllByText('Aucun projet en cours.').length).toBe(2)
})
