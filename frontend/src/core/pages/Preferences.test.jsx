import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import Preferences from './Preferences'

const save = vi.fn(dto => Promise.resolve({ ...dto, mailEnabled: false }))
vi.mock('../../api', () => ({
  api: { preferences: { mail: () => Promise.resolve({ mode: 'None', address: null, mailEnabled: false }), saveMail: (...a) => save(...a) } }
}))
afterEach(() => { cleanup(); save.mockClear() })

it('SOC-22 : un envoi exige une adresse ; l’avertissement dit si l’administrateur n’a pas activé les courriels', async () => {
  render(<Preferences />)
  expect(await screen.findByText(/not switched on by the administrator yet/)).toBeTruthy()
  fireEvent.click(screen.getByLabelText(/Daily digest/))
  const button = screen.getByText('Save')
  expect(button.disabled).toBe(true)
  fireEvent.change(screen.getByLabelText('Receiving address'), { target: { value: 'moi@corp.local' } })
  fireEvent.click(button)
  await waitFor(() => expect(save).toHaveBeenCalledWith({ mode: 'Daily digest', address: 'moi@corp.local' }))
})
