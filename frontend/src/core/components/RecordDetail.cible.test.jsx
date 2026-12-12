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
  getUser: () => ({ username: 'gest', displayName: 'Gestionnaire', role }),
  api: {
    incidents: {
      get: () => Promise.resolve({ ...record }),
      update: (...a) => { update(...a); return Promise.resolve({ ...record, ...a[1] }) },
      transitions: () => Promise.resolve({ Nouveau: ['En cours'], 'En cours': ['En attente', 'Résolu'], 'En attente': ['En cours'], Résolu: ['En cours', 'Clos'], Clos: [] }),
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

const base = { id: 9, reference: 'INC-2026-0009', title: 'VPN injoignable', description: 'Rien ne passe', impact: 'Moyen', urgency: 'Moyenne',
  ownerType: 'User', ownerId: 'gest', ownerDisplayName: 'Gestionnaire', perimeterId: 1, createdByDisplayName: 'U',
  createdAt: '2026-11-30T08:00:00Z', priority: 'P3', occurredAt: '2026-11-30T07:00:00Z' }
beforeEach(() => { record = { ...base, status: 'En cours' }; role = 'Manager'; perimeters = [] })
afterEach(() => { cleanup(); vi.clearAllMocks() })

const renderAt = (config = incidentConfig, props = {}) => render(<MemoryRouter initialEntries={['/incidents/9']}>
  <Routes><Route path="/incidents/:id" element={<RecordDetail config={config} {...props} />} />
    <Route path="/incidents" element={<p>Registre</p>} /></Routes>
</MemoryRouter>)
const dialog = name => screen.findByRole('dialog', { name })

it('constats 38, 47 : « Résoudre… » ne demande que la résolution et son code, et bloque tant qu’ils manquent', async () => {
  renderAt()
  const actions = await screen.findByRole('group', { name: 'Actions de la fiche' })
  expect(within(actions).getAllByRole('button').map(b => b.textContent)).toEqual(['Résoudre…', 'Mettre en attente…', 'Escalader…'])
  // Le premier pas qui avance est l'action principale, placée en tête ; la mise en attente, qui arrête, reste en
  // contour ; rien de plus pour le gestionnaire d'un seul périmètre.
  expect(within(actions).getByRole('button', { name: 'Résoudre…' }).className).toBe('btn small')
  expect(within(actions).getByRole('button', { name: 'Mettre en attente…' }).className).toBe('btn small ghost')
  expect(within(actions).queryByText('⋯ Plus')).toBeNull()
  fireEvent.click(within(actions).getByRole('button', { name: 'Résoudre…' }))
  const box = await dialog('Résoudre : INC-2026-0009')
  expect(within(box).getByText('En cours → Résolu')).toBeTruthy()
  expect(within(box).queryByLabelText(/^Impact/)).toBeNull()
  expect(within(box).getByText('À renseigner : Résolution, Code de résolution.')).toBeTruthy()
  expect(within(box).getByRole('button', { name: 'Résoudre' }).disabled).toBe(true)
  fireEvent.change(within(box).getByLabelText(/^Résolution/), { target: { value: 'Redémarrage du concentrateur' } })
  fireEvent.change(within(box).getByLabelText(/^Code de résolution/), { target: { value: 'Correctif appliqué' } })
  fireEvent.click(within(box).getByRole('button', { name: 'Résoudre' }))
  await waitFor(() => expect(update).toHaveBeenCalled())
  const [id, dto, opts] = update.mock.calls[0]
  expect(id).toBe(9)
  expect(dto).toMatchObject({ status: 'Résolu', resolution: 'Redémarrage du concentrateur', resolutionCode: 'Correctif appliqué',
    title: 'VPN injoignable', description: 'Rien ne passe', occurredAt: '2026-11-30T07:00:00Z', perimeterId: null })
  expect(opts).toBeUndefined()
  expect(await screen.findByText('Statut : Résolu.')).toBeTruthy()
})

it('constat 38 : « Prendre en charge » exige un responsable ; « Rouvrir » exige son motif', async () => {
  record = { ...base, status: 'Nouveau', ownerId: null, ownerType: null, ownerDisplayName: null }
  renderAt()
  fireEvent.click(await screen.findByRole('button', { name: 'Prendre en charge…' }))
  const take = await dialog('Prendre en charge : INC-2026-0009')
  expect(within(take).getByText('À renseigner : Assigné à.')).toBeTruthy()
  fireEvent.keyDown(window, { key: 'Escape' })
  await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull())
  cleanup()
  record = { ...base, status: 'Résolu', resolution: 'Redémarrage', resolutionCode: 'Correctif appliqué' }
  renderAt()
  fireEvent.click(await screen.findByRole('button', { name: 'Rouvrir…' }))
  const reopen = await dialog('Rouvrir : INC-2026-0009')
  expect(within(reopen).getByText('À renseigner : Motif de réouverture.')).toBeTruthy()
  expect(within(reopen).queryByLabelText(/^Résolution/)).toBeNull()
})

it('constat 41 : les informations se lisent par blocs ; « Modifier » n’envoie que le bloc, sur l’enregistrement le plus récent', async () => {
  renderAt()
  const description = (await screen.findByRole('heading', { name: 'Description' })).closest('section')
  expect(within(description).getByText('Rien ne passe')).toBeTruthy()
  // Le titre est celui de la page : il ne se répète pas dans le bloc.
  expect(within(description).queryByText('VPN injoignable')).toBeNull()
  expect(screen.queryByRole('heading', { name: 'Résolution' })).toBeNull()
  expect(screen.queryByLabelText(/^Impact/)).toBeNull()
  fireEvent.click(screen.getByRole('button', { name: 'Modifier : Classification' }))
  fireEvent.change(screen.getByLabelText(/^Catégorie/), { target: { value: 'Réseau' } })
  expect(screen.getByText('Modifications non enregistrées.')).toBeTruthy()
  // Un seul bloc à la fois : les autres n'offrent plus « Modifier » qu'après confirmation.
  record = { ...record, description: 'Rien ne passe depuis 9 h' }
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
  await waitFor(() => expect(update).toHaveBeenCalled())
  expect(update.mock.calls[0][1]).toMatchObject({ category: 'Réseau', status: 'En cours', description: 'Rien ne passe' })
  expect(await screen.findByText('Modifications enregistrées.')).toBeTruthy()
})

it('constat 39 : quitter un bloc modifié demande confirmation ; annuler garde la saisie', async () => {
  renderAt()
  fireEvent.click(await screen.findByRole('button', { name: 'Modifier : Classification' }))
  fireEvent.change(screen.getByLabelText(/^Catégorie/), { target: { value: 'Réseau' } })
  fireEvent.click(screen.getByRole('button', { name: 'Modifier : Description' }))
  let box = await screen.findByRole('alertdialog', { name: 'Abandonner les modifications du bloc ?' })
  fireEvent.click(within(box).getByRole('button', { name: 'Annuler' }))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
  expect(screen.getByLabelText(/^Catégorie/).value).toBe('Réseau')
  fireEvent.click(screen.getByRole('button', { name: 'Annuler' }))
  box = await screen.findByRole('alertdialog', { name: 'Abandonner les modifications du bloc ?' })
  fireEvent.click(within(box).getByRole('button', { name: 'Abandonner' }))
  await waitFor(() => expect(screen.queryByLabelText(/^Catégorie/)).toBeNull())
  expect(update).not.toHaveBeenCalled()
})

it('constat 48 : la transition forcée est dans « ⋯ Plus », pour l’Admin, avec un motif obligatoire', async () => {
  role = 'Admin'
  renderAt()
  fireEvent.click(await screen.findByText('⋯ Plus'))
  fireEvent.click(screen.getByRole('button', { name: 'Forcer une transition…' }))
  const box = await dialog('Forcer une transition : INC-2026-0009')
  const confirm = within(box).getByRole('button', { name: 'Forcer la transition' })
  expect(confirm.className).toBe('btn danger')
  expect(within(box).getAllByRole('option').map(o => o.textContent)).toEqual(['—', 'Nouveau', 'Clos'])
  fireEvent.change(within(box).getByLabelText('Statut d’arrivée'), { target: { value: 'Nouveau' } })
  expect(confirm.disabled).toBe(true)
  fireEvent.change(within(box).getByLabelText(/^Motif de la transition forcée/), { target: { value: 'Erreur de saisie' } })
  fireEvent.click(confirm)
  await waitFor(() => expect(update).toHaveBeenCalled())
  expect(update.mock.calls[0][1].status).toBe('Nouveau')
  expect(update.mock.calls[0][2]).toEqual({ force: true, reason: 'Erreur de saisie' })
})

it('constat 48 : un gestionnaire n’a ni transition forcée ni suppression ; celui de plusieurs périmètres change le périmètre', async () => {
  perimeters = [{ id: 1, name: 'Siège', role: 'Manager' }, { id: 2, name: 'Usine', role: 'Manager' }]
  renderAt()
  fireEvent.click(await screen.findByText('⋯ Plus'))
  const more = screen.getByRole('group', { name: 'Autres actions' })
  expect(within(more).getAllByRole('button').map(b => b.textContent)).toEqual(['Changer de périmètre…'])
  fireEvent.click(within(more).getByRole('button', { name: 'Changer de périmètre…' }))
  const box = await dialog('Changer INC-2026-0009 de périmètre')
  fireEvent.change(within(box).getByRole('combobox'), { target: { value: '2' } })
  fireEvent.click(within(box).getByRole('button', { name: 'Déplacer' }))
  await waitFor(() => expect(update.mock.calls[0][1]).toMatchObject({ perimeterId: 2, status: 'En cours' }))
})

it('SOC-14 : l’Admin supprime depuis « ⋯ Plus », après la boîte de suppression', async () => {
  role = 'Admin'
  renderAt()
  fireEvent.click(await screen.findByText('⋯ Plus'))
  fireEvent.click(screen.getByRole('button', { name: 'Supprimer…' }))
  fireEvent.click(await screen.findByRole('button', { name: 'Supprimer définitivement' }))
  await waitFor(() => expect(remove).toHaveBeenCalledWith(9))
  expect(await screen.findByText('Registre')).toBeTruthy()
})

it('SOC-15 : un utilisateur lit un incident clos sans pouvoir le modifier', async () => {
  role = 'User'
  record = { ...base, status: 'Clos', resolution: 'Redémarrage', resolutionCode: 'Correctif appliqué' }
  renderAt()
  expect(await screen.findByText('Enregistrement clos : seul un gestionnaire le modifie.')).toBeTruthy()
  expect(screen.queryByRole('button', { name: /^Modifier/ })).toBeNull()
  expect(screen.getByText('Redémarrage')).toBeTruthy()
})

it('constat 50 : la colonne de contexte accompagne les informations', async () => {
  renderAt(incidentConfig, { aside: r => <p>Cas similaires à {r.reference}</p> })
  const aside = await screen.findByRole('complementary', { name: 'Contexte' })
  expect(within(aside).getByText('Cas similaires à INC-2026-0009')).toBeTruthy()
  expect(aside.parentElement.className).toBe('record-layout has-aside')
})

it('constat 50 : avec la colonne de contexte, les informations se masquent sur un autre onglet', async () => {
  renderAt(incidentConfig, { aside: () => <p>Cas similaires</p>, tab: { label: 'Analyse', render: () => <p>L’analyse</p> } })
  const layout = (await screen.findByRole('complementary', { name: 'Contexte' })).parentElement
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
  const tabs = [{ label: 'Backlog', render: () => <p>Le backlog</p> }, { label: 'Risques', render: () => <p>Les risques</p> }]
  renderAt({ ...incidentConfig, defaultTab: ['Tableau', 'Backlog'] }, { tab: tabs })
  expect(await screen.findByText('Le backlog')).toBeTruthy()
  expect(screen.getByRole('tab', { name: 'Backlog' }).getAttribute('aria-selected')).toBe('true')
  fireEvent.click(screen.getByRole('tab', { name: 'Informations' }))
  expect(screen.queryByText('Le backlog')).toBeNull()
  cleanup()
  // Sans onglet préféré présent : Informations.
  renderAt({ ...incidentConfig, defaultTab: 'Tableau' }, { tab: tabs })
  await screen.findByRole('tab', { name: 'Informations' })
  expect(screen.getByRole('tab', { name: 'Informations' }).getAttribute('aria-selected')).toBe('true')
})

it('constat 59 : chaque élément de l’en-tête reste d’un seul tenant', async () => {
  // Fuseau de l'organisation réglé : sans lui, le jour de création suivrait celui de la machine (#530).
  setOrganisationTimeZone('Europe/Paris')
  try {
    renderAt({ ...incidentConfig, meta: () => ['Validé par Chef le 01/12/2026 10:00', 'Budget 60 000 €'] })
    await screen.findByRole('heading', { name: 'INC-2026-0009 — VPN injoignable' })
    const items = [...document.querySelectorAll('.page-sub .meta-item')].map(e => e.textContent)
    expect(items).toEqual(['Créé par U le 30/11/2026', 'Validé par Chef le 01/12/2026 10:00', 'Budget 60 000 €'])
  } finally {
    setOrganisationTimeZone(null)
  }
})

it('constat 90 : les onglets de la fiche suivent le motif ARIA, panneau relié, flèches du clavier', async () => {
  renderAt()
  const infos = await screen.findByRole('tab', { name: 'Informations' })
  expect(screen.getByRole('tabpanel', { name: 'Informations' }).id).toBe(infos.getAttribute('aria-controls'))
  fireEvent.keyDown(infos, { key: 'ArrowRight' })
  const links = screen.getByRole('tab', { name: 'Liens' })
  expect(links.getAttribute('aria-selected')).toBe('true')
  expect(document.activeElement).toBe(links)
  expect(screen.getByRole('tabpanel', { name: 'Liens' })).toBeTruthy()
})

