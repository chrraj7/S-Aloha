import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { confirmLeave, useUnsavedGuard } from '../unsavedGuard'

// #942 (option A, première partie) : la garde compte les saisies modifiées, et la boîte d'étape
// comme le formulaire de création ne perdent plus une saisie commencée d'un clic ou d'Échap.
let record
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'gest', displayName: 'Gestionnaire', role: 'Manager' }),
  api: {
    incidents: {
      get: () => Promise.resolve({ ...record }),
      update: () => Promise.resolve({ ...record }),
      transitions: () => Promise.resolve({ 'En cours': ['En attente', 'Résolu'], 'En attente': ['En cours'], Résolu: [] }),
    },
    links: { list: () => Promise.resolve([]) },
    comments: { list: () => Promise.resolve({ comments: [], canWriteNotes: true }) },
    attachments: { list: () => Promise.resolve({ enabled: true, items: [] }) },
  },
}))

const { default: RecordDetail } = await import('./RecordDetail')
const { default: RecordList } = await import('./RecordList')
const { incidentConfig } = await import('../../modules/incident-management/config')

const base = { id: 9, reference: 'INC-2026-0009', title: 'VPN injoignable', description: '', impact: 'Moyen', urgency: 'Moyenne',
  ownerType: 'User', ownerId: 'gest', ownerDisplayName: 'Gestionnaire', perimeterId: 1, createdByDisplayName: 'U',
  createdAt: '2026-11-30T08:00:00Z', priority: 'P3', status: 'En cours' }
let ask
beforeEach(() => { record = { ...base }; ask = vi.spyOn(window, 'confirm').mockReturnValue(false) })
afterEach(() => { cleanup(); vi.restoreAllMocks() })

function Guard({ on }) { useUnsavedGuard(on); return null }

it('deux saisies modifiées : lever l’une garde l’autre', () => {
  const { rerender } = render(<><Guard on /><Guard on /></>)
  rerender(<><Guard on /><Guard on={false} /></>)
  expect(confirmLeave()).toBe(false)
  expect(ask).toHaveBeenCalledTimes(1)
  rerender(<><Guard on={false} /><Guard on={false} /></>)
  expect(confirmLeave()).toBe(true)
  expect(ask).toHaveBeenCalledTimes(1)
})

const ouvrirResoudre = async () => {
  render(<MemoryRouter initialEntries={['/incidents/9']}>
    <Routes><Route path="/incidents/:id" element={<RecordDetail config={incidentConfig} />} /></Routes>
  </MemoryRouter>)
  const etapes = await screen.findByRole('group', { name: 'Actions de la fiche' })
  await waitFor(() => expect(within(etapes).getByRole('button', { name: 'Résoudre…' })).toBeTruthy())
  fireEvent.click(within(etapes).getByRole('button', { name: 'Résoudre…' }))
  return screen.findByRole('dialog', { name: 'Résoudre : INC-2026-0009' })
}
const fond = (box) => box.parentElement

it('boîte d’étape sans saisie : le clic sur le fond la ferme, sans question', async () => {
  const box = await ouvrirResoudre()
  fireEvent.click(fond(box))
  await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull())
  expect(ask).not.toHaveBeenCalled()
})

it('boîte d’étape commencée : le clic sur le fond ne la ferme pas, Échap demande confirmation', async () => {
  const box = await ouvrirResoudre()
  fireEvent.change(within(box).getByLabelText(/^Résolution/), { target: { value: 'Concentrateur VPN redémarré.' } })
  fireEvent.click(fond(box))
  expect(screen.getByRole('dialog')).toBeTruthy()
  fireEvent.keyDown(window, { key: 'Escape' })
  expect(ask).toHaveBeenCalledTimes(1)
  expect(screen.getByRole('dialog')).toBeTruthy()
  expect(within(box).getByLabelText(/^Résolution/).value).toBe('Concentrateur VPN redémarré.')
  // Quitter la page pendant la saisie demande aussi confirmation ; accepter Échap ferme la boîte.
  expect(confirmLeave()).toBe(false)
  ask.mockReturnValue(true)
  fireEvent.keyDown(window, { key: 'Escape' })
  await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull())
})

const creation = {
  title: 'Incidents', sub: '', statuses: [], columns: [], basePath: '/incidents', empty: 'Aucun incident.',
  fields: [{ key: 'title', label: 'Titre' }],
  createLabel: '+ Déclarer un incident', createTitle: 'Déclarer un incident',
  api: { list: () => Promise.resolve([]), create: vi.fn() },
}

it('création commencée : « ← Retour au registre » demande confirmation et garde la saisie', async () => {
  render(<MemoryRouter initialEntries={['/incidents?nouveau=1']}><RecordList config={creation} /></MemoryRouter>)
  await screen.findByRole('heading', { name: 'Déclarer un incident' })
  fireEvent.change(screen.getByLabelText(/^Titre/), { target: { value: 'Imprimante du 3e hors ligne' } })
  fireEvent.click(screen.getByRole('button', { name: '← Retour au registre' }))
  expect(ask).toHaveBeenCalledTimes(1)
  expect(screen.getByLabelText(/^Titre/).value).toBe('Imprimante du 3e hors ligne')
})

it('création sans saisie : « ← Retour au registre » revient sans question', async () => {
  render(<MemoryRouter initialEntries={['/incidents?nouveau=1']}><RecordList config={creation} /></MemoryRouter>)
  await screen.findByRole('heading', { name: 'Déclarer un incident' })
  fireEvent.click(screen.getByRole('button', { name: '← Retour au registre' }))
  await waitFor(() => expect(screen.queryByRole('heading', { name: 'Déclarer un incident' })).toBeNull())
  expect(ask).not.toHaveBeenCalled()
})
