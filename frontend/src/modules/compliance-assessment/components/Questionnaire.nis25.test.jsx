import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

// NIS-25 : sur une exigence de recensement, de cartographie ou de maintien en condition,
// « Joindre l'état de la découverte » ajoute une preuve figée à sa date ; la joindre de nouveau la remplace.
const req = (id, code, extra = {}) => ({ id, code, isoControls: null, text: `Énoncé ${code}`, score: null, notApplicable: false,
  justification: '', evidence: [], discoveryEvidence: false, ...extra })
const questionnaire = () => ({
  referentialVersion: 'ReCyF v2.5',
  objectives: [
    { id: 5, title: 'Maintien en condition', pillar: 'Defence', themes: [{ theme: 'Maintien en condition opérationnelle et de sécurité',
      requirements: [req(52, '5.B.2-EI/EE', { discoveryEvidence: true })] }] },
    { id: 10, title: 'Identification', pillar: 'Protection', themes: [{ theme: 'Identification', requirements: [req(101, '10.A.1-EI/EE')] }] },
  ],
})
const snapshot = (id, unknown) => ({
  id, targetType: 'discovery', targetId: 0, reference: 'Découverte du 07/12/2026', hidden: false,
  title: `État de la découverte du 07/12/2026 : ${unknown} actif(s) inconnu(s), 1 en fin de support dépassée ou proche`,
  content: `État de la découverte, périmètre « Siège », le 07/12/2026\nActifs inconnus (ni compte dans l'annuaire, ni CI rapproché) : ${unknown}`,
})
let unknown = 2
let current = questionnaire
const addDiscoveryEvidence = vi.fn(() => Promise.resolve(snapshot(77, unknown++)))
vi.mock('../../../api', () => ({
  api: { assessments: { questionnaire: () => Promise.resolve(current()), addDiscoveryEvidence: (...a) => addDiscoveryEvidence(...a) } },
}))
const { default: Questionnaire } = await import('./Questionnaire')
afterEach(() => { cleanup(); vi.clearAllMocks(); unknown = 2; current = questionnaire })

const page = (status = 'In progress') => render(<MemoryRouter>
  <Questionnaire assessment={{ id: 9, status, entityCategory: 'Important entity' }} onChanged={() => {}} /></MemoryRouter>)
const open = async name => fireEvent.click(await screen.findByRole('button', { name: new RegExp(name) }))

it('NIS-25 : l’état de la découverte se joint aux seules exigences visées, et le joindre de nouveau le remplace', async () => {
  page()
  await open('Identification')
  expect(screen.queryByRole('button', { name: "Joindre l'état de la découverte" })).toBeNull()

  await open('Maintien en condition')
  fireEvent.click(screen.getByRole('button', { name: "Joindre l'état de la découverte" }))
  await screen.findByText(/2 actif\(s\) inconnu\(s\)/)
  expect(addDiscoveryEvidence).toHaveBeenCalledWith(9, 52)
  // Le détail figé se lit sous la preuve.
  expect(screen.getByText(/périmètre « Siège »/).textContent).toContain('Actifs inconnus (ni compte dans l\'annuaire, ni CI rapproché) : 2')

  fireEvent.click(screen.getByRole('button', { name: "Joindre l'état de la découverte" }))
  await screen.findByText(/3 actif\(s\) inconnu\(s\)/)
  await waitFor(() => expect(screen.queryByText(/2 actif\(s\) inconnu\(s\)/)).toBeNull())
})

it('NIS-25 : une évaluation validée montre la preuve jointe, sans bouton pour la joindre ni la retirer', async () => {
  const frozen = questionnaire()
  frozen.objectives[0].themes[0].requirements[0].evidence = [snapshot(77, 4)]
  current = () => frozen
  page('Validated')
  await open('Maintien en condition')
  expect(screen.getByText(/4 actif\(s\) inconnu\(s\)/)).toBeTruthy()
  expect(screen.queryByRole('button', { name: "Joindre l'état de la découverte" })).toBeNull()
  expect(screen.queryByRole('button', { name: /Retirer la preuve/ })).toBeNull()
})
