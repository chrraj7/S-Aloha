import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

// Transitions et forçage (SOC-05). Le choix du statut dans une liste (`StatusField`) a laissé place,
// avec la fiche cible (F15, étape 6), aux étapes en boutons et à « ⋯ Plus » (`RecordActions`) : les
// mêmes règles s'y vérifient.
let role = 'Manager'
vi.mock('../../api', () => ({ getUser: () => ({ username: 'u', role }) }))
vi.mock('../usePerimeters', () => ({ default: () => [] }))
const { default: RecordActions, nextSteps } = await import('./RecordActions')

const statuses = [{ value: 'New' }, { value: 'In progress' }, { value: 'Closed' }]
const graph = { New: ['In progress'], 'In progress': ['Closed'], Closed: [] }
const update = vi.fn((id, dto) => Promise.resolve({ id, ...dto }))
const config = { statuses, fields: [{ key: 'title', label: 'Titre', required: true }], api: { update: (...a) => update(...a) }, basePath: '/x' }
const record = { id: 3, reference: 'X-2026-0003', title: 'Essai', status: 'New', perimeterId: 1 }
const dialogState = { value: null }
let rerender = () => {}

afterEach(() => { cleanup(); role = 'Manager'; dialogState.value = null; vi.clearAllMocks() })

/** Rend la barre d'action avec sa boîte tenue ici, comme la fiche la tient. */
function mount() {
  const bar = () => <MemoryRouter><RecordActions config={config} record={record} graph={graph} onChanged={() => {}}
    dialog={dialogState.value} setDialog={d => { dialogState.value = d; rerender() }} /></MemoryRouter>
  const view = render(bar())
  rerender = () => view.rerender(bar())
  return view
}

describe('Transitions et forçage (SOC-05)', () => {
  it('un non-Admin ne voit que les successeurs du statut courant, sans transition forcée', () => {
    mount()
    expect(within(screen.getByRole('group', { name: 'Actions de la fiche' })).getAllByRole('button').map(b => b.textContent)).toEqual(['Prendre en charge…'])
    expect(nextSteps(config, graph, record, true)).toEqual(['In progress'])
    expect(screen.queryByText('⋯ Plus')).toBeNull()
  })
  it('un Admin force une transition hors du graphe depuis « ⋯ Plus », et doit la motiver', async () => {
    role = 'Admin'
    mount()
    fireEvent.click(screen.getByText('⋯ Plus'))
    fireEvent.click(screen.getByRole('button', { name: 'Forcer une transition…' }))
    const box = await screen.findByRole('dialog', { name: 'Forcer une transition : X-2026-0003' })
    expect(within(box).getAllByRole('option').map(o => o.textContent)).toEqual(['—', 'Closed'])
    fireEvent.change(within(box).getByLabelText('Statut d’arrivée'), { target: { value: 'Closed' } })
    expect(within(box).getByText('Motif de la transition forcée *')).toBeTruthy()
    expect(within(box).getByRole('button', { name: 'Forcer la transition' }).disabled).toBe(true)
  })
  it('le forçage ne part qu’en dehors du graphe : une étape permise s’enregistre sans lui', async () => {
    role = 'Admin'
    mount()
    fireEvent.click(screen.getByRole('button', { name: 'Prendre en charge…' }))
    fireEvent.click(within(await screen.findByRole('dialog')).getByRole('button', { name: 'Prendre en charge' }))
    await waitFor(() => expect(update).toHaveBeenCalledTimes(1))
    expect(update.mock.calls[0][2]).toBeUndefined()
    dialogState.value = { kind: 'force' }
    rerender()
    const box = await screen.findByRole('dialog', { name: 'Forcer une transition : X-2026-0003' })
    fireEvent.change(within(box).getByLabelText('Statut d’arrivée'), { target: { value: 'Closed' } })
    fireEvent.change(within(box).getByLabelText(/^Motif de la transition forcée/), { target: { value: 'motif' } })
    fireEvent.click(within(box).getByRole('button', { name: 'Forcer la transition' }))
    await waitFor(() => expect(update).toHaveBeenCalledTimes(2))
    expect(update.mock.calls[1][2]).toEqual({ force: true, reason: 'motif' })
  })
})
