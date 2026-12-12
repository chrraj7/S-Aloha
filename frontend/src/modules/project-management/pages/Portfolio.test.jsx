import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Portfolio from './Portfolio'

const project = (id, method, status, progress, time, cost) => ({
  id, reference: `PRJ-2026-000${id}`, title: `Project ${id}`, method, status, progress, tolerance: { time, cost } })
const answer = {
  kpis: { projectsProgress: 45, activeProjects: 3 },
  projects: [
    project(1, 'Scrum', 'In progress', 40, 'On target', 'On target'),
    project(2, 'Kanban', 'Suspended', null, 'To watch', 'Not applicable'),
    project(3, 'Scrum', 'In progress', 50, 'Out of tolerance', 'On target'),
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
  expect(await screen.findByText('Projects in progress or suspended')).toBeTruthy()
  expect(dashboard).toHaveBeenCalledWith('changes-projects', {})
  expect(within(tile('Projects in progress or suspended')).getByText('3')).toBeTruthy()
  expect(within(tile('Projects in progress or suspended')).getByText('1 suspended')).toBeTruthy()
  expect(within(tile('Average progress')).getByText('45')).toBeTruthy()
  expect(within(tile('Projects out of tolerance')).getByText('1')).toBeTruthy()
  expect(within(tile('Projects out of tolerance')).getByText('Schedule: 1 · cost: 0')).toBeTruthy()
  expect(within(tile('Open risks')).getByText('3')).toBeTruthy()
  expect(within(tile('Open risks')).getByText('2 critiques')).toBeTruthy()
})

it('classe les projets hors tolérance d\'abord, puis à surveiller, et compte par méthode', async () => {
  renderAt()
  const rows = (await screen.findAllByRole('row')).filter(r => r.querySelector('td a'))
  expect(rows.map(r => r.querySelector('a').textContent)).toEqual(['PRJ-2026-0003', 'PRJ-2026-0002', 'PRJ-2026-0001'])
  expect(rows[1].textContent).toContain('Suspended')
  expect(rows[0].querySelector('a').getAttribute('href')).toBe('/projects/3')
  const methods = screen.getByText('Projects by method').closest('figure')
  expect([...methods.querySelectorAll('.bar-row')].map(r => r.textContent)).toEqual(['Kanban1', 'Scrum2'])
})

it('ne propose le périmètre que si l\'on en a plusieurs, et le passe à l\'API', async () => {
  renderAt()
  await screen.findByText('Projects by method')
  expect(screen.queryByLabelText('Perimeter')).toBeNull()
  cleanup()
  perimeters = [{ id: 1, name: 'Siège' }, { id: 2, name: 'Agences' }]
  renderAt('/projects/portfolio?perimeter=2')
  await screen.findByText('Projects by method')
  expect(screen.getByLabelText('Perimeter').value).toBe('2')
  expect(dashboard).toHaveBeenLastCalledWith('changes-projects', { perimeter: '2' })
})

it('dit quand aucun projet n\'est en cours', async () => {
  dashboard.mockImplementationOnce(() => Promise.resolve({ kpis: { projectsProgress: null, activeProjects: 0 }, projects: [], riskMatrix: [] }))
  renderAt()
  expect(await screen.findByText('No project in progress')).toBeTruthy()
  expect(screen.getAllByText('No project in progress.').length).toBe(2)
})
