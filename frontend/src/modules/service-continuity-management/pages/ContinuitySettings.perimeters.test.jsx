import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'

const defaults = { durationGapPercent: 25, offlineKitDays: 90, feedbackDays: 30, proofCriticality: 'Élevée', fourEyes: false, ownPreparationPerimeters: [7], updatedAt: null, updatedBy: null }
const saveSettings = vi.fn(dto => Promise.resolve({ ...defaults, ...dto }))
vi.mock('../../../api', () => ({
  api: { exercises: { settings: () => Promise.resolve(defaults), saveSettings: (...a) => saveSettings(...a) } }, getUser: () => ({ username: 'u', role: 'Admin' }),
}))
vi.mock('../../../core/usePerimeters', () => ({ default: () => [{ id: 1, name: 'Organisation' }, { id: 7, name: 'Usine' }, { id: 8, name: 'Agence' }] }))
vi.mock('../components/PreparationPointsSettings', () => ({ default: () => null }))

import ContinuitySettings from './ContinuitySettings'

afterEach(cleanup)

it('SCM-41 : l\'Admin désigne les périmètres qui tiennent leur état de préparation ; l\'organisation ne se désigne pas', async () => {
  render(<ContinuitySettings />)
  expect((await screen.findByLabelText('Usine')).checked).toBe(true)
  expect(screen.getByLabelText('Agence').checked).toBe(false)
  expect(screen.queryByLabelText('Organisation')).toBeNull()
  fireEvent.click(screen.getByLabelText('Agence'))
  fireEvent.click(screen.getByLabelText('Usine'))
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer les réglages' }))
  await waitFor(() => expect(saveSettings).toHaveBeenCalledWith(expect.objectContaining({ ownPreparationPerimeters: [8] })))
})
