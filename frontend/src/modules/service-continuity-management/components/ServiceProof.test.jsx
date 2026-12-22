import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

const proof = (extra = {}) => ({
  level: 5, levelName: 'Éprouvé', missing: [], toConfirm: false, causes: [], confirmation: null, canConfirm: true,
  lastProof: { exerciseId: 12, reference: 'EXE-2027-0012', format: 'Simulation', performedOn: '2027-03-10T00:00:00Z', recoveryHours: 3.5, dataLossHours: 0.5, complete: true, notRecovered: false, gaps: [] },
  ...extra })
const continuityProof = vi.fn(() => Promise.resolve(proof()))
const confirmProof = vi.fn(() => Promise.resolve(proof({ confirmation: { confirmedAt: '2027-04-03T08:00:00Z', by: 'Lova Rabe', reason: 'Sans effet sur la reprise.' } })))
vi.mock('../../../api', () => ({ api: { services: { continuityProof: (...a) => continuityProof(...a), confirmProof: (...a) => confirmProof(...a) } } }))

import ServiceProof from './ServiceProof'

afterEach(() => { cleanup(); continuityProof.mockClear(); confirmProof.mockClear() })
const show = (service = { id: 7, status: 'En service' }) => render(<MemoryRouter><ServiceProof service={service} /></MemoryRouter>)

it('SCM-34 : la fiche d\'un service dit son niveau et sa dernière épreuve', async () => {
  show()
  const card = await screen.findByRole('region', { name: 'Continuité' })
  expect(continuityProof).toHaveBeenCalledWith(7)
  expect(card.textContent).toContain('5 · Éprouvé')
  expect(card.textContent).toContain('Dernière épreuve : 10/03/2027, Simulation (EXE-2027-0012) — repris en 3,5 h, 0,5 h de données perdues.')
  expect(screen.getByRole('link', { name: 'EXE-2027-0012' }).getAttribute('href')).toBe('/continuity/exercises/12')
  expect(screen.queryByText('preuve à confirmer')).toBeNull()
})

it('SCM-20, SCM-34 : sous le niveau 5, ce qui manque et les écarts de la dernière épreuve ; sans épreuve, le dit', async () => {
  continuityProof.mockImplementationOnce(() => Promise.resolve(proof({
    level: 4, levelName: 'Testé', missing: ['Dernière épreuve hors cible (10/03/2027, EXE-2027-0012) : temps de reprise mesuré de 6 h, au-delà du RTO cible (4 h).'],
    lastProof: { exerciseId: null, reference: null, format: 'Simulation', performedOn: '2027-03-10T00:00:00Z', recoveryHours: 6, dataLossHours: 0, complete: false, notRecovered: false,
      gaps: ['Temps de reprise mesuré de 6 h, au-delà du RTO cible (4 h).'] } })))
  show()
  const card = await screen.findByRole('region', { name: 'Continuité' })
  expect(card.textContent).toContain('4 · Testé')
  expect(card.textContent).toContain('Dernière épreuve hors cible')
  expect(card.textContent).toContain('repris en 6 h, reprise partielle')
  // L'exercice d'un périmètre que l'on ne voit pas n'est pas nommé.
  expect(screen.queryByRole('link')).toBeNull()
  cleanup()
  continuityProof.mockImplementationOnce(() => Promise.resolve(proof({ level: 2, levelName: 'Cadré', missing: ['Sans durée de reconstruction : CI-2027-0003 srv.'], lastProof: null })))
  show()
  expect(await screen.findByText(/Aucune épreuve : aucune reprise de ce service/)).toBeTruthy()
})

it('SCM-37 : la preuve à confirmer nomme ce qui est survenu, et un gestionnaire atteste « preuve maintenue »', async () => {
  continuityProof.mockImplementationOnce(() => Promise.resolve(proof({ toConfirm: true, causes: [
    { type: 'change', id: 41, reference: 'CHG-2027-0041', title: 'Mise à jour du serveur', at: '2027-04-02T10:00:00Z' },
    { type: 'incident', id: 9, reference: 'INC-2027-0009', title: 'Messagerie arrêtée', at: '2027-04-02T18:00:00Z' }] })))
  show()
  expect(await screen.findByText('preuve à confirmer')).toBeTruthy()
  expect(screen.getByRole('link', { name: 'CHG-2027-0041' }).getAttribute('href')).toBe('/changes/41')
  expect(screen.getByRole('link', { name: 'INC-2027-0009' }).getAttribute('href')).toBe('/incidents/9')
  fireEvent.change(screen.getByLabelText('Motif pour maintenir la preuve'), { target: { value: 'Sans effet sur la reprise.' } })
  fireEvent.click(screen.getByRole('button', { name: 'Attester : preuve maintenue' }))
  await waitFor(() => expect(confirmProof).toHaveBeenCalledWith(7, 'Sans effet sur la reprise.'))
  expect(await screen.findByText('Preuve maintenue.')).toBeTruthy()
  expect(screen.getByText(/Preuve maintenue le .* par Lova Rabe : Sans effet sur la reprise\./)).toBeTruthy()
  expect(screen.queryByText('preuve à confirmer')).toBeNull()
})

it('SCM-37 : qui ne gère pas le périmètre du service lit le signal sans attester ; un service hors service n\'a pas d\'encadré', async () => {
  continuityProof.mockImplementationOnce(() => Promise.resolve(proof({ toConfirm: true, canConfirm: false,
    causes: [{ type: 'incident', id: 9, reference: 'INC-2027-0009', title: 'Messagerie arrêtée', at: '2027-04-02T18:00:00Z' }] })))
  show()
  expect(await screen.findByText('preuve à confirmer')).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Attester : preuve maintenue' })).toBeNull()
  cleanup()
  show({ id: 7, status: 'Retiré' })
  await waitFor(() => expect(continuityProof).toHaveBeenCalledTimes(2))
  expect(screen.queryByRole('region', { name: 'Continuité' })).toBeNull()
})
