import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

// F15 work, step 5h (page content audit, finding 61): the questionnaire helps to finish —
// several objectives open, "Unanswered only", "Next unanswered requirement".
const req = (id, code, extra = {}) => ({ id, code, isoControls: null, text: `Statement ${code}`, score: null, notApplicable: false,
  justification: '', evidence: [], ...extra })
const questionnaire = () => ({
  referentialVersion: 'ReCyF v2.5',
  objectives: [
    { id: 1, title: 'Recensement', pillar: 'Governance', themes: [{ theme: 'Recensement des SI', requirements: [
      req(11, '1.1', { score: 2 }), req(12, '1.2')] }] },
    { id: 2, title: 'Protection', pillar: 'Protection', themes: [{ theme: 'Accounts', requirements: [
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

it('finding 61: several objectives open at once; expand all, collapse all; the progress can be read', async () => {
  page()
  await screen.findByText(/2 answer\(s\) out of 4 requirements/)
  expect(screen.getByRole('progressbar', { name: '2 answers out of 4' })).toBeTruthy()
  fireEvent.click(toggle('Recensement'))
  fireEvent.click(toggle('Protection'))
  expect(toggle('Recensement').getAttribute('aria-expanded')).toBe('true')
  expect(toggle('Protection').getAttribute('aria-expanded')).toBe('true')
  fireEvent.click(screen.getByRole('button', { name: 'Collapse all' }))
  expect(screen.queryByLabelText('Answer 1.1')).toBeNull()
  fireEvent.click(screen.getByRole('button', { name: 'Expand all' }))
  expect(screen.getByLabelText('Answer 1.1')).toBeTruthy()
  expect(screen.getByLabelText('Answer 2.2')).toBeTruthy()
})

it('finding 61: "Next unanswered requirement" opens its objective, puts the cursor there, then moves to the next one', async () => {
  page()
  const next = await screen.findByRole('button', { name: 'Next unanswered requirement (2)' })
  fireEvent.click(next)
  await waitFor(() => expect(document.activeElement).toBe(screen.getByLabelText('Answer 1.2')))
  expect(toggle('Recensement').getAttribute('aria-expanded')).toBe('true')
  fireEvent.click(next)
  await waitFor(() => expect(document.activeElement).toBe(screen.getByLabelText('Answer 2.2')))
  // After the last one, we start again from the beginning.
  fireEvent.click(next)
  await waitFor(() => expect(document.activeElement).toBe(screen.getByLabelText('Answer 1.2')))
  // Answering counts down; at zero, the button says so and is disabled.
  fireEvent.change(screen.getByLabelText('Answer 1.2'), { target: { value: '1' } })
  await screen.findByRole('button', { name: 'Next unanswered requirement (1)' })
  fireEvent.change(screen.getByLabelText('Answer 2.2'), { target: { value: 'na' } })
  fireEvent.change(screen.getByLabelText('Justification 2.2'), { target: { value: 'Pas de comptes locaux' } })
  fireEvent.blur(screen.getByLabelText('Justification 2.2'))
  expect((await screen.findByRole('button', { name: 'Every requirement has an answer' })).disabled).toBe(true)
})

it('finding 61: "Unanswered only" shows only the requirements to do, and keeps on screen the one just answered', async () => {
  page()
  await screen.findByText(/2 answer\(s\) out of 4 requirements/)
  fireEvent.click(screen.getByLabelText('Unanswered only'))
  fireEvent.click(screen.getByRole('button', { name: 'Expand all' }))
  expect(screen.queryByLabelText('Answer 1.1')).toBeNull()
  expect(screen.queryByLabelText('Answer 2.1')).toBeNull()
  expect(screen.getByLabelText('Answer 1.2')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Answer 1.2'), { target: { value: '3' } })
  await waitFor(() => expect(answer).toHaveBeenCalledWith(5, 12, expect.objectContaining({ score: 3 })))
  // Answered, it stays while it is justified.
  expect(screen.getByLabelText('Answer 1.2')).toBeTruthy()
  fireEvent.click(screen.getByLabelText('Unanswered only'))
  expect(screen.getByLabelText('Answer 1.1')).toBeTruthy()
})
