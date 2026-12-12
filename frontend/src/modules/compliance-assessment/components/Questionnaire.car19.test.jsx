import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

// CAR-19 : sur une exigence de cartographie, de continuité et reprise d'activité ou d'exercices et de tests,
// « Joindre l'état de la résilience » ajoute une preuve figée à sa date, à côté de celle de la découverte.
const req = (id, code, extra = {}) => ({ id, code, isoControls: null, text: `Énoncé ${code}`, score: null, notApplicable: false,
  justification: '', evidence: [], discoveryEvidence: false, resilienceEvidence: false, ...extra })
const questionnaire = () => ({
  referentialVersion: 'ReCyF v2.5',
  objectives: [
    { id: 13, title: 'Continuité et reprise', pillar: 'Resilience', themes: [{ theme: "Continuité et reprise d'activité",
      requirements: [req(131, '13.1-EI/EE', { resilienceEvidence: true })] }] },
    { id: 10, title: 'Identification', pillar: 'Protection', themes: [{ theme: 'Identification', requirements: [req(101, '10.A.1-EI/EE')] }] },
  ],
})
const addResilienceEvidence = vi.fn(() => Promise.resolve({
  id: 88, targetType: 'resilience', targetId: 0, reference: 'Résilience du 09/12/2026', hidden: false,
  title: 'État de la résilience du 09/12/2026 : 1/1 service(s) cartographié(s), 2 composant(s) critique(s) à fiche incomplète',
  content: 'État de la résilience, périmètre « Siège », le 09/12/2026\nComposants critiques : 2, dont 0 à fiche de reconstruction complète',
}))
vi.mock('../../../api', () => ({
  api: { assessments: { questionnaire: () => Promise.resolve(questionnaire()), addResilienceEvidence: (...a) => addResilienceEvidence(...a) } },
}))
const { default: Questionnaire } = await import('./Questionnaire')
afterEach(() => { cleanup(); vi.clearAllMocks() })

it('CAR-19 : l’état de la résilience se joint aux seules exigences visées', async () => {
  render(<MemoryRouter><Questionnaire assessment={{ id: 9, status: 'In progress', entityCategory: 'Important entity' }} onChanged={() => {}} /></MemoryRouter>)
  fireEvent.click(await screen.findByRole('button', { name: /Identification/ }))
  expect(screen.queryByRole('button', { name: "Joindre l'état de la résilience" })).toBeNull()
  fireEvent.click(await screen.findByRole('button', { name: /Continuité et reprise/ }))
  fireEvent.click(screen.getByRole('button', { name: "Joindre l'état de la résilience" }))
  await screen.findByText(/2 composant\(s\) critique\(s\) à fiche incomplète/)
  expect(addResilienceEvidence).toHaveBeenCalledWith(9, 131)
  expect(screen.getByText(/périmètre « Siège »/).textContent).toContain('Composants critiques : 2, dont 0 à fiche de reconstruction complète')
})
