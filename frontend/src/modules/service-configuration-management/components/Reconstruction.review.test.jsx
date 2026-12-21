import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Reconstruction from './Reconstruction'

const sheet = (extra = {}) => ({
  id: 9, reference: 'CI-2026-0009', rebuildHours: 2, recoverySite: null, procedureArticleId: null, procedure: null, automation: null, automationTool: null,
  confidence: null, lastSuccessfulTest: null, complete: false, missing: ['procédure'], tests: [], canEdit: true, canRecordTest: true,
  durationsToReview: [{ stepId: 41, exerciseId: 12, exerciseReference: 'EXE-2026-0012', measuredHours: 3.5, plannedHours: 2 }], ...extra })
let current = sheet()
const reviewDuration = vi.fn((id, stepId, retain) => { current = sheet({ durationsToReview: [], rebuildHours: retain ? 3.5 : 2 }); return Promise.resolve({}) })
vi.mock('../../../api', () => ({
  api: { configurationItems: { reconstruction: () => Promise.resolve(current) }, exercises: { reviewDuration: (...a) => reviewDuration(...a) } },
}))
afterEach(() => { cleanup(); reviewDuration.mockClear(); current = sheet() })
const show = () => render(<MemoryRouter><Reconstruction ci={{ id: 9 }} /></MemoryRouter>)

it('SCM-17 : une durée mesurée en exercice, loin de la durée prévue, s\'affiche à revoir et se retient d\'un geste', async () => {
  show()
  const notice = (await screen.findByText(/3,5 h mesurées, à revoir/)).closest('.notice')
  expect(notice.textContent).toContain('a reconstruit ce CI en 3,5 h, pour 2 h prévues.')
  expect(screen.getByRole('link', { name: 'EXE-2026-0012' }).getAttribute('href')).toBe('/continuity/exercises/12')
  fireEvent.click(screen.getByRole('button', { name: 'Retenir cette durée' }))
  await waitFor(() => expect(reviewDuration).toHaveBeenCalledWith(12, 41, true))
  expect(await screen.findByText('Durée mesurée retenue.')).toBeTruthy()
  expect(screen.queryByText(/à revoir/)).toBeNull()
})

it('SCM-17 : elle s\'écarte aussi ; qui ne peut pas modifier le CI la lit sans geste', async () => {
  show()
  fireEvent.click(await screen.findByRole('button', { name: 'Écarter' }))
  await waitFor(() => expect(reviewDuration).toHaveBeenCalledWith(12, 41, false))
  expect(await screen.findByText('Durée mesurée écartée.')).toBeTruthy()
  cleanup()
  current = sheet({ canEdit: false })
  show()
  expect(await screen.findByText(/3,5 h mesurées, à revoir/)).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Retenir cette durée' })).toBeNull()
})
