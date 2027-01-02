import React, { useState } from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { TaskTemplates } from '../../modules/service-request-management/pages/RequestCatalog'
import ExerciseFindings from '../../modules/service-continuity-management/pages/ExerciseFindings'

// #976, partie 2 (frontend.md § Design) : configuration, continuité et demandes — une suppression ou un retrait
// dans une rangée d'actions est en contour rouge (`btn ghost danger`) ; l'action voisine d'ajout ou de décision
// garde le bleu.
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'orga', role: 'User' }),
  api: {
    perimeters: { mine: () => Promise.resolve([]) },
    exercises: { findings: () => Promise.resolve([
      { id: 1, text: 'Sauvegarde lente', severity: 'Mineur', followUp: 'Accepté', acceptanceReason: 'Connu', createdBy: 'orga', createdAt: '2026-12-20T08:00:00Z' },
      { id: 2, text: 'Astreinte injoignable', severity: 'Mineur', followUp: null, createdBy: 'orga', createdAt: '2026-12-20T08:00:00Z' },
    ]) },
  },
}))
afterEach(cleanup)

const danger = el => el.classList.contains('danger')

it('#976 : « Retirer » une tâche du modèle de demande est en contour rouge, « + Ajouter une tâche » reste ordinaire', () => {
  function Harness() {
    const [tasks, setTasks] = useState([{ title: 'Préparer le poste', ownerId: '' }])
    return <TaskTemplates tasks={tasks} onChange={setTasks} />
  }
  render(<Harness />)
  expect(danger(screen.getByRole('button', { name: 'Retirer' }))).toBe(true)
  expect(danger(screen.getByRole('button', { name: '+ Ajouter une tâche' }))).toBe(false)
})

it('#976 : « Retirer la suite » et « Retirer » un constat sont en contour rouge, « Accepter » reste ordinaire', async () => {
  const exercise = { id: 3, status: 'En cours', perimeterId: 1, ownerType: 'User', ownerId: 'orga' }
  render(<MemoryRouter><ExerciseFindings exercise={exercise} config={{}} onChanged={() => {}} /></MemoryRouter>)
  const [accepte, ouvert] = await screen.findAllByRole('listitem')
  expect(danger(within(accepte).getByRole('button', { name: 'Retirer la suite' }))).toBe(true)
  expect(danger(within(ouvert).getByRole('button', { name: 'Retirer' }))).toBe(true)
  expect(danger(within(ouvert).getByRole('button', { name: 'Accepter' }))).toBe(false)
  expect(danger(within(ouvert).getByRole('button', { name: 'Relier un problème ou un changement' }))).toBe(false)
})
