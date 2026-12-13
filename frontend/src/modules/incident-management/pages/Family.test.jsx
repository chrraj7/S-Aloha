import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { Family } from './IncidentDetail'

let family = { parent: null, children: [] }
const setParent = vi.fn(() => Promise.resolve({}))
vi.mock('../../../api', () => ({
  getUser: () => ({ role: 'User' }),
  api: { incidents: { family: () => Promise.resolve(family), setParent: (...a) => setParent(...a) } }
}))
afterEach(() => { cleanup(); vi.clearAllMocks(); family = { parent: null, children: [] } })

const page = (i = { id: 5, status: 'New' }, reload = () => {}) =>
  render(<MemoryRouter><Family incident={i} reload={reload} /></MemoryRouter>)

it('INC-16: attaches an incident to its parent by the reference', async () => {
  const reload = vi.fn()
  page(undefined, reload)
  const field = await screen.findByLabelText('Reference of the parent incident')
  // The label is written on screen (no longer only read), and the example does not look like an entered value.
  expect(field.closest('label').textContent).toBe('Reference of the parent incident')
  expect(field.getAttribute('placeholder')).toBe('E.g.: INC-2026-0042')
  fireEvent.change(field, { target: { value: ' INC-2026-0042 ' } })
  fireEvent.click(screen.getByText('Attach to this parent incident'))
  await waitFor(() => expect(reload).toHaveBeenCalled())
  expect(setParent).toHaveBeenCalledWith(5, 'INC-2026-0042')
})

it('INC-16: a parent lists its children; a child is detached', async () => {
  family = { parent: null, children: [{ id: 6, reference: 'INC-2026-0006', title: 'Messagerie', status: 'In progress', priority: 'P3' }] }
  page()
  expect(await screen.findByText('INC-2026-0006')).toBeTruthy()
  expect(screen.queryByLabelText('Reference of the parent incident')).toBeNull()
  cleanup()
  family = { parent: { id: 4, reference: 'INC-2026-0004', title: 'Coupure réseau', status: 'In progress', priority: 'P2' }, children: [] }
  page()
  fireEvent.click(await screen.findByText('Detach'))
  await waitFor(() => expect(setParent).toHaveBeenCalledWith(5, ''))
})
