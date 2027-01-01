import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import History from './History'

const pageMock = vi.fn()
vi.mock('../../api', () => ({
  api: {
    audit: {
      list: () => Promise.resolve([
        { id: 4, at: '2026-10-10T09:00:00Z', authorDisplayName: 'Lova Rabe', action: 'Fusion', field: null, oldValue: null,
          newValue: 'CI-2026-0015 « Serveur paie prod » fusionné ici : 1 lien(s), 1 relation(s), 0 actif(s) du sas reportés.', origin: 'CMDB assistée' },
        { id: 3, at: '2026-10-10T08:00:00Z', authorDisplayName: 'Lova Rabe', action: 'Transition forcée',
          field: 'status', oldValue: 'Clos', newValue: 'En cours', reason: 'Clôture par erreur' },
        { id: 2, at: '2026-10-10T07:00:00Z', authorDisplayName: 'Fara Rasoa', action: 'Modification',
          field: 'impact', oldValue: 'Moyen', newValue: 'Élevé' },
        { id: 1, at: '2026-10-10T06:00:00Z', authorDisplayName: 'Fara Rasoa', action: 'Création', newValue: 'Nouveau' }
      ]),
      page: (...args) => pageMock(...args)
    }
  }
}))

afterEach(() => { cleanup(); pageMock.mockReset() })

it('affiche les entrées du journal avec libellés, valeurs et motif (SOC-20)', async () => {
  pageMock.mockImplementationOnce(() => Promise.resolve({
    total: 4,
    items: [
      { id: 4, at: '2026-10-10T09:00:00Z', authorDisplayName: 'Lova Rabe', action: 'Fusion', field: null, oldValue: null,
        newValue: 'CI-2026-0015 « Serveur paie prod » fusionné ici : 1 lien(s), 1 relation(s), 0 actif(s) du sas reportés.', origin: 'CMDB assistée' },
      { id: 3, at: '2026-10-10T08:00:00Z', authorDisplayName: 'Lova Rabe', action: 'Transition forcée',
        field: 'status', oldValue: 'Clos', newValue: 'En cours', reason: 'Clôture par erreur' },
      { id: 2, at: '2026-10-10T07:00:00Z', authorDisplayName: 'Fara Rasoa', action: 'Modification',
        field: 'impact', oldValue: 'Moyen', newValue: 'Élevé' },
      { id: 1, at: '2026-10-10T06:00:00Z', authorDisplayName: 'Fara Rasoa', action: 'Création', newValue: 'Nouveau' }
    ]
  }))
  render(<History type="incident" id={1} labels={{ impact: 'Impact' }} />)
  expect(await screen.findByText('Motif : Clôture par erreur')).toBeTruthy()
  expect(screen.getByText(/Impact :/)).toBeTruthy()
  expect(screen.getByText('Élevé')).toBeTruthy()
  expect(screen.getByText('Transition forcée')).toBeTruthy()
  expect(screen.getByText(/Statut initial/)).toBeTruthy()
  // ADM-41, CMA-05 : une fusion se lit d'une phrase, sans « champ : — → ».
  expect(screen.getByText('CI-2026-0015 « Serveur paie prod » fusionné ici : 1 lien(s), 1 relation(s), 0 actif(s) du sas reportés.')).toBeTruthy()
})

it('pagine l\'historique lorsque total dépasse 100 entrées (#992)', async () => {
  pageMock
    .mockImplementationOnce(() => Promise.resolve({
      total: 120,
      items: [{ id: 120, at: '2026-10-10T09:00:00Z', authorDisplayName: 'Fara', action: 'Création', newValue: 'Nouveau' }]
    }))
    .mockImplementationOnce(() => Promise.resolve({
      total: 120,
      items: [{ id: 20, at: '2026-10-01T09:00:00Z', authorDisplayName: 'Fara', action: 'Création', newValue: 'Ancien' }]
    }))
  render(<History type="incident" id={7} labels={{}} />)
  expect(await screen.findByText(/1–100 sur 120/)).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Suivant ›' }))
  expect(await screen.findByText('Ancien')).toBeTruthy()
  expect(pageMock).toHaveBeenNthCalledWith(1, 'incident', 7, 1, 100)
  expect(pageMock).toHaveBeenNthCalledWith(2, 'incident', 7, 2, 100)
})
