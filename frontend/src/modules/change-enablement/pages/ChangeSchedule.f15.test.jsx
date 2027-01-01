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
const change = (id, start, extra = {}) => ({ id, reference: `CHG-2026-${String(id).padStart(4, '0')}`, title: `Changement ${id}`, status: 'Planifié',
  changeType: 'Normal', risk: 'Faible', plannedStart: start.toISOString(), plannedEnd: new Date(start.getTime() + 2 * 3600e3).toISOString(),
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
  fireEvent.click(await screen.findByRole('button', { name: '5 semaines plus tard' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('?du=2026-12-28'))
  await waitFor(() => expect(schedule).toHaveBeenLastCalledWith(local(2026, 12, 28).toISOString(), local(2027, 2, 1).toISOString()))
  fireEvent.click(screen.getByRole('button', { name: '5 semaines plus tôt' }))
  await waitFor(() => expect(schedule).toHaveBeenLastCalledWith(local(2026, 11, 23).toISOString(), local(2026, 12, 28).toISOString()))
  fireEvent.click(screen.getByRole('button', { name: '5 semaines plus tard' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('?du=2026-12-28'))
  fireEvent.click(screen.getByRole('button', { name: 'Semaine en cours' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe(''))
})

it('constat 33 : un gel se pose sur les semaines qu’il couvre ; un changement non urgent qui y tombe est signalé, l’urgent non', async () => {
  freezes = [{ id: 1, reason: 'Clôture comptable', start: local(2026, 12, 1).toISOString(), end: local(2026, 12, 3).toISOString() }]
  changes = [
    change(1, local(2026, 12, 2, 9)),
    change(2, local(2026, 12, 2, 14), { changeType: 'Urgent' }),
    change(3, local(2026, 12, 9, 9)),
    // Commencé avant la fenêtre, fini dedans : rangé dans la première semaine.
    change(4, local(2026, 11, 20, 9), { plannedEnd: local(2026, 11, 24, 9).toISOString() }),
  ]
  at('/changes/schedule?vue=liste')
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
  expect(screen.queryByRole('button', { name: 'Gérer les périodes de gel' })).toBeNull()
  cleanup()
  manager = true
  at('/changes/schedule')
  await screen.findByRole('heading', { name: /^Semaine du 23 novembre 2026/ })
  const toggle = screen.getByRole('button', { name: 'Gérer les périodes de gel' })
  expect(toggle.getAttribute('aria-expanded')).toBe('false')
  expect(screen.queryByLabelText('Motif')).toBeNull()
  fireEvent.click(toggle)
  expect(await screen.findByLabelText('Motif')).toBeTruthy()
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

// Calendrier en trois vues : la grille de jours d'abord, la frise, la liste.
const event = name => screen.findAllByRole('button', { name })
const gel = { id: 1, reason: 'Clôture comptable', start: local(2026, 12, 1).toISOString(), end: local(2026, 12, 3).toISOString() }
const conflict = (ciId, changeId, extra = {}) => ({ ciId, ciReference: 'CI-2026-0007', ciTitle: 'db-sinistres', changeId, changeReference: `CHG-2026-${String(changeId).padStart(4, '0')}`, changeTitle: '', ...extra })
const day = label => screen.getByText(label).closest('li')

it('en grille, un changement figure chaque jour qu’il occupe, et pas celui où il finit à minuit', async () => {
  freezes = [gel]
  changes = [change(1, local(2026, 12, 8, 22), { plannedEnd: local(2026, 12, 10).toISOString() }), change(2, local(2026, 12, 2, 14))]
  at('/changes/schedule')
  expect(await event(/CHG-2026-0001/)).toHaveLength(2)
  expect(within(day('mar. 08/12')).getByText('22:00')).toBeTruthy()
  expect(within(day('mer. 09/12')).getByText('suite')).toBeTruthy()
  expect(within(day('jeu. 10/12')).queryByRole('button')).toBeNull()
  // Les jours gelés le disent, et le jour où le gel finit à minuit n'en est pas.
  expect(day('mar. 01/12').textContent).toContain('en gel : Clôture comptable')
  expect(day('jeu. 03/12').textContent).not.toContain('en gel')
  expect(day('mer. 02/12').getAttribute('aria-current')).toBe('date')
  expect(within(day('mer. 02/12')).getByText('dans un gel')).toBeTruthy()
})

it('les tuiles comptent les cinq semaines et filtrent ; les filtres se gardent dans l’adresse', async () => {
  freezes = [gel]
  changes = [
    change(1, local(2026, 12, 2, 9), { title: 'Réseau', risk: 'Élevé' }),
    change(2, local(2026, 12, 2, 14), { changeType: 'Urgent' }),
    change(3, local(2026, 12, 9, 9), { conflicts: [conflict(7, 4)], cis: [{ id: 7, reference: 'CI-2026-0007', title: 'Téléphonie', hidden: false }] }),
    change(4, local(2026, 12, 9, 10), { conflicts: [conflict(7, 3)], changeType: 'Standard' }),
  ]
  at('/changes/schedule')
  const tile = name => screen.getByRole('button', { name })
  await event(/CHG-2026-0001/)
  expect(tile(/^Planifiés4/).textContent).toContain('2 normaux · 1 standard · 1 urgent')
  fireEvent.click(tile(/^En conflit de CI2/))
  expect(screen.getByTestId('where').textContent).toBe('?filtre=conflits')
  expect(screen.getByText('2 / 4 changements')).toBeTruthy()
  // L'urgent qui traverse un gel n'y est pas compté (CHG-25), il l'est parmi les risques.
  fireEvent.click(tile(/^Dans un gel1/))
  expect(screen.getByText('1 / 4 changements')).toBeTruthy()
  fireEvent.click(tile(/^Risque élevé ou urgent2/))
  expect(screen.getByText('2 / 4 changements')).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Réinitialiser' }))
  expect(screen.getByTestId('where').textContent).toBe('')
  // La recherche lit aussi les CI reliés, sans tenir compte des accents.
  fireEvent.change(screen.getByLabelText('Rechercher un changement'), { target: { value: 'telephonie' } })
  expect(screen.getByText('1 / 4 changements')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Type'), { target: { value: 'Urgent' } })
  expect(screen.getAllByText('Aucun changement ne répond aux filtres.')).toHaveLength(5)
  // Changer de semaines garde les filtres.
  fireEvent.click(screen.getByRole('button', { name: '5 semaines plus tard' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('?q=telephonie&type=Urgent&du=2026-12-28'))
})

it('la frise place chaque changement dans sa semaine et sur les gels ; sans fin, il dure une heure', async () => {
  freezes = [gel]
  changes = [change(1, local(2026, 12, 2), { plannedEnd: local(2026, 12, 4).toISOString() }), change(2, local(2026, 12, 9, 9), { plannedEnd: null })]
  at('/changes/schedule')
  fireEvent.click(await screen.findByRole('button', { name: 'Frise' }))
  expect(screen.getByTestId('where').textContent).toBe('?vue=frise')
  const [row] = await event(/CHG-2026-0001/)
  expect(row.textContent).toContain('Dans un gel')
  const bar = row.querySelector('rect.bar')
  expect(Number.parseFloat(bar.getAttribute('x'))).toBeCloseTo(200 / 7, 3)
  expect(Number.parseFloat(bar.getAttribute('width'))).toBeCloseTo(200 / 7, 3)
  const [short] = await event(/CHG-2026-0002/)
  expect(Number.parseFloat(short.querySelector('rect.bar').getAttribute('width'))).toBe(0.8)   // une heure : la largeur minimale qui se voit
})

it('le détail donne les conflits et les CI, passe au changement en conflit, et rend le focus', async () => {
  changes = [
    change(1, local(2026, 12, 9, 9), { conflicts: [conflict(7, 2), conflict(7, 99), conflict(7, 0, { changeReference: 'Autre périmètre' })],
      cis: [{ id: 7, reference: 'CI-2026-0007', title: 'db-sinistres', hidden: false }, { id: 0, reference: '', title: 'CI d’un autre périmètre', hidden: true }] }),
    change(2, local(2026, 12, 9, 10), { title: 'Purge', conflicts: [conflict(7, 1)], cis: [] }),
  ]
  at('/changes/schedule')
  const [opener] = await event(/CHG-2026-0001/)
  fireEvent.click(opener)
  const panel = screen.getByRole('complementary', { name: 'Détail du changement' })
  expect(document.activeElement).toBe(within(panel).getByRole('button', { name: 'Fermer le détail' }))
  // Il précède les semaines dans la page : sur un cadre étroit, il s'ouvre au-dessus d'elles.
  expect(panel.compareDocumentPosition(opener) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
  expect(within(panel).getByRole('link', { name: 'CI-2026-0007 db-sinistres' }).getAttribute('href')).toBe('/configuration/7')
  expect(within(panel).getByRole('link', { name: 'CI-2026-0007 sur la carte' }).getAttribute('href')).toBe('/configuration/map?ci=7')
  // PER-08 : ni le CI ni le changement d'un autre périmètre ne mènent quelque part.
  expect(within(panel).getByText('CI d’un autre périmètre').closest('a')).toBeNull()
  expect(within(panel).getByRole('link', { name: 'Ouvrir' }).getAttribute('href')).toBe('/changes/99')
  expect(within(within(panel).getByText('Autre périmètre').closest('li')).queryByRole('link')).toBeNull()

  fireEvent.click(within(panel).getByRole('button', { name: 'Voir le détail de CHG-2026-0002' }))
  expect(within(screen.getByRole('complementary', { name: 'Détail du changement' })).getByRole('heading', { name: 'Purge' })).toBeTruthy()
  fireEvent.keyDown(document.activeElement, { key: 'Escape' })
  expect(screen.queryByRole('complementary', { name: 'Détail du changement' })).toBeNull()
  expect(document.activeElement).toBe(opener)
})

it('« Demander un changement » mène à la création du registre', async () => {
  at('/changes/schedule')
  expect(screen.getByRole('link', { name: '+ Demander un changement' }).getAttribute('href')).toBe('/changes?nouveau=1')
  await screen.findByRole('heading', { name: /^Semaine du 23 novembre 2026/ })
})
