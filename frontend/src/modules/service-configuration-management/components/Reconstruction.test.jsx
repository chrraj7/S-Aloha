import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Reconstruction from './Reconstruction'

const sheet = {
  id: 9, reference: 'CI-2026-0009', rebuildHours: null, recoverySite: null, procedureArticleId: null, procedure: null,
  automation: null, automationTool: null, confidence: null, lastSuccessfulTest: null, complete: false,
  missing: ['durée de reconstruction', 'procédure', 'test de restauration réussi depuis moins de 12 mois'], tests: [],
  canEdit: true, canRecordTest: true,
}
const save = vi.fn(() => Promise.resolve({ ...sheet, rebuildHours: 2.5, procedureArticleId: 12,
  procedure: { id: 12, reference: 'KB-2026-0012', title: 'Reconstruire la VM', status: 'Publié', hidden: false },
  missing: ['test de restauration réussi depuis moins de 12 mois'] }))
const addTest = vi.fn(() => Promise.resolve({ ...sheet, tests: [{ id: 1, testedOn: '2026-12-02T00:00:00Z', result: 'Réussi', comment: '', recordedByDisplayName: 'Chef', recordedAt: '2026-12-09T10:00:00Z' }] }))
vi.mock('../../../api', () => ({
  api: {
    configurationItems: {
      reconstruction: () => Promise.resolve(sheet),
      saveReconstruction: (...a) => save(...a),
      addRestorationTest: (...a) => addTest(...a),
    },
    knowledge: { list: () => Promise.resolve([{ id: 12, reference: 'KB-2026-0012', title: 'Reconstruire la VM' }]) },
  },
}))
afterEach(() => { cleanup(); vi.clearAllMocks() })
const show = () => render(<MemoryRouter><Reconstruction ci={{ id: 9 }} /></MemoryRouter>)

it('CAR-15 : dit ce qui manque, puis enregistre la fiche avec la procédure désignée par sa référence', async () => {
  show()
  expect(await screen.findByText(/Fiche incomplète : il manque durée de reconstruction, procédure/)).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Modifier la fiche' }))
  fireEvent.change(screen.getByLabelText('Durée de reconstruction (heures)'), { target: { value: '2,5' } })
  fireEvent.change(screen.getByLabelText('Procédure (référence de l’article)'), { target: { value: 'kb-2026-0012' } })
  fireEvent.change(screen.getByLabelText('Automatisation'), { target: { value: 'Partielle' } })
  fireEvent.change(screen.getByLabelText('Outil d’automatisation'), { target: { value: 'Terraform' } })
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
  await waitFor(() => expect(save).toHaveBeenCalledWith(9, expect.objectContaining({ rebuildHours: 2.5, procedureArticleId: 12, automation: 'Partielle', automationTool: 'Terraform' })))
  expect(await screen.findByRole('link', { name: 'KB-2026-0012 Reconstruire la VM' })).toBeTruthy()
})

it('CAR-17 : enregistre un test de restauration', async () => {
  show()
  fireEvent.change(await screen.findByLabelText('Date du test'), { target: { value: '2026-12-02' } })
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer le test' }))
  await waitFor(() => expect(addTest).toHaveBeenCalledWith(9, { testedOn: '2026-12-02', result: 'Réussi', comment: '' }))
  expect(await screen.findByText('Tests de restauration (1)')).toBeTruthy()
})

// Audit de design, A43 : la fiche se lit dans le gabarit des fiches, le test se saisit sous des libellés visibles.
it('A43 : lecture en liste de champs, saisie d’un test sous des libellés visibles', async () => {
  show()
  const term = await screen.findByText('Durée de reconstruction')
  expect(term.tagName).toBe('DT')
  expect(term.closest('dl').className).toBe('record-fields')
  for (const name of ['Date du test', 'Résultat', 'Commentaire (facultatif)']) {
    const input = screen.getByLabelText(name)
    expect(input.hasAttribute('aria-label')).toBe(false)
    expect(screen.getByText(name).tagName).toBe('LABEL')
  }
})

// #1018 : un double-clic n'enregistre le test qu'une fois.
it('un double-clic sur « Enregistrer le test » n’envoie qu’une demande', async () => {
  addTest.mockImplementationOnce(() => new Promise(() => {}))
  show()
  const button = await screen.findByRole('button', { name: 'Enregistrer le test' })
  fireEvent.click(button)
  fireEvent.click(button)
  await waitFor(() => expect(addTest).toHaveBeenCalled())
  expect(addTest).toHaveBeenCalledTimes(1)
})
