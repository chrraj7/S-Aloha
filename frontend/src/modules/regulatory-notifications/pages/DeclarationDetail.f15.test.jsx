import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// Chantier F15, étape 6c (audit du contenu des pages, constats 63 à 66) : fiche d'une déclaration —
// temps restant dans l'en-tête, frise des étapes légales, « Marquer comme envoyée » avec la date
// proposée et l'aperçu du contenu figé, rubriques à compléter qui mènent à leur champ.
const NOW = new Date('2026-12-01T09:00:00Z')
const hours = h => new Date(NOW.getTime() + h * 3600e3).toISOString()
let record
const update = vi.fn()
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'gest', displayName: 'Gestionnaire', role: 'Manager' }),
  api: {
    regulatoryNotifications: {
      get: () => Promise.resolve({ ...record }),
      update: (...a) => { update(...a); return Promise.resolve({ ...record, ...a[1] }) },
      transitions: () => Promise.resolve({ 'À déclarer': ['Alerte précoce envoyée', 'Non requise'], 'Alerte précoce envoyée': ['Notification envoyée'] }),
    },
    links: { list: () => Promise.resolve([]) },
    comments: { list: () => Promise.resolve({ comments: [] }) },
    attachments: { list: () => Promise.resolve({ enabled: false, items: [] }) },
  },
}))
vi.mock('../../../core/usePerimeters', () => ({ default: () => [], perimeterName: () => '' }))

const { default: DeclarationDetail, Countdown } = await import('./DeclarationDetail')
const nis2 = () => ({
  id: 3, reference: 'DRG-2026-0003', title: 'NIS 2 — INC-2026-0040', status: 'À déclarer', regime: 'NIS 2', authority: 'ANSSI',
  incidentId: 40, incidentReference: 'INC-2026-0040', incidentTitle: 'Rançongiciel', perimeterId: 1, createdByDisplayName: 'Tafarina',
  createdAt: hours(-10), awareAt: hours(-10), summary: 'Chiffrement de serveurs', impact: null, measuresTaken: null,
  suspectedMalicious: null, crossBorderImpact: null, severity: null, missingRubrics: ['Malveillance supposée', 'Gravité'],
  steps: [
    { step: 'Alerte précoce', dueAt: hours(14), sentAt: null, late: false },
    { step: 'Notification', dueAt: hours(62), sentAt: null, late: false },
    { step: 'Rapport final', dueAt: hours(62 + 720), sentAt: null, late: false },
  ],
  sentVersions: [], nextStep: 'Alerte précoce', nextDueAt: hours(14),
})
beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(NOW)
  record = nis2()
  Element.prototype.scrollIntoView = vi.fn()
})
afterEach(() => { cleanup(); vi.useRealTimers(); vi.clearAllMocks() })
const page = () => render(<MemoryRouter initialEntries={['/regulatory-notifications/3']}>
  <Routes><Route path="/regulatory-notifications/:id" element={<DeclarationDetail />} /></Routes>
</MemoryRouter>)

it('constat 65 : le temps restant avant l’échéance, en ambre sous 6 h, en rouge une fois dépassée', () => {
  const r = { nextStep: 'Notification', authority: 'ANSSI' }
  const { container, rerender } = render(<Countdown r={{ ...r, nextDueAt: hours(21 + 14 / 60) }} />)
  expect(container.textContent).toContain('Notification à ANSSI : reste 21 h 14')
  expect(container.firstChild.className.trim()).toBe('countdown')
  rerender(<Countdown r={{ ...r, nextDueAt: hours(5) }} />)
  expect(container.firstChild.className).toBe('countdown is-soon')
  rerender(<Countdown r={{ ...r, nextDueAt: hours(-2) }} />)
  expect(container.textContent).toContain('échéance dépassée de 2 h 00')
  expect(container.firstChild.className).toBe('countdown is-late')
  rerender(<Countdown r={{ ...r, nextDueAt: hours(50) }} />)
  expect(container.textContent).toContain('reste 2 j 2 h')
})

