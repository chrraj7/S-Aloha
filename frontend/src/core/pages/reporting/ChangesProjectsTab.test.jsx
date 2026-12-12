import React from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { ProjectsProgress } from './ChangesProjectsTab'

afterEach(cleanup)

const projects = [
  { id: 1, reference: 'PRJ-2026-0001', title: 'Portail', method: 'Scrum', status: 'En cours', progress: 40, tolerance: { time: 'Hors tolérance', cost: 'Dans la cible' } },
  { id: 2, reference: 'PRJ-2026-0002', title: 'Poste de travail', method: 'Kanban', status: 'Suspendu', progress: null, tolerance: { time: 'Dans la cible', cost: 'Sans objet' } },
]
const heads = () => screen.getAllByRole('columnheader').map(h => h.textContent)
const show = (props) => render(<MemoryRouter><ProjectsProgress projects={projects} {...props} /></MemoryRouter>)

it('reporting : méthode, avancement, puis les deux tolérances ; un projet sans mesure s’écrit « — »', () => {
  show()
  expect(heads()).toEqual(['Projet', 'Méthode', 'Avancement', 'Délai', 'Coût'])
  expect(screen.getAllByRole('columnheader').every(h => h.getAttribute('scope') === 'col')).toBe(true)
  const line = screen.getByText('PRJ-2026-0002').closest('tr')
  expect([...line.children].map(c => c.textContent)).toEqual(['PRJ-2026-0002 Poste de travail', 'Kanban', '—', 'Dans la cible', 'Sans objet'])
  expect(screen.getByText('PRJ-2026-0001').getAttribute('href')).toBe('/projects/1')
})

it('portefeuille : les tolérances suivent le projet, le statut ferme la ligne ; la carte d’un téléphone nomme chaque valeur', () => {
  show({ portfolio: true })
  expect(heads()).toEqual(['Projet', 'Délai', 'Coût', 'Avancement', 'Méthode', 'Statut'])
  const line = screen.getByText('PRJ-2026-0001').closest('tr')
  expect(line.closest('table').className).toBe('compact cards')
  expect([...line.children].map(c => c.dataset.cell ?? c.dataset.label)).toEqual(['title', 'Délai', 'Coût', 'Avancement', 'Méthode', 'Statut'])
  expect(line.lastChild.textContent).toBe('En cours')
})

it('sans projet, la phrase remplace le tableau', () => {
  render(<MemoryRouter><ProjectsProgress projects={[]} /></MemoryRouter>)
  expect(screen.getByText('Aucun projet en cours.')).toBeTruthy()
  expect(screen.queryByRole('table')).toBeNull()
})
