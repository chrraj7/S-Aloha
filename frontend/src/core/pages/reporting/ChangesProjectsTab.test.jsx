import React from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { ProjectsProgress } from './ChangesProjectsTab'

afterEach(cleanup)

const projects = [
  { id: 1, reference: 'PRJ-2026-0001', title: 'Portal', method: 'Scrum', status: 'In progress', progress: 40, tolerance: { time: 'Out of tolerance', cost: 'On target' } },
  { id: 2, reference: 'PRJ-2026-0002', title: 'Workstation', method: 'Kanban', status: 'Suspended', progress: null, tolerance: { time: 'On target', cost: 'Not applicable' } },
]
const heads = () => screen.getAllByRole('columnheader').map(h => h.textContent)
const show = (props) => render(<MemoryRouter><ProjectsProgress projects={projects} {...props} /></MemoryRouter>)

it('reporting : méthode, avancement, puis les deux tolérances ; un projet sans mesure s’écrit « — »', () => {
  show()
  expect(heads()).toEqual(['Project', 'Method', 'Progress', 'Schedule', 'Cost'])
  expect(screen.getAllByRole('columnheader').every(h => h.getAttribute('scope') === 'col')).toBe(true)
  const line = screen.getByText('PRJ-2026-0002').closest('tr')
  expect([...line.children].map(c => c.textContent)).toEqual(['PRJ-2026-0002 Workstation', 'Kanban', '—', 'On target', 'Not applicable'])
  expect(screen.getByText('PRJ-2026-0001').getAttribute('href')).toBe('/projects/1')
})

it('portefeuille : les tolérances suivent le projet, le statut ferme la ligne ; la carte d’un téléphone nomme chaque valeur', () => {
  show({ portfolio: true })
  expect(heads()).toEqual(['Project', 'Schedule', 'Cost', 'Progress', 'Method', 'Status'])
  const line = screen.getByText('PRJ-2026-0001').closest('tr')
  expect(line.closest('table').className).toBe('compact cards')
  expect([...line.children].map(c => c.dataset.cell ?? c.dataset.label)).toEqual(['title', 'Schedule', 'Cost', 'Progress', 'Method', 'Status'])
  expect(line.lastChild.textContent).toBe('In progress')
})

it('sans projet, la phrase remplace le tableau', () => {
  render(<MemoryRouter><ProjectsProgress projects={[]} /></MemoryRouter>)
  expect(screen.getByText('No project in progress.')).toBeTruthy()
  expect(screen.queryByRole('table')).toBeNull()
})
