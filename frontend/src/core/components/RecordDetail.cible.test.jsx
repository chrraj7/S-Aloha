import React from 'react'
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { setOrganisationTimeZone } from '../fields'

// Chantier F15, étape 6 (audit du contenu des pages, constats 38, 41, 47, 48, 50, 58, 60, 70) : fiche
// cible — étapes en boutons nommés dont la boîte ne demande que leurs champs, « ⋯ Plus », informations
// en lecture par blocs avec « Modifier », colonne de contexte, onglet ouvert d'abord. Configuration
// réelle des incidents.
let record
let role = 'Manager'
let perimeters = []
const update = vi.fn()
const remove = vi.fn(() => Promise.resolve())
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'gest', displayName: 'Manager', role }),
  api: {
    incidents: {
      get: () => Promise.resolve({ ...record }),
      update: (...a) => { update(...a); return Promise.resolve({ ...record, ...a[1] }) },
      transitions: () => Promise.resolve({ New: ['In progress'], 'In progress': ['On hold', 'Resolved'], 'On hold': ['In progress'], Resolved: ['In progress', 'Closed'], Closed: [] }),
      deletion: () => Promise.resolve({ reference: 'INC-2026-0009', title: 'VPN injoignable', impacts: [] }),
      remove: (...a) => remove(...a),
    },
    links: { list: () => Promise.resolve([]) },
    comments: { list: () => Promise.resolve({ comments: [] }) },
    attachments: { list: () => Promise.resolve({ enabled: false, items: [] }) },
  },
}))
vi.mock('../usePerimeters', () => ({ default: () => perimeters, perimeterName: () => '' }))

const { default: RecordDetail } = await import('./RecordDetail')
const { incidentConfig } = await import('../../modules/incident-management/config')

const base = { id: 9, reference: 'INC-2026-0009', title: 'VPN injoignable', description: 'Nothing ne passe', impact: 'Medium', urgency: 'Medium',
  ownerType: 'User', ownerId: 'gest', ownerDisplayName: 'Manager', perimeterId: 1, createdByDisplayName: 'U',
  createdAt: '2026-11-30T08:00:00Z', priority: 'P3', occurredAt: '2026-11-30T07:00:00Z' }
beforeEach(() => { record = { ...base, status: 'In progress' }; role = 'Manager'; perimeters = [] })
afterEach(() => { cleanup(); vi.clearAllMocks() })

const renderAt = (config = incidentConfig, props = {}) => render(<MemoryRouter initialEntries={['/incidents/9']}>
  <Routes><Route path="/incidents/:id" element={<RecordDetail config={config} {...props} />} />
    <Route path="/incidents" element={<p>Register</p>} /></Routes>
</MemoryRouter>)
const dialog = name => screen.findByRole('dialog', { name })

it('constats 38, 47 : « Résoudre… » ne demande que la résolution et son code, et bloque tant qu’ils manquent', async () => {
  renderAt()
  const actions = await screen.findByRole('group', { name: 'Record actions' })
  expect(within(actions).getAllByRole('button').map(b => b.textContent)).toEqual(['Resolve…', 'Put on hold…', 'Escalate…'])
  // Le premier pas qui avance est l'action principale, placée en tête ; la mise en attente, qui arrête, reste en
  // contour ; rien de plus pour le gestionnaire d'un seul périmètre.
  expect(within(actions).getByRole('button', { name: 'Resolve…' }).className).toBe('btn small')
  expect(within(actions).getByRole('button', { name: 'Put on hold…' }).className).toBe('btn small ghost')
  expect(within(actions).queryByText('⋯ More')).toBeNull()
  fireEvent.click(within(actions).getByRole('button', { name: 'Resolve…' }))
  const box = await dialog('Resolve: INC-2026-0009')
  expect(within(box).getByText('In progress → Resolved')).toBeTruthy()
  expect(within(box).queryByLabelText(/^Impact/)).toBeNull()
  expect(within(box).getByText('To fill in: Resolution, Resolution code.')).toBeTruthy()
  expect(within(box).getByRole('button', { name: 'Resolve' }).disabled).toBe(true)
  fireEvent.change(within(box).getByLabelText(/^Resolution(?! code)/), { target: { value: 'Redémarrage du concentrateur' } })
  fireEvent.change(within(box).getByLabelText(/^Resolution code/), { target: { value: 'Fix applied' } })
  fireEvent.click(within(box).getByRole('button', { name: 'Resolve' }))
  await waitFor(() => expect(update).toHaveBeenCalled())
  const [id, dto, opts] = update.mock.calls[0]
  expect(id).toBe(9)
  expect(dto).toMatchObject({ status: 'Resolved', resolution: 'Redémarrage du concentrateur', resolutionCode: 'Fix applied',
    title: 'VPN injoignable', description: 'Nothing ne passe', occurredAt: '2026-11-30T07:00:00Z', perimeterId: null })
  expect(opts).toBeUndefined()
  expect(await screen.findByText('Status: Resolved.')).toBeTruthy()
})

