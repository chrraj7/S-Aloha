import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import ProblemDetail from './ProblemDetail'

const action = {
  id: 7, title: 'Correct la fuite', description: 'Patch mémoire', status: 'In progress', dueDate: null,
  approvalRequestedAt: null, changeId: null, changeReference: null,
  raci: [{ id: 1, role: 'R', assigneeType: 'User', assigneeId: 'hery.rakoto', assigneeDisplayName: 'Hery Rakoto' }]
}
const changesCreate = vi.fn(() => Promise.resolve({ id: 42, reference: 'CHG-2026-0042' }))
const setChange = vi.fn(() => Promise.resolve({}))
const requestApproval = vi.fn(() => Promise.resolve({}))
const removeAction = vi.fn(() => Promise.resolve(null))
let role = 'User'

vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'hery.rakoto', displayName: 'Hery Rakoto', role }),
  api: {
    problems: {
      get: () => Promise.resolve({
        id: 1, reference: 'PRB-2026-0001', title: 'Fuite mémoire', description: '', status: 'Under analysis',
        impact: 'Medium', urgency: 'Medium', priority: 'P3', category: '', affectedService: '',
        createdByDisplayName: 'Hery Rakoto', createdAt: '2026-10-06T08:00:00Z', analyses: [], actions: [action],
        perimeterId: 3
      })
    },
    actions: { requestApproval: (...a) => requestApproval(...a), setChange: (...a) => setChange(...a), update: vi.fn(),
      remove: (...a) => removeAction(...a) },
    changes: { create: (...a) => changesCreate(...a) },
    links: { list: () => Promise.resolve([]), create: vi.fn(), remove: vi.fn() },
    search: { similar: () => Promise.resolve([]) }
  }
}))

const renderActions = async () => {
  render(
    <MemoryRouter initialEntries={['/problems/1']}>
      <Routes>
        <Route path="/problems/:id" element={<ProblemDetail />} />
        <Route path="/changes/:id" element={<p>Fiche du changement</p>} />
      </Routes>
    </MemoryRouter>
  )
  fireEvent.click(await screen.findByRole('tab', { name: /^Corrective actions/ }))
}

afterEach(() => { cleanup(); role = 'User'; removeAction.mockClear() })

describe('Actions correctives', () => {
  it('PRB-25: the R requests the approval of the action in progress', async () => {
    await renderActions()
    fireEvent.click(screen.getByText("Ask for approval"))
    await waitFor(() => expect(requestApproval).toHaveBeenCalledWith(7))
  })

  it("PRB-27, PER-04: create a change from the action, in the problem's perimeter, attached then opened", async () => {
    await renderActions()
    // The Information tab stays mounted (protected input): the action's button is searched in its card.
    const action = screen.getByText('Correct la fuite').closest('.card')
    fireEvent.click(within(action).getByText('Create a change'))
    expect(await screen.findByText('Fiche du changement')).toBeTruthy()
    expect(changesCreate.mock.calls[0][0]).toMatchObject({ title: 'Correct la fuite', changeType: 'Normal', perimeterId: 3 })
    expect(changesCreate.mock.calls[0][0].description).toContain('PRB-2026-0001')
    expect(setChange).toHaveBeenCalledWith(7, 'CHG-2026-0042')
  })
})

// SOC-14: deleting a corrective action falls to the manager, after confirmation.
describe('Deletion of an action (SOC-14)', () => {
  it('a user does not see the button', async () => {
    await renderActions()
    expect(screen.queryByRole('button', { name: 'Delete l\'action Correct la fuite' })).toBeNull()
  })
  it('a manager deletes after confirmation, RACI announced', async () => {
    role = 'Manager'
    await renderActions()
    fireEvent.click(await screen.findByRole('button', { name: 'Delete the action Correct la fuite' }))
    expect((await screen.findByRole('alertdialog')).textContent).toContain('1 RACI assignments')
    fireEvent.click(screen.getByRole('button', { name: 'Delete permanently' }))
    await waitFor(() => expect(removeAction).toHaveBeenCalledWith(7))
  })
})

it('F15, finding 20: an action designated by the address opens the actions tab, centred and focused', async () => {
  render(
    <MemoryRouter initialEntries={['/problems/1#action-7']}>
      <Routes><Route path="/problems/:id" element={<ProblemDetail />} /></Routes>
    </MemoryRouter>
  )
  const tab = await screen.findByRole('tab', { name: /^Corrective actions/ })
  expect(tab.getAttribute('aria-selected')).toBe('true')
  // The count comes from the shared tab badge, no longer from the label.
  expect(tab.querySelector('.tab-badge').textContent).toBe('1')
  await waitFor(() => expect(document.activeElement.id).toBe('action-7'))
})


// Design audit of 2026-12-11, A36: the delay of an action is stated in the record as in the list of actions.
it('flags an overdue action in the problem record, and names its status list', async () => {
  action.dueDate = '2026-01-10'
  try {
    render(
      <MemoryRouter initialEntries={['/problems/1#action-7']}>
        <Routes><Route path="/problems/:id" element={<ProblemDetail />} /></Routes>
      </MemoryRouter>
    )
    const card = (await screen.findByText('Correct la fuite')).closest('.card')
    expect(within(card).getByText('late').className).toBe('badge t-bad')
    expect(within(card).getByLabelText('Status of the action Correct la fuite').value).toBe('In progress')
    // Completed, it is no longer overdue, even with the due date passed.
    cleanup()
    action.status = 'Done'
    render(
      <MemoryRouter initialEntries={['/problems/1#action-7']}>
        <Routes><Route path="/problems/:id" element={<ProblemDetail />} /></Routes>
      </MemoryRouter>
    )
    const done = (await screen.findByText('Correct la fuite')).closest('.card')
    expect(within(done).queryByText('late')).toBeNull()
  } finally { action.dueDate = null; action.status = 'In progress' }
})
