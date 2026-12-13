import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Questionnaire from './Questionnaire'
import Synthesis from './Synthesis'
import Comparison from './Comparison'

const answer = vi.fn((id, rid, dto) => Promise.resolve({
  requirementId: rid, ...dto, updatedBy: 'Tiana', updatedAt: '2026-10-08T10:00:00Z', assessmentStatus: 'In progress'
}))
const addEvidence = vi.fn(() => Promise.resolve({ id: 1, targetType: 'change', targetId: 7, reference: 'CHG-2026-0007', title: 'Inventory' }))
const compare = vi.fn(() => Promise.resolve({
  current: { id: 5, reference: 'EVA-2026-0005', referentialVersion: 'ReCyF v2.5' },
  other: { id: 3, reference: 'EVA-2025-0003', referentialVersion: 'ReCyF v2.5' },
  global: { current: 66.7, other: 33.3, delta: 33.4 },
  pillars: [{ pillar: 'Governance', score: { current: 66.7, other: 33.3, delta: 33.4 } }],
  objectives: [{ id: 1, title: 'Recensement', score: { current: 66.7, other: 33.3, delta: 33.4 }, themes: [] }],
  requirements: [{ code: '1.1-EI/EE', objectiveId: 1, theme: 'Recensement des SI', current: '3', other: '1', delta: 2 }] }))
const createImprovement = vi.fn(() => Promise.resolve({ id: 9, reference: 'AMI-2026-0009' }))

vi.mock('../../../api', () => ({
  api: { assessments: {
    questionnaire: () => Promise.resolve({ referentialVersion: 'ReCyF v2.5', objectives: [{
      id: 1, title: 'Recensement des systèmes d\'information', pillar: 'Governance',
      themes: [{ theme: 'Recensement des SI', requirements: [
        { id: 11, code: '1.1-EI/EE', isoControls: '27002:2022-5.9', text: null, score: null, notApplicable: false, justification: '',
          evidence: [{ id: 2, targetType: '', targetId: 0, reference: '', title: 'Record in another perimeter', hidden: true }] },
      ] }] }] }),
    answer: (...a) => answer(...a),
    score: () => Promise.resolve({
      percent: 33.3, maturity: { level: 2, name: 'Managed' }, applicable: 76, answered: 1, notApplicable: 0,
      pillars: [{ pillar: 'Governance', percent: 33.3 }, { pillar: 'Defence', percent: null }],
      objectives: [{ id: 1, title: 'Recensement', pillar: 'Governance', percent: 33.3, applicable: 3, answered: 1 }],
      gaps: [{ requirementId: 11, code: '1.1-EI/EE', theme: 'Recensement des SI', objectiveId: 1, score: 1, gap: 2 },
        { requirementId: 12, code: '1.2-EI/EE', theme: 'Service mapping', objectiveId: 1, score: 2, gap: 1,
          action: { id: 0, reference: '', status: '', hidden: true } }] }),
    createImprovement: (...a) => createImprovement(...a),
    addEvidence: (...a) => addEvidence(...a),
    removeEvidence: () => Promise.resolve(null),
    list: () => Promise.resolve([
      { id: 5, reference: 'EVA-2026-0005', perimeterId: 1, status: 'In progress', createdAt: '2026-10-08T10:00:00Z' },
      { id: 3, reference: 'EVA-2025-0003', title: 'SI 2025', perimeterId: 1, status: 'Validated', validatedAt: '2025-10-01T10:00:00Z', createdAt: '2025-09-01T10:00:00Z' },
      { id: 4, reference: 'EVA-2026-0004', title: 'Usine', perimeterId: 2, status: 'Validated', validatedAt: '2026-01-01T10:00:00Z', createdAt: '2026-01-01T10:00:00Z' }]),
    compare: (...a) => compare(...a),
    export: () => Promise.resolve({ reference: 'EVA-2026-0005', title: 'SI', entityCategory: 'Important entity',
      referentialVersion: 'ReCyF v2.5', status: 'In progress', rows: [
        { code: '1.1-EI/EE', objectiveId: 1, objectiveTitle: 'Recensement', pillar: 'Governance', theme: 'Recensement des SI',
          score: 1, notApplicable: false, justification: 'Partiel; to complete', gap: 2, action: 'AMI-2026-0009', actionStatus: 'Proposed' }] }),
  } }
}))

afterEach(() => { cleanup(); answer.mockClear() })