it('constat 38 : « Prendre en charge » exige un responsable ; « Rouvrir » exige son motif', async () => {
  record = { ...base, status: 'New', ownerId: null, ownerType: null, ownerDisplayName: null }
  renderAt()
  fireEvent.click(await screen.findByRole('button', { name: 'Take on…' }))
  const take = await dialog('Take on: INC-2026-0009')
  expect(within(take).getByText('To fill in: Assigned to.')).toBeTruthy()
  fireEvent.keyDown(window, { key: 'Escape' })
  await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull())
  cleanup()
  record = { ...base, status: 'Resolved', resolution: 'Redémarrage', resolutionCode: 'Fix applied' }
  renderAt()
  fireEvent.click(await screen.findByRole('button', { name: 'Reopen…' }))
  const reopen = await dialog('Reopen: INC-2026-0009')
  expect(within(reopen).getByText('To fill in: Reopening reason.')).toBeTruthy()
  expect(within(reopen).queryByLabelText(/^Resolution/)).toBeNull()
})

it('constat 41 : les informations se lisent par blocs ; « Modifier » n’envoie que le bloc, sur l’enregistrement le plus récent', async () => {
  renderAt()
  const description = (await screen.findByRole('heading', { name: 'Description' })).closest('section')
  expect(within(description).getByText('Nothing ne passe')).toBeTruthy()
  // Le titre est celui de la page : il ne se répète pas dans le bloc.
  expect(within(description).queryByText('VPN injoignable')).toBeNull()
  expect(screen.queryByRole('heading', { name: 'Resolution' })).toBeNull()
  expect(screen.queryByLabelText(/^Impact/)).toBeNull()
  fireEvent.click(screen.getByRole('button', { name: 'Edit: Classification' }))
  fireEvent.change(screen.getByLabelText(/^Category/), { target: { value: 'Network' } })
  expect(screen.getByText('Unsaved changes.')).toBeTruthy()
  // Un seul bloc à la fois : les autres n'offrent plus « Modifier » qu'après confirmation.
  record = { ...record, description: 'Nothing ne passe since 9 h' }
  fireEvent.click(screen.getByRole('button', { name: 'Save' }))
  await waitFor(() => expect(update).toHaveBeenCalled())
  expect(update.mock.calls[0][1]).toMatchObject({ category: 'Network', status: 'In progress', description: 'Nothing ne passe' })
  expect(await screen.findByText('Changes saved.')).toBeTruthy()
})

