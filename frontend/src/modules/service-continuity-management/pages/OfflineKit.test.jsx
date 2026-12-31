import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

const reminder = 'À conserver hors du système d\'information, en lieu sûr.'
const source = { publisher: 'ANSSI', title: 'Préparer la remédiation', collection: 'Cyberattaques et remédiation', version: 'version 1.0, janvier 2026',
  licence: 'Licence Ouverte / Open Licence 2.0 (Etalab)', url: 'https://cyber.gouv.fr/x', notice: 'Cette reprise n\'engage pas l\'ANSSI.' }
let last = { producedAt: '2027-01-10T09:00:00Z', producedBy: 'Hery Rakoto', ageDays: 95, maxDays: 90, overdue: true }
const offlineKit = vi.fn(() => Promise.resolve({ last, reminder }))
const offlineKitArchive = vi.fn(() => Promise.resolve())
const offlineKitContent = vi.fn(() => Promise.resolve({
  perimeter: 'Siège', producedAt: '2027-04-15T08:00:00Z', producedBy: 'Hery Rakoto', reminder, source, preparationHolder: 'Organisation', notesIncluded: false,
  services: [{ reference: 'SVC-2027-0001', title: 'Messagerie', criticality: 'Élevée', rtoHours: 4, rpoHours: 1, owner: 'Lova', estimatedHours: 3, cycle: [],
    items: [{ wave: 1, reference: 'CI-2027-0003', title: 'srv-mail', ciType: 'Serveur', rebuildHours: 2, recoverySite: 'Site B', procedure: 'KB-2027-0007', owner: 'Tiana' }] }],
  procedures: [{ reference: 'KB-2027-0007', title: 'Reconstruire le serveur', content: '1. Restaurer la base.' }],
  points: [{ reference: 'IX.a', theme: 'Les indispensables techniques', title: 'Médias d\'installation', description: '', origin: 'Guide de l\'ANSSI', state: 'Prêt', reason: null, owner: 'Lova', articles: ['KB-2027-0009'], note: null }],
  preparationArticles: [],
}))
vi.mock('../../../api', () => ({ api: { continuity: { offlineKit: (...a) => offlineKit(...a), offlineKitArchive: (...a) => offlineKitArchive(...a), offlineKitContent: (...a) => offlineKitContent(...a) } } }))

import OfflineKit from './OfflineKit'

afterEach(() => { cleanup(); offlineKit.mockClear(); offlineKitArchive.mockClear(); offlineKitContent.mockClear() })
const show = () => render(<MemoryRouter initialEntries={['/continuity/offline-kit?perimeter=3']}><OfflineKit /></MemoryRouter>)

it('SCM-42 : l\'âge du dernier dossier, le rappel de le garder hors ligne, et l\'archive', async () => {
  show()
  expect(await screen.findByText(reminder)).toBeTruthy()
  expect(screen.getByText(/il y a 95 jours\./)).toBeTruthy()
  expect(screen.getByText('Au-delà de 90 jours : à produire de nouveau.')).toBeTruthy()
  last = { producedAt: '2027-04-15T08:00:00Z', producedBy: 'Hery Rakoto', ageDays: 0, maxDays: 90, overdue: false }
  fireEvent.click(screen.getByRole('button', { name: 'Télécharger l’archive' }))
  await waitFor(() => expect(offlineKitArchive).toHaveBeenCalledWith('3'))
  expect(await screen.findByText(/cette production est tracée/)).toBeTruthy()
  expect(screen.queryByText(/à produire de nouveau/)).toBeNull()
  // Produit le jour même : « aujourd’hui », pas « il y a 0 jour(s) ».
  expect(await screen.findByText(/par Hery Rakoto, aujourd’hui\./)).toBeTruthy()
})

it('SCM-42 : le dossier à imprimer — plan, procédure, points de préparation, source', async () => {
  show()
  fireEvent.click(await screen.findByRole('button', { name: 'Préparer l’impression' }))
  expect(await screen.findByText('SVC-2027-0001 · Messagerie')).toBeTruthy()
  expect(screen.getByText('CI-2027-0003 srv-mail')).toBeTruthy()
  expect(screen.getByText('1. Restaurer la base.')).toBeTruthy()
  expect(screen.getByText('Points de préparation, tenus sur « Organisation »')).toBeTruthy()
  expect(screen.queryByText('Mention')).toBeNull()
  expect(screen.getByText(/n'engage pas l'ANSSI/)).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Imprimer' })).toBeTruthy()
  // #801 : les durées s'écrivent comme au plan d'exécution et au rapport, « 3 h », jamais « 3,0 h ».
  expect(screen.getByText(/durée estimée : 3 h/)).toBeTruthy()
  expect(screen.getByRole('cell', { name: '2 h' })).toBeTruthy()
  expect(screen.queryByText(/\d,0 h/)).toBeNull()
})

it('#929 : un cycle de dépendances partage une vague, signalée, et le reste du plan suit', async () => {
  offlineKitContent.mockImplementationOnce(async () => {
    const kit = await offlineKitContent.getMockImplementation()()
    const ci = (wave, reference, title, inCycle) => ({ wave, reference, title, ciType: 'Serveur', rebuildHours: null, recoverySite: null, procedure: null, owner: 'Tiana', inCycle })
    return { ...kit, services: [{ ...kit.services[0], estimatedHours: null, cycle: ['CI-2027-0004 srv-a', 'CI-2027-0005 srv-b'],
      items: [ci(1, 'CI-2027-0004', 'srv-a', true), ci(1, 'CI-2027-0005', 'srv-b', true), ci(2, 'CI-2027-0003', 'srv-mail', false)] }] }
  })
  show()
  fireEvent.click(await screen.findByRole('button', { name: 'Préparer l’impression' }))
  expect(await screen.findByText('Cycle de dépendances : CI-2027-0004 srv-a, CI-2027-0005 srv-b partagent la vague 1, sans ordre entre eux.')).toBeTruthy()
  expect(screen.getAllByRole('cell', { name: '1 (cycle)' })).toHaveLength(2)
  expect(screen.getByText('CI-2027-0003 srv-mail')).toBeTruthy()
})

it('#828 : un service sans cible écrit « — » sans unité', async () => {
  offlineKitContent.mockImplementationOnce(async () => {
    const kit = await offlineKitContent.getMockImplementation()()
    return { ...kit, services: [{ ...kit.services[0], rtoHours: null, rpoHours: null }] }
  })
  show()
  fireEvent.click(await screen.findByRole('button', { name: 'Préparer l’impression' }))
  expect(await screen.findByText(/RTO cible : — · RPO cible : — ·/)).toBeTruthy()
  expect(screen.queryByText(/— h/)).toBeNull()
})

it('#828 : les cibles se lisent comme les durées, « 4 h »', async () => {
  show()
  fireEvent.click(await screen.findByRole('button', { name: 'Préparer l’impression' }))
  expect(await screen.findByText(/RTO cible : 4 h · RPO cible : 1 h ·/)).toBeTruthy()
})

it('SCM-42 : jamais produit, et le refus de l\'API se lit', async () => {
  last = { producedAt: null, producedBy: null, ageDays: null, maxDays: 90, overdue: false }
  offlineKitArchive.mockImplementationOnce(() => Promise.reject(new Error('Accès réservé')))
  show()
  expect(await screen.findByText('Aucun dossier n’a encore été produit pour ce périmètre.')).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Télécharger l’archive' }))
  expect((await screen.findByRole('alert')).textContent).toBe('Accès réservé')
})
