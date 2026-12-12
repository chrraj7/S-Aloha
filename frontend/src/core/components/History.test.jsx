import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import History from './History'

vi.mock('../../api', () => ({
  api: {
    audit: {
      list: () => Promise.resolve([
        { id: 4, at: '2026-10-10T09:00:00Z', authorDisplayName: 'Lova Rabe', action: 'Merge', field: null, oldValue: null,
          newValue: 'CI-2026-0015 « Serveur paie prod » fusionné ici : 1 lien(s), 1 relation(s), 0 actif(s) du sas reportés.', origin: 'Assisted CMDB' },
        { id: 3, at: '2026-10-10T08:00:00Z', authorDisplayName: 'Lova Rabe', action: 'Forced transition',
          field: 'status', oldValue: 'Closed', newValue: 'In progress', reason: 'Clôture par erreur' },
        { id: 2, at: '2026-10-10T07:00:00Z', authorDisplayName: 'Fara Rasoa', action: 'Modification',
          field: 'impact', oldValue: 'Medium', newValue: 'High' },
        { id: 1, at: '2026-10-10T06:00:00Z', authorDisplayName: 'Fara Rasoa', action: 'Creation', newValue: 'New' }
      ])
    }
  }
}))

afterEach(cleanup)

it('affiche les entrées du journal avec libellés, valeurs et motif (SOC-20)', async () => {
  render(<History type="incident" id={1} labels={{ impact: 'Impact' }} />)
  expect(await screen.findByText('Motif : Clôture par erreur')).toBeTruthy()
  expect(screen.getByText(/Impact :/)).toBeTruthy()
  expect(screen.getByText('High')).toBeTruthy()
  expect(screen.getByText('Forced transition')).toBeTruthy()
  expect(screen.getByText(/Statut initial/)).toBeTruthy()
  // ADM-41, CMA-05 : une fusion se lit d'une phrase, sans « champ : — → ».
  expect(screen.getByText('CI-2026-0015 « Serveur paie prod » fusionné ici : 1 lien(s), 1 relation(s), 0 actif(s) du sas reportés.')).toBeTruthy()
})