it('constat 39 : quitter un bloc modifié demande confirmation ; annuler garde la saisie', async () => {
  renderAt()
  fireEvent.click(await screen.findByRole('button', { name: 'Edit: Classification' }))
  fireEvent.change(screen.getByLabelText(/^Category/), { target: { value: 'Network' } })
  fireEvent.click(screen.getByRole('button', { name: 'Edit: Description' }))
  let box = await screen.findByRole('alertdialog', { name: 'Discard the changes of this block?' })
  fireEvent.click(within(box).getByRole('button', { name: 'Cancel' }))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
  expect(screen.getByLabelText(/^Category/).value).toBe('Network')
  fireEvent.click(screen.getByRole('button', { name: 'Cancel' }))
  box = await screen.findByRole('alertdialog', { name: 'Discard the changes of this block?' })
  fireEvent.click(within(box).getByRole('button', { name: 'Discard' }))
  await waitFor(() => expect(screen.queryByLabelText(/^Category/)).toBeNull())
  expect(update).not.toHaveBeenCalled()
})

it('constat 48 : la transition forcée est dans « ⋯ Plus », pour l’Admin, avec un motif obligatoire', async () => {
  role = 'Admin'
  renderAt()
  fireEvent.click(await screen.findByText('⋯ More'))
  fireEvent.click(screen.getByRole('button', { name: 'Force a transition…' }))
  const box = await dialog('Force a transition: INC-2026-0009')
  const confirm = within(box).getByRole('button', { name: 'Force the transition' })
  expect(confirm.className).toBe('btn danger')
  expect(within(box).getAllByRole('option').map(o => o.textContent)).toEqual(['—', 'New', 'Closed'])
  fireEvent.change(within(box).getByLabelText('Target status'), { target: { value: 'New' } })
  expect(confirm.disabled).toBe(true)
  fireEvent.change(within(box).getByLabelText(/^Reason for the forced transition/), { target: { value: 'Erreur de saisie' } })
  fireEvent.click(confirm)
  await waitFor(() => expect(update).toHaveBeenCalled())
  expect(update.mock.calls[0][1].status).toBe('New')
  expect(update.mock.calls[0][2]).toEqual({ force: true, reason: 'Erreur de saisie' })
})

it('constat 48 : un gestionnaire n’a ni transition forcée ni suppression ; celui de plusieurs périmètres change le périmètre', async () => {
  perimeters = [{ id: 1, name: 'Siège', role: 'Manager' }, { id: 2, name: 'Usine', role: 'Manager' }]
  renderAt()
  fireEvent.click(await screen.findByText('⋯ More'))
  const more = screen.getByRole('group', { name: 'Other actions' })
  expect(within(more).getAllByRole('button').map(b => b.textContent)).toEqual(['Change perimeter…'])
  fireEvent.click(within(more).getByRole('button', { name: 'Change perimeter…' }))
  const box = await dialog('Change INC-2026-0009 to another perimeter')
  fireEvent.change(within(box).getByRole('combobox'), { target: { value: '2' } })
  fireEvent.click(within(box).getByRole('button', { name: 'Move' }))
  await waitFor(() => expect(update.mock.calls[0][1]).toMatchObject({ perimeterId: 2, status: 'In progress' }))
})

it('SOC-14 : l’Admin supprime depuis « ⋯ Plus », après la boîte de suppression', async () => {
  role = 'Admin'
  renderAt()
  fireEvent.click(await screen.findByText('⋯ More'))
  fireEvent.click(screen.getByRole('button', { name: 'Delete…' }))
  fireEvent.click(await screen.findByRole('button', { name: 'Delete permanently' }))
  await waitFor(() => expect(remove).toHaveBeenCalledWith(9))
  expect(await screen.findByText('Register')).toBeTruthy()
})

it('SOC-15 : un utilisateur lit un incident clos sans pouvoir le modifier', async () => {
  role = 'User'
  record = { ...base, status: 'Closed', resolution: 'Redémarrage', resolutionCode: 'Fix applied' }
  renderAt()
  expect(await screen.findByText('Record closed: only a manager changes it.')).toBeTruthy()
  expect(screen.queryByRole('button', { name: /^Modifier/ })).toBeNull()
  expect(screen.getByText('Redémarrage')).toBeTruthy()
})

