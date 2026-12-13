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
  getUser: () => ({ username: 'gest', displayName: 'Manager', role: 'Manager' }),
  api: {
    regulatoryNotifications: {
      get: () => Promise.resolve({ ...record }),
      update: (...a) => { update(...a); return Promise.resolve({ ...record, ...a[1] }) },
      transitions: () => Promise.resolve({ 'To declare': ['Early warning sent', 'Not required'], 'Early warning sent': ['Notification sent'], 'Notification sent': ['Final report sent'] }),
    },
    links: { list: () => Promise.resolve([]) },
    comments: { list: () => Promise.resolve({ comments: [] }) },
    attachments: { list: () => Promise.resolve({ enabled: false, items: [] }) },
  },
}))
vi.mock('../../../core/usePerimeters', () => ({ default: () => [], perimeterName: () => '' }))

const { default: DeclarationDetail, Countdown } = await import('./DeclarationDetail')
const nis2 = () => ({
  id: 3, reference: 'DRG-2026-0003', title: 'NIS 2 — INC-2026-0040', status: 'To declare', regime: 'NIS 2', authority: 'ANSSI',
  incidentId: 40, incidentReference: 'INC-2026-0040', incidentTitle: 'Rançongiciel', perimeterId: 1, createdByDisplayName: 'S-Aloha',
  createdAt: hours(-10), awareAt: hours(-10), summary: 'Encryption de serveurs', impact: null, measuresTaken: null,
  suspectedMalicious: null, crossBorderImpact: null, severity: null, missingRubrics: ['Suspected malicious act', 'Severity'],
  steps: [
    { step: 'Early warning', dueAt: hours(14), sentAt: null, late: false },
    { step: 'Notification', dueAt: hours(62), sentAt: null, late: false },
    { step: 'Final report', dueAt: hours(62 + 720), sentAt: null, late: false },
  ],
  sentVersions: [], nextStep: 'Early warning', nextDueAt: hours(14),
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
  expect(container.textContent).toContain('Notification to ANSSI: remaining 21 h 14')
  expect(container.firstChild.className.trim()).toBe('countdown')
  rerender(<Countdown r={{ ...r, nextDueAt: hours(5) }} />)
  expect(container.firstChild.className).toBe('countdown is-soon')
  rerender(<Countdown r={{ ...r, nextDueAt: hours(-2) }} />)
  expect(container.textContent).toContain('deadline passed by 2 h 00')
  expect(container.firstChild.className).toBe('countdown is-late')
  rerender(<Countdown r={{ ...r, nextDueAt: hours(50) }} />)
  expect(container.textContent).toContain('remaining 2 j 2 h')
})

it('constats 64, 66 : la frise sous l’en-tête ; seule l’étape permise propose « Marquer comme envoyée… »', async () => {
  page()
  const steps = (await screen.findByRole('heading', { name: 'Legal steps' })).closest('section')
  const items = within(steps).getAllByRole('listitem')
  expect(items.map(li => li.querySelector('b').textContent)).toEqual(['Early warning', 'Notification', 'Final report'])
  expect(within(items[0]).getByText('To send')).toBeTruthy()
  expect(items[0].textContent).toContain('remaining 14 h 00')
  expect(within(steps).getAllByRole('button', { name: 'Mark as sent…' })).toHaveLength(1)
  expect(within(items[0]).getByRole('button', { name: 'Mark as sent…' })).toBeTruthy()
  // Le temps restant, dans l'en-tête de la fiche.
  expect(document.querySelector('.countdown').textContent).toContain('Early warning to ANSSI: remaining 14 h 00')
  // Constat 63 : plus de renvoi à un « onglet Détails » qui n'existe pas.
  expect(document.body.textContent).not.toContain('onglet Detailss')
})

it('édition anglaise : l’étape « Final report » de l’API propose aussi « Marquer comme envoyée… »', async () => {
  record = { ...nis2(), status: 'Notification sent', nextStep: 'Final report', nextDueAt: hours(62 + 720),
    steps: [
      { step: 'Early warning', dueAt: hours(-4), sentAt: hours(-6), late: false },
      { step: 'Notification', dueAt: hours(-2), sentAt: hours(-3), late: false },
      { step: 'Final report', dueAt: hours(62 + 720), sentAt: null, late: false },
    ] }
  page()
  const steps = (await screen.findByRole('heading', { name: 'Legal steps' })).closest('section')
  const items = within(steps).getAllByRole('listitem')
  expect(within(items[2]).getByRole('button', { name: 'Mark as sent…' })).toBeTruthy()
})

it('constat 66 : « Marquer comme envoyée » propose la date, montre le contenu figé et ce qui manque encore', async () => {
  page()
  fireEvent.click(await screen.findByRole('button', { name: 'Mark as sent…' }))
  const box = await screen.findByRole('dialog', { name: 'Mark the early warning sent: DRG-2026-0003' })
  const sent = within(box).getByLabelText(/^Early warning sent on/)
  const d = new Date(NOW)
  expect(sent.value).toBe(`${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}T${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`)
  // Une seule saisie : la date ; le contenu se lit, figé à l'envoi.
  expect(within(box).queryByLabelText(/^Summary/)).toBeNull()
  expect(within(box).getByText(/Content that will be frozen at this submission/)).toBeTruthy()
  expect(within(box).getByText('Encryption de serveurs')).toBeTruthy()
  expect(within(box).getByText('To complete first in the record: Suspected malicious cause, Cross-border effects.')).toBeTruthy()
  expect(within(box).getByRole('button', { name: 'Mark the early warning sent' }).disabled).toBe(true)
})

it('constat 66 : le contenu complet, l’envoi se marque avec sa date et fait passer l’étape', async () => {
  record = { ...nis2(), suspectedMalicious: true, crossBorderImpact: false }
  page()
  fireEvent.click(await screen.findByRole('button', { name: 'Mark as sent…' }))
  const box = await screen.findByRole('dialog', { name: 'Mark the early warning sent: DRG-2026-0003' })
  fireEvent.click(within(box).getByRole('button', { name: 'Mark the early warning sent' }))
  await waitFor(() => expect(update).toHaveBeenCalled())
  const dto = update.mock.calls[0][1]
  expect(dto.status).toBe('Early warning sent')
  expect(new Date(dto.earlyWarningSentAt).getTime()).toBe(Math.floor(NOW.getTime() / 60000) * 60000)
  expect(dto).toMatchObject({ incidentId: 40, regime: 'NIS 2', summary: 'Encryption de serveurs', suspectedMalicious: true })
})

it('constat 63 : chaque rubrique manquante ouvre le bloc Contenu sur son champ', async () => {
  page()
  const rubrics = (await screen.findByText(/Expected content \(NIS 2\)/)).closest('section')
  fireEvent.click(within(rubrics).getByRole('button', { name: 'Severity' }))
  const field = await screen.findByLabelText(/^Severity/)
  await waitFor(() => expect(document.activeElement).toBe(field))
  expect(screen.getByRole('button', { name: 'Save' })).toBeTruthy()
})