const assessment = (status = 'In progress') => ({ id: 5, status, entityCategory: 'Important entity' })

describe('Questionnaire NIS 2', () => {
  it('saves a score, then "not applicable"', async () => {
    render(<Questionnaire assessment={assessment()} onChanged={() => {}} />)
    fireEvent.click(await screen.findByText(/Recensement des systèmes/))
    const select = screen.getByLabelText('Answer 1.1-EI/EE')
    // Without imported text, the user knows where to get it.
    expect(screen.getByText(/Requirement text not imported/)).toBeTruthy()

    fireEvent.change(select, { target: { value: '2' } })
    await waitFor(() => expect(answer).toHaveBeenLastCalledWith(5, 11, { score: 2, notApplicable: false, justification: '' }))
    fireEvent.change(select, { target: { value: 'na' } })
    await waitFor(() => expect(answer).toHaveBeenLastCalledWith(5, 11, { score: null, notApplicable: true, justification: '' }))
  })

  it('is read-only once the assessment is validated', async () => {
    render(<Questionnaire assessment={assessment('Validated')} onChanged={() => {}} />)
    fireEvent.click(await screen.findByText(/Recensement des systèmes/))
    expect(screen.getByLabelText('Answer 1.1-EI/EE').disabled).toBe(true)
    expect(screen.getByText(/read-only/)).toBeTruthy()
  })
})

describe('NIS 2 summary', () => {
  it('shows score and maturity, and turns a gap into an improvement action', async () => {
    render(<MemoryRouter><Synthesis assessment={assessment()} onChanged={() => {}} /></MemoryRouter>)
    expect(await screen.findByText('2/5')).toBeTruthy()
    fireEvent.click(screen.getByText('Create an improvement action'))
    await waitFor(() => expect(createImprovement).toHaveBeenCalledWith(5, '1.1-EI/EE'))
    expect((await screen.findByText('AMI-2026-0009 →')).getAttribute('href')).toBe('/improvements/9')
  })
})

describe('NIS 2 summary — action from another perimeter', () => {
  it('PER-08: the gap handled elsewhere is flagged, without a link or a creation button', async () => {
    render(<MemoryRouter><Synthesis assessment={assessment()} onChanged={() => {}} /></MemoryRouter>)
    const row = (await screen.findByText('1.2-EI/EE')).closest('tr')
    expect(row.textContent).toContain('Action in another perimeter')
    expect(row.querySelector('a')).toBeNull()
    expect(row.querySelector('button')).toBeNull()
    expect(screen.getAllByText('Create an improvement action')).toHaveLength(1)
  })
})

describe('NIS 2 summary — treatment plan and export', () => {
  it('NIS-17: the export produces one row per requirement, linked action included', async () => {
    const { exportAssessment } = await import('./Synthesis')
    let csv = ''
    const OriginalBlob = global.Blob
    global.Blob = class { constructor(parts) { csv = parts.join('') } }
    URL.createObjectURL = () => 'blob:x'; URL.revokeObjectURL = () => {}
    try { await exportAssessment(5) } finally { global.Blob = OriginalBlob }
    expect(csv).toContain('Requirement;Objective;Pillar')
    expect(csv).toContain('1.1-EI/EE;1. Recensement;Governance;Recensement des SI;1;;"Partiel; to complete";2;AMI-2026-0009;Proposed')
  })
})

describe('NIS-08 and NIS-09', () => {
  it('NIS-08: adds evidence by its reference', async () => {
    render(<MemoryRouter><Questionnaire assessment={assessment()} onChanged={() => {}} /></MemoryRouter>)
    fireEvent.click(await screen.findByText(/Recensement des systèmes/))
    fireEvent.change(screen.getByLabelText('Evidence 1.1-EI/EE'), { target: { value: 'chg-2026-0007' } })
    fireEvent.click(screen.getByText('Add'))
    expect(await screen.findByText('CHG-2026-0007')).toBeTruthy()
    expect(addEvidence).toHaveBeenCalledWith(5, 11, 'chg-2026-0007')
  })

  it('PER-08: evidence from another perimeter is flagged, without a link or a button to remove it', async () => {
    render(<MemoryRouter><Questionnaire assessment={assessment()} onChanged={() => {}} /></MemoryRouter>)
    fireEvent.click(await screen.findByText(/Recensement des systèmes/))
    const chip = screen.getByText('Record in another perimeter')
    expect(chip.querySelector('a')).toBeNull()
    expect(chip.querySelector('button')).toBeNull()
    expect(screen.queryByLabelText(/Remove the evidence/)).toBeNull()
  })

  it('NIS-09: compares by default with the latest validated one of the same perimeter', async () => {
    render(<MemoryRouter><Comparison assessment={{ id: 5, perimeterId: 1 }} /></MemoryRouter>)
    expect(await screen.findByText('Requirements whose answer has changed (1)')).toBeTruthy()
    expect(compare).toHaveBeenCalledWith(5, '3')
    expect(screen.queryByText(/EVA-2026-0004/)).toBeNull()
    expect(screen.getAllByText('+2').length).toBe(1)
  })
})