it('constat 50 : la colonne de contexte accompagne les informations', async () => {
  renderAt(incidentConfig, { aside: r => <p>Similar cases à {r.reference}</p> })
  const aside = await screen.findByRole('complementary', { name: 'Context' })
  expect(within(aside).getByText('Similar cases à INC-2026-0009')).toBeTruthy()
  expect(aside.parentElement.className).toBe('record-layout has-aside')
})

it('constat 50 : avec la colonne de contexte, les informations se masquent sur un autre onglet', async () => {
  renderAt(incidentConfig, { aside: () => <p>Similar cases</p>, tab: { label: 'Analyse', render: () => <p>L’analyse</p> } })
  const layout = (await screen.findByRole('complementary', { name: 'Context' })).parentElement
  expect(layout.hidden).toBe(false)
  fireEvent.click(screen.getByRole('tab', { name: 'Analyse' }))
  expect(await screen.findByText('L’analyse')).toBeTruthy()
  expect(layout.hidden).toBe(true)
  // Dans un navigateur, la grille de .record-layout.has-aside l'emportait sur hidden : les informations restaient
  // affichées au-dessus de l'onglet. jsdom masque tout élément hidden quel que soit le CSS : la feuille doit donc
  // porter la règle qui rend hidden prioritaire.
  const css = readFileSync(resolve(process.cwd(), 'src/styles.css'), 'utf8')
  expect(css).toMatch(/^\[hidden\] \{ display: none !important; \}$/m)
})

it('constats 58, 60, 70 : la fiche s’ouvre sur l’onglet utile, le premier présent de la liste des préférences', async () => {
  const tabs = [{ label: 'Backlog', render: () => <p>Le backlog</p> }, { label: 'Risks', render: () => <p>Les risques</p> }]
  renderAt({ ...incidentConfig, defaultTab: ['Tableau', 'Backlog'] }, { tab: tabs })
  expect(await screen.findByText('Le backlog')).toBeTruthy()
  expect(screen.getByRole('tab', { name: 'Backlog' }).getAttribute('aria-selected')).toBe('true')
  fireEvent.click(screen.getByRole('tab', { name: 'Information' }))
  expect(screen.queryByText('Le backlog')).toBeNull()
  cleanup()
  // Sans onglet préféré présent : Informations.
  renderAt({ ...incidentConfig, defaultTab: 'Tableau' }, { tab: tabs })
  await screen.findByRole('tab', { name: 'Information' })
  expect(screen.getByRole('tab', { name: 'Information' }).getAttribute('aria-selected')).toBe('true')
})

it('constat 59 : chaque élément de l’en-tête reste d’un seul tenant', async () => {
  // Fuseau de l'organisation réglé : sans lui, le jour de création suivrait celui de la machine (#530).
  setOrganisationTimeZone('Europe/Paris')
  try {
    renderAt({ ...incidentConfig, meta: () => ['Validated by Chef on 01/12/2026 10:00', 'Budget 60,000 €'] })
    await screen.findByRole('heading', { name: 'INC-2026-0009 — VPN injoignable' })
    const items = [...document.querySelectorAll('.page-sub .meta-item')].map(e => e.textContent)
    expect(items).toEqual(['Created by U on 30/11/2026', 'Validated by Chef on 01/12/2026 10:00', 'Budget 60,000 €'])
  } finally {
    setOrganisationTimeZone(null)
  }
})

it('constat 90 : les onglets de la fiche suivent le motif ARIA, panneau relié, flèches du clavier', async () => {
  renderAt()
  const infos = await screen.findByRole('tab', { name: 'Information' })
  expect(screen.getByRole('tabpanel', { name: 'Information' }).id).toBe(infos.getAttribute('aria-controls'))
  fireEvent.keyDown(infos, { key: 'ArrowRight' })
  const links = screen.getByRole('tab', { name: 'Links' })
  expect(links.getAttribute('aria-selected')).toBe('true')
  expect(document.activeElement).toBe(links)
  expect(screen.getByRole('tabpanel', { name: 'Links' })).toBeTruthy()
})