it('constats 64, 66 : la frise sous l’en-tête ; seule l’étape permise propose « Marquer comme envoyée… »', async () => {
  page()
  const steps = (await screen.findByRole('heading', { name: 'Étapes légales' })).closest('section')
  const items = within(steps).getAllByRole('listitem')
  expect(items.map(li => li.querySelector('b').textContent)).toEqual(['Alerte précoce', 'Notification', 'Rapport final'])
  expect(within(items[0]).getByText('À envoyer')).toBeTruthy()
  expect(items[0].textContent).toContain('reste 14 h 00')
  expect(within(steps).getAllByRole('button', { name: 'Marquer comme envoyée…' })).toHaveLength(1)
  expect(within(items[0]).getByRole('button', { name: 'Marquer comme envoyée…' })).toBeTruthy()
  // Le temps restant, dans l'en-tête de la fiche.
  expect(document.querySelector('.countdown').textContent).toContain('Alerte précoce à ANSSI : reste 14 h 00')
  // Constat 63 : plus de renvoi à un « onglet Détails » qui n'existe pas.
  expect(document.body.textContent).not.toContain('onglet Détails')
})

it('constat 66 : « Marquer comme envoyée » propose la date, montre le contenu figé et ce qui manque encore', async () => {
  page()
  fireEvent.click(await screen.findByRole('button', { name: 'Marquer comme envoyée…' }))
  const box = await screen.findByRole('dialog', { name: 'Marquer l’alerte précoce envoyée : DRG-2026-0003' })
  const sent = within(box).getByLabelText(/^Alerte précoce envoyée le/)
  const d = new Date(NOW)
  expect(sent.value).toBe(`${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}T${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`)
  // Une seule saisie : la date ; le contenu se lit, figé à l'envoi.
  expect(within(box).queryByLabelText(/^Résumé/)).toBeNull()
  expect(within(box).getByText(/Contenu qui sera figé à cet envoi/)).toBeTruthy()
  expect(within(box).getByText('Chiffrement de serveurs')).toBeTruthy()
  expect(within(box).getByText('À compléter d’abord dans la fiche : Cause supposée malveillante, Effets transfrontières.')).toBeTruthy()
  expect(within(box).getByRole('button', { name: 'Marquer l’alerte précoce envoyée' }).disabled).toBe(true)
})

it('constat 66 : le contenu complet, l’envoi se marque avec sa date et fait passer l’étape', async () => {
  record = { ...nis2(), suspectedMalicious: true, crossBorderImpact: false }
  page()
  fireEvent.click(await screen.findByRole('button', { name: 'Marquer comme envoyée…' }))
  const box = await screen.findByRole('dialog', { name: 'Marquer l’alerte précoce envoyée : DRG-2026-0003' })
  fireEvent.click(within(box).getByRole('button', { name: 'Marquer l’alerte précoce envoyée' }))
  await waitFor(() => expect(update).toHaveBeenCalled())
  const dto = update.mock.calls[0][1]
  expect(dto.status).toBe('Alerte précoce envoyée')
  expect(new Date(dto.earlyWarningSentAt).getTime()).toBe(Math.floor(NOW.getTime() / 60000) * 60000)
  expect(dto).toMatchObject({ incidentId: 40, regime: 'NIS 2', summary: 'Chiffrement de serveurs', suspectedMalicious: true })
})

it('constat 63 : chaque rubrique manquante ouvre le bloc Contenu sur son champ', async () => {
  page()
  const rubrics = (await screen.findByText(/Contenu attendu \(NIS 2\)/)).closest('section')
  fireEvent.click(within(rubrics).getByRole('button', { name: 'Gravité' }))
  const field = await screen.findByLabelText(/^Gravité/)
  await waitFor(() => expect(document.activeElement).toBe(field))
  expect(screen.getByRole('button', { name: 'Enregistrer' })).toBeTruthy()
})
