import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Reconstruction from './Reconstruction'

const sheet = {
  id: 9, reference: 'CI-2026-0009', rebuildHours: null, recoverySite: null, procedureArticleId: null, procedure: null,
  automation: null, automationTool: null, confidence: null, lastSuccessfulTest: null, complete: false,
  missing: ['durée de reconstruction', 'procédure', 'test de restauration réussi since moins de 12 mois'], tests: [],
  canEdit: true, canRecordTest: true,
}
const save = vi.fn(() => Promise.resolve({ ...sheet, rebuildHours: 2.5, procedureArticleId: 12,
  procedure: { id: 12, reference: 'KB-2026-0012', title: 'Reconstruire la VM', status: 'Published', hidden: false },
  missing: ['test de restauration réussi since moins de 12 mois'] }))
const addTest = vi.fn(() => Promise.resolve({ ...sheet, tests: [{ id: 1, testedOn: '2026-12-02T00:00:00Z', result: 'Successful', comment: '', recordedByDisplayName: 'Chef', recordedAt: '2026-12-09T10:00:00Z' }] }))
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

it('CAR-15: says what is missing, then saves the sheet with the procedure designated by its reference', async () => {
  show()
  expect(await screen.findByText(/Incomplete sheet: missing durée de reconstruction, procédure/)).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Edit the sheet' }))
  fireEvent.change(screen.getByLabelText('Rebuild duration (hours)'), { target: { value: '2,5' } })
  fireEvent.change(screen.getByLabelText('Procedure (article reference)'), { target: { value: 'kb-2026-0012' } })
  fireEvent.change(screen.getByLabelText('Automation'), { target: { value: 'Partial' } })
  fireEvent.change(screen.getByLabelText('Automation tool'), { target: { value: 'Terraform' } })
  fireEvent.click(screen.getByRole('button', { name: 'Save' }))
  await waitFor(() => expect(save).toHaveBeenCalledWith(9, expect.objectContaining({ rebuildHours: 2.5, procedureArticleId: 12, automation: 'Partial', automationTool: 'Terraform' })))
  expect(await screen.findByRole('link', { name: 'KB-2026-0012 Reconstruire la VM' })).toBeTruthy()
})

it('CAR-17: saves a restoration test', async () => {
  show()
  fireEvent.change(await screen.findByLabelText('Test date'), { target: { value: '2026-12-02' } })
  fireEvent.click(screen.getByRole('button', { name: 'Record the test' }))
  await waitFor(() => expect(addTest).toHaveBeenCalledWith(9, { testedOn: '2026-12-02', result: 'Successful', comment: '' }))
  expect(await screen.findByText('Restoration tests (1)')).toBeTruthy()
})

// Design audit, A43: the sheet reads in the record template, the test is entered under visible labels.
it('A43: reading as a list of fields, entry of a test under visible labels', async () => {
  show()
  const term = await screen.findByText('Rebuild duration')
  expect(term.tagName).toBe('DT')
  expect(term.closest('dl').className).toBe('record-fields')
  for (const name of ['Test date', 'Outcome', 'Comment (optional)']) {
    const input = screen.getByLabelText(name)
    expect(input.hasAttribute('aria-label')).toBe(false)
    expect(screen.getByText(name).tagName).toBe('LABEL')
  }
})
