import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

// Transitions and forcing (SOC-05). The choice of the status in a list (`StatusField`) gave way,
// with the target record (F15, step 6), to steps as buttons and "⋯ More" (`RecordActions`): the
// same rules are checked there.
let role = 'Manager'
vi.mock('../../api', () => ({ getUser: () => ({ username: 'u', role }) }))
vi.mock('../usePerimeters', () => ({ default: () => [] }))
const { default: RecordActions, nextSteps } = await import('./RecordActions')

const statuses = [{ value: 'New' }, { value: 'In progress' }, { value: 'Closed' }]
const graph = { New: ['In progress'], 'In progress': ['Closed'], Closed: [] }
const update = vi.fn((id, dto) => Promise.resolve({ id, ...dto }))
const config = { statuses, fields: [{ key: 'title', label: 'Title', required: true }], api: { update: (...a) => update(...a) }, basePath: '/x' }
const record = { id: 3, reference: 'X-2026-0003', title: 'Trial', status: 'New', perimeterId: 1 }
const dialogState = { value: null }
let rerender = () => {}

afterEach(() => { cleanup(); role = 'Manager'; dialogState.value = null; vi.clearAllMocks() })

/** Renders the action bar with its dialog held here, as the record holds it. */
function mount() {
  const bar = () => <MemoryRouter><RecordActions config={config} record={record} graph={graph} onChanged={() => {}}
    dialog={dialogState.value} setDialog={d => { dialogState.value = d; rerender() }} /></MemoryRouter>
  const view = render(bar())
  rerender = () => view.rerender(bar())
  return view
}

describe('Transitions and forcing (SOC-05)', () => {
  it('a non-Admin sees only the successors of the current status, without a forced transition', () => {
    mount()
    expect(within(screen.getByRole('group', { name: 'Record actions' })).getAllByRole('button').map(b => b.textContent)).toEqual(['Take on…'])
    expect(nextSteps(config, graph, record, true)).toEqual(['In progress'])
    expect(screen.queryByText('⋯ More')).toBeNull()
  })
  it('an Admin forces a transition outside the graph from "⋯ More", and must give a reason', async () => {
    role = 'Admin'
    mount()
    fireEvent.click(screen.getByText('⋯ More'))
    fireEvent.click(screen.getByRole('button', { name: 'Force a transition…' }))
    const box = await screen.findByRole('dialog', { name: 'Force a transition: X-2026-0003' })
    expect(within(box).getAllByRole('option').map(o => o.textContent)).toEqual(['—', 'Closed'])
    fireEvent.change(within(box).getByLabelText('Target status'), { target: { value: 'Closed' } })
    expect(within(box).getByText('Reason for the forced transition *')).toBeTruthy()
    expect(within(box).getByRole('button', { name: 'Force the transition' }).disabled).toBe(true)
  })
  it('forcing is sent only outside the graph: an allowed step is saved without it', async () => {
    role = 'Admin'
    mount()
    fireEvent.click(screen.getByRole('button', { name: 'Take on…' }))
    fireEvent.click(within(await screen.findByRole('dialog')).getByRole('button', { name: 'Take on' }))
    await waitFor(() => expect(update).toHaveBeenCalledTimes(1))
    expect(update.mock.calls[0][2]).toBeUndefined()
    dialogState.value = { kind: 'force' }
    rerender()
    const box = await screen.findByRole('dialog', { name: 'Force a transition: X-2026-0003' })
    fireEvent.change(within(box).getByLabelText('Target status'), { target: { value: 'Closed' } })
    fireEvent.change(within(box).getByLabelText(/^Reason for the forced transition/), { target: { value: 'motif' } })
    fireEvent.click(within(box).getByRole('button', { name: 'Force the transition' }))
    await waitFor(() => expect(update).toHaveBeenCalledTimes(2))
    expect(update.mock.calls[1][2]).toEqual({ force: true, reason: 'motif' })
  })
})
