import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'

const defaults = { durationGapPercent: 25, offlineKitDays: 90, feedbackDays: 30, proofCriticality: 'Élevée', fourEyes: false, updatedAt: null, updatedBy: null }
const settings = vi.fn(() => Promise.resolve(defaults))
const saveSettings = vi.fn(dto => Promise.resolve({ ...defaults, ...dto, updatedAt: '2026-12-21T10:00:00Z', updatedBy: 'Hery Rakoto' }))
let role = 'Admin'
vi.mock('../../../api', () => ({
  api: { exercises: { settings: (...a) => settings(...a), saveSettings: (...a) => saveSettings(...a) } }, getUser: () => ({ username: 'u', role }),
}))
// Le référentiel des points de préparation a ses propres tests.
vi.mock('../components/PreparationPointsSettings', () => ({ default: () => null }))

import ContinuitySettings from './ContinuitySettings'

afterEach(() => { cleanup(); settings.mockClear(); saveSettings.mockClear() })

it('SCM-27 : l\'Admin lit les réglages à leurs valeurs proposées, dans leurs bornes, et les enregistre', async () => {
  render(<ContinuitySettings />)
  const gap = await screen.findByLabelText('Écart au-delà duquel une durée mesurée est à revoir (%)')
  expect([gap.value, gap.min, gap.max]).toEqual(['25', '5', '100'])
  expect(screen.getByText(/De 7 à 90 ; proposé : 30\./)).toBeTruthy()
  expect(screen.getByLabelText('Criticité à partir de laquelle un service exige une épreuve').value).toBe('Élevée')
  expect(screen.getByLabelText('Reprise d’un service à quatre yeux').checked).toBe(false)

  fireEvent.change(gap, { target: { value: '60' } })
  fireEvent.change(screen.getByLabelText('Criticité à partir de laquelle un service exige une épreuve'), { target: { value: 'Toutes' } })
  fireEvent.click(screen.getByLabelText('Reprise d’un service à quatre yeux'))
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer les réglages' }))
  await waitFor(() => expect(saveSettings).toHaveBeenCalledWith({ durationGapPercent: 60, feedbackDays: 30, offlineKitDays: 90, proofCriticality: 'Toutes', fourEyes: true }))
  expect(await screen.findByText('Réglages enregistrés.')).toBeTruthy()
  expect(screen.getByText(/Réglés par Hery Rakoto le/)).toBeTruthy()
})

it('SCM-27 : le refus de l\'API se lit ; une lecture en échec aussi', async () => {
  saveSettings.mockImplementationOnce(() => Promise.reject(new Error('Délai du retour d\'expérience, en jours : de 7 à 90.')))
  render(<ContinuitySettings />)
  fireEvent.click(await screen.findByRole('button', { name: 'Enregistrer les réglages' }))
  expect((await screen.findByRole('alert')).textContent).toBe('Délai du retour d\'expérience, en jours : de 7 à 90.')
  cleanup()
  settings.mockImplementationOnce(() => Promise.reject(new Error('Accès réservé')))
  render(<ContinuitySettings />)
  expect((await screen.findByRole('alert')).textContent).toBe('Accès réservé')
})

it('SCM-27 : qui n’est pas Admin lit les réglages sans pouvoir les enregistrer', async () => {
  role = 'Manager'
  render(<ContinuitySettings />)
  expect(await screen.findByText('Ces réglages se lisent ici ; seul un administrateur les modifie.')).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Enregistrer les réglages' })).toBeNull()
  role = 'Admin'
})
