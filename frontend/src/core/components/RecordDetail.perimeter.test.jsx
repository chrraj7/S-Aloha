import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import RecordDetail from './RecordDetail'

// Lova: User in the AD, Manager of perimeter no. 1 only (PER-06 scenario).
let adRole = 'User'
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'lova', displayName: 'Lova', role: adRole }),
  api: { perimeters: { mine: () => Promise.resolve([{ id: 1, name: 'Siège', role: 'Manager' }, { id: 2, name: 'Agence', role: 'User' }]) } }
}))

const config = perimeterId => ({
  title: 'Incidents', basePath: '/incidents', statuses: [{ value: 'New' }],
  fields: [{ key: 'isMajor', label: 'Severity', type: 'checkbox', checkboxLabel: 'Major incident', managerOnly: true }],
  api: { get: () => Promise.resolve({ id: 7, reference: 'INC-2026-0007', title: 'Test', status: 'New', perimeterId,
    isMajor: false, createdByDisplayName: 'Lova', createdAt: '2026-10-07T08:00:00Z' }) }
})

const show = perimeterId => render(
  <MemoryRouter initialEntries={['/incidents/7']}>
    <Routes><Route path="/incidents/:id" element={<RecordDetail config={config(perimeterId)} />} /></Routes>
  </MemoryRouter>)

afterEach(() => { cleanup(); adRole = 'User' })
// Target record (F15, step 6): the field is read in its block; "Edit" opens the block's form.
const ouvrir = async () => {
  expect(await screen.findByText('Major incident: no')).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Edit: Information' }))
}

// INC-13, PER-06: a field reserved for managers follows the role on the perimeter of
// the record (ADR-0014 D4), like the API, and not the AD role.
it('enables "Major incident" for the Manager of the incident\'s perimeter, User in the AD', async () => {
  show(1)
  await ouvrir()
  const box = await screen.findByRole('checkbox', { name: /Major incident/ })
  await waitFor(() => expect(box.disabled).toBe(false))
})

it('greys out "Major incident" on a perimeter where one is User', async () => {
  show(2)
  await ouvrir()
  const box = await screen.findByRole('checkbox', { name: /Major incident/ })
  await new Promise(r => setTimeout(r, 50))
  expect(box.disabled).toBe(true)
})

it('greys out "Major incident" for an AD Manager who is only User of the perimeter', async () => {
  adRole = 'Manager'
  show(2)
  await ouvrir()
  const box = await screen.findByRole('checkbox', { name: /Major incident/ })
  await waitFor(() => expect(box.disabled).toBe(true))
})
