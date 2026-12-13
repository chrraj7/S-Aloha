import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

// CAR-19: on a mapping, business continuity and recovery, or exercises and tests requirement,
// "Attach the state of resilience" adds evidence frozen at its date, next to that of discovery.
const req = (id, code, extra = {}) => ({ id, code, isoControls: null, text: `Statement ${code}`, score: null, notApplicable: false,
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
  id: 88, targetType: 'resilience', targetId: 0, reference: 'Resilience du 09/12/2026', hidden: false,
  title: 'State de la résilience du 09/12/2026: 1/1 service(s) cartographié(s), 2 critical component(s) à fiche incomplete',
  content: 'State de la résilience, périmètre “Siège”, on 09/12/2026\nCritical components: 2, of which 0 à fiche de reconstruction complète',
}))
vi.mock('../../../api', () => ({
  api: { assessments: { questionnaire: () => Promise.resolve(questionnaire()), addResilienceEvidence: (...a) => addResilienceEvidence(...a) } },
}))
const { default: Questionnaire } = await import('./Questionnaire')
afterEach(() => { cleanup(); vi.clearAllMocks() })

it('CAR-19: the resilience state is attached only to the targeted requirements', async () => {
  render(<MemoryRouter><Questionnaire assessment={{ id: 9, status: 'In progress', entityCategory: 'Important entity' }} onChanged={() => {}} /></MemoryRouter>)
  fireEvent.click(await screen.findByRole('button', { name: /Identification/ }))
  expect(screen.queryByRole('button', { name: "Attach the state of resilience" })).toBeNull()
  fireEvent.click(await screen.findByRole('button', { name: /Continuité et reprise/ }))
  fireEvent.click(screen.getByRole('button', { name: "Attach the state of resilience" }))
  await screen.findByText(/2 critical component\(s\) à fiche incomplete/)
  expect(addResilienceEvidence).toHaveBeenCalledWith(9, 131)
  expect(screen.getByText(/périmètre “Siège”/).textContent).toContain('Critical components: 2, of which 0 à fiche de reconstruction complète')
})
