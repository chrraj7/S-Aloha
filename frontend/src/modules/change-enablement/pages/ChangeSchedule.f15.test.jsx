import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'

// Chantier F15, étape 5g (audit du contenu des pages, constats 32 et 33) : calendrier navigable
// par semaines, gels posés sur les semaines qu'ils couvrent, changement dans un gel signalé.
let manager = false
let changes = []
let freezes = []
const schedule = vi.fn(() => Promise.resolve(changes))
const listFreezes = vi.fn(() => Promise.resolve(freezes))
vi.mock('../../../api', () => ({
  getUser: () => ({ role: 'User' }),
  api: { changes: { schedule: (...a) => schedule(...a) }, changeFreezes: { list: (...a) => listFreezes(...a) } },
}))
vi.mock('../../../core/useManagesPerimeter', () => ({ default: () => manager }))

const { default: ChangeSchedule } = await import('./ChangeSchedule')
const local = (y, m, d, h = 0) => new Date(y, m - 1, d, h)
const change = (id, start, extra = {}) => ({ id, reference: `CHG-2026-${String(id).padStart(4, '0')}`, title: `Changement ${id}`, status: 'Scheduled',
  changeType: 'Normal', risk: 'Low', plannedStart: start.toISOString(), plannedEnd: new Date(start.getTime() + 2 * 3600e3).toISOString(),
  ownerDisplayName: 'Owner', conflicts: [], ...extra })

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(local(2026, 12, 2, 10))   // mercredi 2 décembre : la semaine en cours commence le lundi 30 novembre
  manager = false
  changes = []
  freezes = []
})
afterEach(() => { cleanup(); vi.useRealTimers(); vi.clearAllMocks() })

function Where() { const l = useLocation(); return <output data-testid="where">{l.search}</output> }
const at = url => render(<MemoryRouter initialEntries={[url]}><Routes>
  <Route path="/changes/schedule" element={<><ChangeSchedule /><Where /></>} />
</Routes></MemoryRouter>)
const week = label => screen.getByRole('heading', { name: new RegExp('^Semaine du ' + label) }).closest('section')

it('constat 32 : cinq semaines depuis la semaine dernière, lues par fenêtre ; la semaine en cours est marquée', async () => {
  at('/changes/schedule')
  await screen.findByRole('heading', { name: /^Semaine du 23 novembre 2026/ })
  expect(screen.getAllByRole('heading', { name: /^Semaine du / })).toHaveLength(5)
  expect(schedule).toHaveBeenCalledWith(local(2026, 11, 23).toISOString(), local(2026, 12, 28).toISOString())
  expect(listFreezes).toHaveBeenCalledWith(local(2026, 11, 23).toISOString(), local(2026, 12, 28).toISOString())
  expect(within(week('30 novembre 2026')).getByText('En cours')).toBeTruthy()
  expect(screen.getByText('Du 23 novembre 2026 au 27 décembre 2026')).toBeTruthy()
  expect(within(week('7 décembre 2026')).getByText('Aucun changement planifié.')).toBeTruthy()
})

it('constat 32 : on avance et on recule de cinq semaines ; « Semaine en cours » revient au départ', async () => {
  at('/changes/schedule')
  fireEvent.click(await screen.findByRole('button', { name: '5 semaines plus tard →' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('?du=2026-12-28'))
  await waitFor(() => expect(schedule).toHaveBeenLastCalledWith(local(2026, 12, 28).toISOString(), local(2027, 2, 1).toISOString()))
  fireEvent.click(screen.getByRole('button', { name: '← 5 semaines plus tôt' }))
  await waitFor(() => expect(schedule).toHaveBeenLastCalledWith(local(2026, 11, 23).toISOString(), local(2026, 12, 28).toISOString()))
  fireEvent.click(screen.getByRole('button', { name: '5 semaines plus tard →' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('?du=2026-12-28'))
  fireEvent.click(screen.getByRole('button', { name: 'Semaine en cours' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe(''))
})

it('constat 33 : un gel se pose sur les semaines qu’il couvre ; un changement non urgent qui y tombe est signalé, l’urgent non', async () => {
  freezes = [{ id: 1, reason: 'Clôture comptable', start: local(2026, 12, 1).toISOString(), end: local(2026, 12, 3).toISOString() }]
  changes = [
    change(1, local(2026, 12, 2, 9)),
    change(2, local(2026, 12, 2, 14), { changeType: 'Emergency' }),
    change(3, local(2026, 12, 9, 9)),
    // Commencé avant la fenêtre, fini dedans : rangé dans la première semaine.
    change(4, local(2026, 11, 20, 9), { plannedEnd: local(2026, 11, 24, 9).toISOString() }),
  ]
  at('/changes/schedule')
  const current = (await screen.findByRole('link', { name: 'CHG-2026-0001' })).closest('section')
  expect(within(current).getByText(/Gel : Clôture comptable/)).toBeTruthy()
  const frozen = within(current).getByRole('link', { name: 'CHG-2026-0001' }).closest('tr')
  expect(within(frozen).getByText('Dans le gel « Clôture comptable »')).toBeTruthy()
  expect(frozen.className).toBe('is-flagged')
  expect(within(current).getByRole('link', { name: 'CHG-2026-0002' }).closest('tr').textContent).not.toContain('Dans le gel')
  expect(within(week('7 décembre 2026')).queryByText(/Gel :/)).toBeNull()
  expect(within(week('7 décembre 2026')).getByRole('link', { name: 'CHG-2026-0003' }).getAttribute('href')).toBe('/changes/3')
  expect(within(week('23 novembre 2026')).getByRole('link', { name: 'CHG-2026-0004' })).toBeTruthy()
})

it('constat 33 : la gestion des gels est repliée, pour les gestionnaires seulement', async () => {
  at('/changes/schedule')
  await screen.findByRole('heading', { name: /^Semaine du 23 novembre 2026/ })
  expect(screen.queryByText('Gérer les périodes de gel')).toBeNull()
  cleanup()
  manager = true
  const { container } = at('/changes/schedule')
  await screen.findByRole('heading', { name: /^Semaine du 23 novembre 2026/ })
  const details = container.querySelector('details.schedule-freezes')
  expect(details.querySelector('summary').textContent).toBe('Gérer les périodes de gel')
  expect(details.open).toBe(false)
})

it('ORG-12 : les semaines sont celles de l’organisation, le poste étant ailleurs (Nouméa, UTC+11)', async () => {
  const { setOrganisationTimeZone } = await import('../../../core/fields')
  setOrganisationTimeZone('Pacific/Noumea')
  try {
    // Lundi 30 novembre, 23 h 30 à Nouméa : encore dimanche 29 en UTC.
    vi.setSystemTime(new Date('2026-11-30T12:30:00Z'))
    changes = [change(9, new Date('2026-11-29T22:00:00Z'))]   // lundi 30 novembre, 09:00 à Nouméa
    at('/changes/schedule')
    await screen.findByRole('heading', { name: /^Semaine du 23 novembre 2026/ })
    expect(schedule).toHaveBeenCalledWith('2026-11-22T13:00:00.000Z', '2026-12-27T13:00:00.000Z')
    expect(within(week('30 novembre 2026')).getByText('En cours')).toBeTruthy()
    expect(within(week('30 novembre 2026')).getByText('CHG-2026-0009')).toBeTruthy()
  } finally { setOrganisationTimeZone(null) }
})
