import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import RecordDetail from './RecordDetail'

vi.mock('../../api', () => ({
  getUser: () => ({ username: 'u', displayName: 'U', role: 'Admin' }),
  api: { links: { list: () => Promise.resolve([]) } }
}))

const remove = vi.fn(() => Promise.resolve(null))
const config = {
  title: 'Changes', basePath: '/changes', linkType: 'change', fields: [],
  statuses: [{ value: 'New' }],
  api: {
    get: () => Promise.resolve({ id: 7, reference: 'CHG-2026-0007', title: 'Test', status: 'New',
      createdByDisplayName: 'U', createdAt: '2026-10-07T08:00:00Z' }),
    transitions: () => Promise.resolve({ New: [] }),
    deletion: () => Promise.resolve({ id: 7, reference: 'CHG-2026-0007', title: 'Test',
      impacts: [{ label: 'liens vers d\'autres enregistrements', count: 2 }, { label: 'décisions du CAB', count: 1 }] }),
    remove: (...a) => remove(...a),
  }
}

afterEach(() => { cleanup(); remove.mockClear() })
// Target record (F15, step 6): the Admin's deletion is in "⋯ More".
const supprimer = async () => {
  fireEvent.click(await screen.findByText('⋯ More'))
  const item = screen.getByRole('button', { name: 'Delete…' })
  expect(item.className).toBe('more-menu-item danger')
  fireEvent.click(item)
}

const open = () => render(
  <MemoryRouter initialEntries={['/changes/7']}>
    <Routes>
      <Route path="/changes/:id" element={<RecordDetail config={config} />} />
      <Route path="/changes" element={<p>Register</p>} />
    </Routes>
  </MemoryRouter>)

// SOC-14: the confirmation recalls the reference and counts what goes with the deletion.
it('deletion asks for confirmation, lists what goes with it and comes back to the register', async () => {
  open()
  await supprimer()
  const dialog = await screen.findByRole('alertdialog')
  expect(dialog.textContent).toContain('CHG-2026-0007')
  expect(dialog.textContent).toContain('2 liens vers d\'autres enregistrements')
  expect(dialog.textContent).toContain('1 décisions du CAB')
  // The focus is set by an effect, after the render: we wait for it.
  await waitFor(() => expect(document.activeElement.textContent).toBe('Cancel'))
  fireEvent.click(screen.getByRole('button', { name: 'Delete permanently' }))
  await waitFor(() => expect(remove).toHaveBeenCalledWith(7))
  expect(await screen.findByText('Register')).toBeTruthy()
})

it('Cancel or Escape closes without deleting anything', async () => {
  open()
  await supprimer()
  await screen.findByRole('alertdialog')
  // The Escape listener is set by the same effect as the focus: wait for it before pressing.
  await waitFor(() => expect(document.activeElement.textContent).toBe('Cancel'))
  fireEvent.keyDown(window, { key: 'Escape' })
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
  expect(remove).not.toHaveBeenCalled()
})