it('F15, finding 62: a pillar without an answer says "Not assessed yet", without a bar stub or a value', async () => {
  render(<MemoryRouter><Synthesis assessment={assessment()} onChanged={() => {}} /></MemoryRouter>)
  const row = (await screen.findByTitle('Defence')).closest('.bar-row')
  expect(row.textContent).toContain('Not assessed yet')
  expect(row.querySelector('.bar')).toBeNull()
  expect(screen.getByTitle('Governance').closest('.bar-row').querySelector('.bar')).toBeTruthy()
})


// Design audit, A45: the comparison first shows only what has moved; an objective expands its themes.
it('A45: "Gaps only" by default hides the scores that did not change, an objective expands', async () => {
  const same = { current: 50, other: 50, delta: 0 }
  const up = { current: 66.7, other: 33.3, delta: 33.4 }
  compare.mockImplementationOnce(() => Promise.resolve({
    current: { id: 5, reference: 'EVA-2026-0005', referentialVersion: 'ReCyF v2.5' },
    other: { id: 3, reference: 'EVA-2025-0003', referentialVersion: 'ReCyF v2.5' },
    global: up,
    pillars: [{ pillar: 'Governance', score: up }, { pillar: 'Defence', score: { current: null, other: null, delta: null } }],
    objectives: [
      { id: 1, title: 'Recensement', score: up, themes: [{ theme: 'Inventory', score: up }, { theme: 'Service mapping', score: same }] },
      { id: 2, title: 'Protection', score: same, themes: [] },
    ],
    requirements: [] }))
  render(<MemoryRouter><Comparison assessment={{ id: 5, perimeterId: 1 }} /></MemoryRouter>)
  const table = await screen.findByRole('table', { name: 'Scores of both assessments and their trend' })
  // The first column has a name.
  expect(within(table).getByRole('columnheader', { name: 'Score' })).toBeTruthy()
  expect(screen.getByLabelText('Gaps only').checked).toBe(true)
  expect(within(table).getByText('Pillar Governance')).toBeTruthy()
  expect(within(table).queryByText('Pillar Defence')).toBeNull()
  expect(within(table).queryByText('2. Protection')).toBeNull()
  expect(screen.getByText(/2 scores without change hiddens\./)).toBeTruthy()
  // The themes are collapsed; expanded, only those that have moved appear.
  expect(within(table).queryByText('Inventory')).toBeNull()
  const toggle = within(table).getByRole('button', { name: /1\. Recensement/ })
  expect(toggle.getAttribute('aria-expanded')).toBe('false')
  fireEvent.click(toggle)
  expect(toggle.getAttribute('aria-expanded')).toBe('true')
  expect(within(table).getByText('Inventory')).toBeTruthy()
  expect(within(table).queryByText('Service mapping')).toBeNull()
  // "Show all" gives back the rows without change.
  fireEvent.click(screen.getByRole('button', { name: 'Show all' }))
  expect(within(table).getByText('Pillar Defence')).toBeTruthy()
  expect(within(table).getByText('2. Protection')).toBeTruthy()
  expect(within(table).getByText('Service mapping')).toBeTruthy()
})

it('A46: the summary places the pillars above the objectives, each in its card', async () => {
  render(<MemoryRouter><Synthesis assessment={assessment()} onChanged={() => {}} /></MemoryRouter>)
  const pillars = (await screen.findByRole('heading', { name: 'By pillar' })).closest('.card')
  const objectives = screen.getByRole('heading', { name: 'By security objective' }).closest('.card')
  expect(pillars.parentElement.classList.contains('row2')).toBe(false)
  expect(pillars.compareDocumentPosition(objectives) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
  expect(objectives.querySelector('.bars-2')).toBeTruthy()
})
