import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

// Chantier F15, étape 5h (audit du contenu des pages, constat 61) : le questionnaire aide à finir —
// plusieurs objectifs ouverts, « Sans réponse seulement », « Exigence suivante sans réponse ».
const req = (id, code, extra = {}) => ({ id, code, isoControls: null, text: `Énoncé ${code}`, score: null, notApplicable: false,
  justification: '', evidence: [], ...extra })
const questionnaire = () => ({
  referentialVersion: 'ReCyF v2.5',
  objectives: [
    { id: 1, title: 'Recensement', pillar: 'Governance', themes: [{ theme: 'Recensement des SI', requirements: [
      req(11, '1.1', { score: 2 }), req(12, '1.2')] }] },
    { id: 2, title: 'Protection', pillar: 'Protection', themes: [{ theme: 'Comptes', requirements: [
      req(21, '2.1', { notApplicable: true, justification: 'Not applicable' }), req(22, '2.2')] }] },
  ],
})
const answer = vi.fn((a, r, dto) => Promise.resolve({ requirementId: r, score: dto.score, notApplicable: dto.notApplicable,
  justification: dto.justification, updatedBy: 'Hery', updatedAt: '2026-12-01T10:00:00Z', assessmentStatus: 'In progress' }))
vi.mock('../../../api', () => ({
  api: { assessments: { questionnaire: () => Promise.resolve(questionnaire()), answer: (...a) => answer(...a) } },
}))
const { default: Questionnaire } = await import('./Questionnaire')
beforeEach(() => { Element.prototype.scrollIntoView = vi.fn() })
afterEach(() => { cleanup(); vi.clearAllMocks() })

const assessment = { id: 5, status: 'In progress', entityCategory: 'Essential entity' }
const page = () => render(<MemoryRouter><Questionnaire assessment={assessment} onChanged={() => {}} /></MemoryRouter>)
const toggle = name => screen.getByRole('button', { name: new RegExp(name) })

it('constat 61 : plusieurs objectifs s’ouvrent à la fois ; tout déplier, tout replier ; la progression se lit', async () => {
  page()
  await screen.findByText(/2 réponse\(s\) sur 4 exigences/)
  expect(screen.getByRole('progressbar', { name: '2 réponses sur 4' })).toBeTruthy()
  fireEvent.click(toggle('Recensement'))
  fireEvent.click(toggle('Protection'))
  expect(toggle('Recensement').getAttribute('aria-expanded')).toBe('true')
  expect(toggle('Protection').getAttribute('aria-expanded')).toBe('true')
  fireEvent.click(screen.getByRole('button', { name: 'Tout replier' }))
  expect(screen.queryByLabelText('Réponse 1.1')).toBeNull()
  fireEvent.click(screen.getByRole('button', { name: 'Tout déplier' }))
  expect(screen.getByLabelText('Réponse 1.1')).toBeTruthy()
  expect(screen.getByLabelText('Réponse 2.2')).toBeTruthy()
})

it('constat 61 : « Exigence suivante sans réponse » ouvre son objectif, y place le curseur, puis passe à la suivante', async () => {
  page()
  const next = await screen.findByRole('button', { name: 'Exigence suivante sans réponse (2)' })
  fireEvent.click(next)
  await waitFor(() => expect(document.activeElement).toBe(screen.getByLabelText('Réponse 1.2')))
  expect(toggle('Recensement').getAttribute('aria-expanded')).toBe('true')
  fireEvent.click(next)
  await waitFor(() => expect(document.activeElement).toBe(screen.getByLabelText('Réponse 2.2')))
  // Après la dernière, on reprend au début.
  fireEvent.click(next)
  await waitFor(() => expect(document.activeElement).toBe(screen.getByLabelText('Réponse 1.2')))
  // Répondre décompte ; à zéro, le bouton le dit et se désactive.
  fireEvent.change(screen.getByLabelText('Réponse 1.2'), { target: { value: '1' } })
  await screen.findByRole('button', { name: 'Exigence suivante sans réponse (1)' })
  fireEvent.change(screen.getByLabelText('Réponse 2.2'), { target: { value: 'na' } })
  fireEvent.change(screen.getByLabelText('Justification 2.2'), { target: { value: 'Pas de comptes locaux' } })
  fireEvent.blur(screen.getByLabelText('Justification 2.2'))
  expect((await screen.findByRole('button', { name: 'Toutes les exigences ont une réponse' })).disabled).toBe(true)
})

it('constat 61 : « Sans réponse seulement » ne montre que les exigences à faire, et garde à l’écran celle qu’on vient de répondre', async () => {
  page()
  await screen.findByText(/2 réponse\(s\) sur 4 exigences/)
  fireEvent.click(screen.getByLabelText('Sans réponse seulement'))
  fireEvent.click(screen.getByRole('button', { name: 'Tout déplier' }))
  expect(screen.queryByLabelText('Réponse 1.1')).toBeNull()
  expect(screen.queryByLabelText('Réponse 2.1')).toBeNull()
  expect(screen.getByLabelText('Réponse 1.2')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Réponse 1.2'), { target: { value: '3' } })
  await waitFor(() => expect(answer).toHaveBeenCalledWith(5, 12, expect.objectContaining({ score: 3 })))
  // Répondue, elle reste le temps de sa justification.
  expect(screen.getByLabelText('Réponse 1.2')).toBeTruthy()
  fireEvent.click(screen.getByLabelText('Sans réponse seulement'))
  expect(screen.getByLabelText('Réponse 1.1')).toBeTruthy()
})
