import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { Requalify } from './RequestDetail'

let user = { username: 'demandeur', role: 'User' }
const requalify = vi.fn(() => Promise.resolve({ target: { type: 'change', id: 12, reference: 'CHG-2026-0012' } }))
vi.mock('../../../api', () => ({ getUser: () => user, api: { requests: { requalify: (...a) => requalify(...a) } } }))
// My perimeters and my role on each (PER-06); empty: the AD role is authoritative.
let mine = []
vi.mock('../../../core/usePerimeters', () => ({ default: () => mine }))
afterEach(() => { cleanup(); vi.clearAllMocks(); user = { username: 'demandeur', role: 'User' }; mine = [] })

const page = (r) => render(<MemoryRouter><Requalify request={{ id: 4, createdBy: 'demandeur', status: 'Submitted', perimeterId: 7, ...r }} /></MemoryRouter>)

it('REQ-12: the requester requalifies their request as a change, reason required', async () => {
  page()
  const button = screen.getByRole('button', { name: 'Requalify' })
  expect(button.disabled).toBe(true)
  fireEvent.change(screen.getByLabelText('Requalification reason'), { target: { value: 'Hors catalogue' } })
  fireEvent.click(button)
  await waitFor(() => expect(requalify).toHaveBeenCalledWith(4, { target: 'change', reason: 'Hors catalogue' }))
})

it('REQ-12: neither a third party nor a request in progress', () => {
  user = { username: 'autre', role: 'User' }
  const { container } = page()
  expect(container.textContent).toBe('')
  cleanup()
  user = { username: 'demandeur', role: 'User' }
  expect(page({ status: 'In progress' }).container.textContent).toBe('')
})

it('REQ-12, PER-06: the manager of the perimeter requalifies, even if User in the directory', () => {
  user = { username: 'lova', role: 'User' }
  mine = [{ id: 7, role: 'Manager' }]
  page()
  expect(screen.getByRole('button', { name: 'Requalify' })).toBeTruthy()
})

it('REQ-12, PER-06: a directory Manager, plain User of the perimeter, does not see the block', () => {
  user = { username: 'rado', role: 'Manager' }
  mine = [{ id: 7, role: 'User' }]
  expect(page().container.textContent).toBe('')
})
