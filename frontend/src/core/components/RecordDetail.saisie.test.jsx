import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import RecordDetail from './RecordDetail'

// F15 work, step 1b, on the target record (step 6): protected input in a block (finding 39)
// and urgent panels below the header, before the information (findings 40, 49, 57, 64).
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'u', displayName: 'U', role: 'Manager' }),
  api: { links: { list: () => Promise.resolve([]) } },
}))

let record
const update = vi.fn()
const config = {
  title: 'Incidents', basePath: '/incidents', linkType: 'incident',
  statuses: [{ value: 'New' }, { value: 'In progress' }],
  fields: [
    { key: 'title', label: 'Title', required: true },
    { key: 'impact', label: 'Impact', type: 'select', options: ['Low', 'High'], required: true },
  ],
  api: {
    get: () => Promise.resolve({ ...record }),
    update: (...a) => update(...a),
    transitions: () => Promise.resolve({ New: ['In progress'], 'In progress': [] }),
  },
}
const base = { id: 7, reference: 'INC-2026-0007', title: 'Messagerie lente', impact: 'Low', status: 'New',
  perimeterId: 1, createdByDisplayName: 'U', createdAt: '2026-11-30T08:00:00Z' }

beforeEach(() => { record = { ...base }; update.mockReset() })
afterEach(() => { cleanup(); vi.restoreAllMocks() })

const renderDetail = () => render(
  <MemoryRouter initialEntries={['/incidents/7']}>
    <Routes>
      <Route path="/incidents/:id" element={
        <RecordDetail config={config} urgent={(r, reload) => (
          <div className="card"><p>Probable outage</p><button type="button" onClick={reload}>Rattacher</button></div>)} />} />
      <Route path="/incidents" element={<p>Incident register</p>} />
    </Routes>
  </MemoryRouter>
)
const titre = () => screen.getByLabelText('Title *')
/** Opens the information block and changes the title there. */
const saisir = async () => {
  fireEvent.click(await screen.findByRole('button', { name: 'Edit: Information' }))
  fireEvent.change(titre(), { target: { value: 'Messagerie indisponible' } })
}

it('finding 39: the input of a block survives the record being reloaded by a panel; the other fields follow', async () => {
  renderDetail()
  await saisir()
  record = { ...base, impact: 'High' }   // the panel's action has changed the impact
  fireEvent.click(screen.getByRole('button', { name: 'Rattacher' }))
  await waitFor(() => expect(screen.getByLabelText('Impact *').value).toBe('High'))
  expect(titre().value).toBe('Messagerie indisponible')
  expect(screen.getByText('Unsaved changes.')).toBeTruthy()
  // Saving starts from the reloaded record: the panel's impact is not overwritten.
  update.mockImplementation((id, dto) => Promise.resolve({ ...record, ...dto }))
  fireEvent.click(screen.getByRole('button', { name: 'Save' }))
  await waitFor(() => expect(update).toHaveBeenCalled())
  expect(update.mock.calls[0][1]).toMatchObject({ title: 'Messagerie indisponible', impact: 'High', status: 'New' })
})

it("finding 39: changing tab does not lose the block's input", async () => {
  renderDetail()
  await saisir()
  fireEvent.click(screen.getByRole('tab', { name: 'Links' }))
  fireEvent.click(screen.getByRole('tab', { name: 'Information' }))
  expect(titre().value).toBe('Messagerie indisponible')
  expect(screen.getByText('Unsaved changes.')).toBeTruthy()
})

it('findings 40, 49: the urgent panel comes below the header, before the tabs and the information', async () => {
  renderDetail()
  const encadre = await screen.findByText('Probable outage')
  const modifier = await screen.findByRole('button', { name: 'Edit: Information' })
  const onglets = screen.getByRole('tablist')
  expect(encadre.compareDocumentPosition(modifier) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
  expect(encadre.compareDocumentPosition(onglets) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
})

it('finding 39: leaving a record with a changed block asks for confirmation; no longer after saving', async () => {
  const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false)
  renderDetail()
  await saisir()
  fireEvent.click(screen.getByRole('link', { name: '← Incidents' }))
  expect(confirm).toHaveBeenCalledTimes(1)
  expect(titre().value).toBe('Messagerie indisponible')   // we stay on the record

  update.mockImplementation((id, dto) => { record = { ...record, ...dto }; return Promise.resolve({ ...record }) })
  fireEvent.click(screen.getByRole('button', { name: 'Save' }))
  await waitFor(() => expect(screen.queryByText('Unsaved changes.')).toBeNull())
  expect(await screen.findByText('Changes saved.')).toBeTruthy()
  fireEvent.click(screen.getByRole('link', { name: '← Incidents' }))
  expect(confirm).toHaveBeenCalledTimes(1)
  expect(await screen.findByText('Incident register')).toBeTruthy()
})
