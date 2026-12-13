import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { CabCard } from './ChangeDetail'
import StandardChanges from './StandardChanges'

const decide = vi.fn(() => Promise.resolve({}))
const createModel = vi.fn(() => Promise.resolve({}))
let user = { username: 'chef.b', role: 'Manager' }
vi.mock('../../../api', () => ({
  getUser: () => user,
  api: {
    changes: {
      approvals: () => Promise.resolve([{ id: 1, approver: 'chef.a', approverDisplayName: 'Chef A', approved: true, comment: 'OK', at: '2026-10-16T09:00:00Z' }]),
      decide: (...a) => decide(...a)
    },
    standardChanges: {
      list: () => Promise.resolve([{ id: 2, name: 'Redémarrage serveur', description: '', risk: 'Low', active: true }]),
      create: (...a) => createModel(...a), update: vi.fn()
    }
  }
}))
vi.mock('../../../core/usePerimeters', () => ({ default: () => [] }))

afterEach(() => { cleanup(); decide.mockClear(); createModel.mockClear(); user = { username: 'chef.b', role: 'Manager' } })

const change = { id: 9, perimeterId: 1, requiresCab: true, status: 'Assessed', createdBy: 'demandeur', updatedAt: 'x' }

describe('CAB (CHG-20)', () => {
  it('shows the decisions and lets another manager decide; reasoned rejection', async () => {
    const onDecided = vi.fn()
    render(<CabCard change={change} onDecided={onDecided} />)
    expect(await screen.findByText('Chef A')).toBeTruthy()
    expect(screen.getByText('Reject').disabled).toBe(true)
    fireEvent.click(screen.getByText('Approve'))
    await waitFor(() => expect(onDecided).toHaveBeenCalled())
    expect(decide).toHaveBeenCalledWith(9, { approve: true, comment: '' })
  })

  it('the requester does not decide', async () => {
    user = { username: 'demandeur', role: 'Manager' }
    render(<CabCard change={change} onDecided={() => {}} />)
    expect(await screen.findByText('Chef A')).toBeTruthy()
    expect(screen.queryByText('Approve')).toBeNull()
  })
})

describe('Standard models (CHG-26)', () => {
  it('lists and creates a model with its plans', async () => {
    render(<MemoryRouter><StandardChanges /></MemoryRouter>)
    expect(await screen.findByText('Redémarrage serveur')).toBeTruthy()
    fireEvent.click(screen.getByText('+ New model'))
    fireEvent.change(screen.getByLabelText('Name *'), { target: { value: 'Rotation des daynaux' } })
    fireEvent.change(screen.getByLabelText('Implementation plan *'), { target: { value: 'Script' } })
    fireEvent.change(screen.getByLabelText('Backout plan *'), { target: { value: 'Restore' } })
    fireEvent.click(screen.getByText('Save'))
    await waitFor(() => expect(createModel).toHaveBeenCalled())
    expect(createModel.mock.calls[0][0]).toMatchObject({ name: 'Rotation des daynaux', risk: 'Low' })
  })
})
