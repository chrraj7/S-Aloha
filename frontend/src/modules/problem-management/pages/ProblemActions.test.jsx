import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import ProblemDetail from './ProblemDetail'

const action = {
  id: 7, title: 'Corriger la fuite', description: 'Patch mémoire', status: 'En cours', dueDate: null,
  approvalRequestedAt: null, changeId: null, changeReference: null,
  raci: [{ id: 1, role: 'R', assigneeType: 'User', assigneeId: 'hery.rakoto', assigneeDisplayName: 'Hery Rakoto' }]
}
const changesCreate = vi.fn(() => Promise.resolve({ id: 42, reference: 'CHG-2026-0042' }))
const setChange = vi.fn(() => Promise.resolve({}))
const requestApproval = vi.fn(() => Promise.resolve({}))
const removeAction = vi.fn(() => Promise.resolve(null))
let role = 'User'
let status = 'En analyse'
let actions = null

vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'hery.rakoto', displayName: 'Hery Rakoto', role }),
  api: {
    problems: {
      get: () => Promise.resolve({
        id: 1, reference: 'PRB-2026-0001', title: 'Fuite mémoire', description: '', status,
        impact: 'Moyen', urgency: 'Moyenne', priority: 'P3', category: '', affectedService: '',
        createdByDisplayName: 'Hery Rakoto', createdAt: '2026-10-06T08:00:00Z', analyses: [], actions: actions ?? [action],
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
  fireEvent.click(await screen.findByRole('tab', { name: /^Actions correctives/ }))
}

afterEach(() => { cleanup(); role = 'User'; status = 'En analyse'; actions = null; removeAction.mockClear() })

describe('Actions correctives', () => {
  it('PRB-25 : le R demande l\'approbation de l\'action en cours', async () => {
    await renderActions()
    fireEvent.click(screen.getByText("Demander l'approbation"))
    await waitFor(() => expect(requestApproval).toHaveBeenCalledWith(7))
  })

  it('PRB-27, PER-04 : créer un changement depuis l\'action, dans le périmètre du problème, rattaché puis ouvert', async () => {
    await renderActions()
    // L'onglet Informations reste monté (saisie protégée) : le bouton de l'action se cherche dans sa carte.
    const action = screen.getByText('Corriger la fuite').closest('.card')
    fireEvent.click(within(action).getByText('Créer un changement'))
    expect(await screen.findByText('Fiche du changement')).toBeTruthy()
    expect(changesCreate.mock.calls[0][0]).toMatchObject({ title: 'Corriger la fuite', changeType: 'Normal', perimeterId: 3 })
    expect(changesCreate.mock.calls[0][0].description).toContain('PRB-2026-0001')
    expect(setChange).toHaveBeenCalledWith(7, 'CHG-2026-0042')
  })
})

// SOC-14 : supprimer une action corrective revient au gestionnaire, après confirmation.
describe('Suppression d\'une action (SOC-14)', () => {
  it('un utilisateur ne voit pas le bouton', async () => {
    await renderActions()
    expect(screen.queryByRole('button', { name: 'Supprimer l\'action Corriger la fuite' })).toBeNull()
  })
  it('un gestionnaire supprime après confirmation, RACI annoncé', async () => {
    role = 'Manager'
    await renderActions()
    fireEvent.click(await screen.findByRole('button', { name: 'Supprimer l\'action Corriger la fuite' }))
    expect((await screen.findByRole('alertdialog')).textContent).toContain('1 affectations RACI')
    fireEvent.click(screen.getByRole('button', { name: 'Supprimer définitivement' }))
    await waitFor(() => expect(removeAction).toHaveBeenCalledWith(7))
  })
})

it('F15, constat 20 : une action désignée par l’adresse ouvre l’onglet des actions, centrée et sous le focus', async () => {
  render(
    <MemoryRouter initialEntries={['/problems/1#action-7']}>
      <Routes><Route path="/problems/:id" element={<ProblemDetail />} /></Routes>
    </MemoryRouter>
  )
  const tab = await screen.findByRole('tab', { name: /^Actions correctives/ })
  expect(tab.getAttribute('aria-selected')).toBe('true')
  // Le compte vient de la pastille commune des onglets, plus du libellé.
  expect(tab.querySelector('.tab-badge').textContent).toBe('1')
  await waitFor(() => expect(document.activeElement.id).toBe('action-7'))
})


// Audit de design du 2026-12-11, A36 : le retard d'une action se dit dans la fiche comme dans la liste des actions.
it('signale une action en retard dans la fiche du problème, et nomme sa liste de statut', async () => {
  action.dueDate = '2026-01-10'
  try {
    render(
      <MemoryRouter initialEntries={['/problems/1#action-7']}>
        <Routes><Route path="/problems/:id" element={<ProblemDetail />} /></Routes>
      </MemoryRouter>
    )
    const card = (await screen.findByText('Corriger la fuite')).closest('.card')
    expect(within(card).getByText('en retard').className).toBe('badge t-bad')
    expect(within(card).getByLabelText('Statut de l\'action Corriger la fuite').value).toBe('En cours')
    // Terminée, elle n'est plus en retard, même échéance passée.
    cleanup()
    action.status = 'Terminée'
    render(
      <MemoryRouter initialEntries={['/problems/1#action-7']}>
        <Routes><Route path="/problems/:id" element={<ProblemDetail />} /></Routes>
      </MemoryRouter>
    )
    const done = (await screen.findByText('Corriger la fuite')).closest('.card')
    expect(within(done).queryByText('en retard')).toBeNull()
  } finally { action.dueDate = null; action.status = 'En cours' }
})

describe('Problème clos (PRB-15)', () => {
  // #1012 : depuis #940 (PRB-15), l'API refuse toute action sur un problème clos ; la fiche offrait encore la création.
  it('PRB-15 : un problème clos n’offre pas « + Nouvelle action corrective » et dit de le rouvrir', async () => {
    status = 'Clos'
    actions = []
    await renderActions()
    expect(screen.queryAllByRole('button', { name: '+ Nouvelle action corrective' })).toHaveLength(0)
    expect(screen.getByText(/Un problème clos ne reçoit plus d’action corrective : le rouvrir d’abord/)).toBeTruthy()
    cleanup()

    // Avec des actions : ni bouton au-dessus de la liste, et l'action existante garde les siens.
    actions = null
    await renderActions()
    expect(screen.queryAllByRole('button', { name: '+ Nouvelle action corrective' })).toHaveLength(0)
    expect(screen.getByText(/Un problème clos ne reçoit plus d’action corrective : le rouvrir d’abord/)).toBeTruthy()
    expect(screen.getByText('Corriger la fuite')).toBeTruthy()
  })

  it('PRB-15 : témoin, un problème en analyse offre la création, sans liste comme avec', async () => {
    actions = []
    await renderActions()
    expect(screen.getAllByRole('button', { name: '+ Nouvelle action corrective' })).toHaveLength(1)
    cleanup()
    actions = null
    await renderActions()
    expect(screen.getAllByRole('button', { name: '+ Nouvelle action corrective' })).toHaveLength(1)
    expect(screen.queryByText(/Un problème clos ne reçoit plus/)).toBeNull()
  })
})
