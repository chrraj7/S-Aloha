import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'

// Chantier F15, étape 3 (audit du contenu des pages, constats 11 à 17 et 51) : registre commun aux
// filtres dans l'adresse, lignes en liens, pages et squelette ; formulaire de création en deux
// colonnes qui dit ce qui manque.
vi.mock('../../api', () => ({ api: {}, getUser: () => ({ username: 'u', displayName: 'U', role: 'Manager' }) }))
vi.mock('../usePerimeters', () => ({ default: () => [] }))
vi.mock('../useManagesPerimeter', () => ({ default: () => true }))
vi.mock('./TypingSuggestions', () => ({ default: ({ text }) => <p>Cas similaires à « {text} »</p> }))

const { default: RecordList } = await import('./RecordList')

const row = id => ({ id, reference: `INC-2026-${String(id).padStart(4, '0')}`, title: `Incident ${id}`, status: 'Nouveau' })
let page
beforeEach(() => { page = vi.fn(() => Promise.resolve({ items: [row(5), row(6)], total: 60 })) })
afterEach(cleanup)

const config = (extra = {}) => ({
  title: 'Incidents', sub: '', basePath: '/incidents', empty: 'Aucun incident.', ownerLabel: 'Assignés à moi',
  statuses: [{ value: 'Nouveau' }, { value: 'En cours' }], columns: [],
  fields: [{ key: 'title', label: 'Titre', required: true }, { key: 'impact', label: 'Impact', type: 'select', options: ['Faible', 'Élevé'], required: true }],
  createLabel: '+ Déclarer un incident', createTitle: 'Déclarer un incident',
  api: { page: (...a) => page(...a), create: vi.fn() }, ...extra,
})
function Where() { const l = useLocation(); return <output data-testid="where">{l.pathname + l.search}</output> }
const renderAt = (url, c = config()) => render(
  <MemoryRouter initialEntries={[url]}>
    <Routes>
      <Route path="/incidents" element={<><RecordList config={c} /><Where /></>} />
      <Route path="/incidents/:id" element={<><p>Fiche</p><Where /></>} />
    </Routes>
  </MemoryRouter>)
const where = () => screen.getByTestId('where').textContent

it('constats 12, 15 : les filtres, la recherche, la page et une vue prédéfinie se lisent dans l’adresse et partent à l’API', async () => {
  renderAt('/incidents?status=En+cours&q=vpn&mine=1&page=2&major=1')
  await screen.findByText('Incident 5')
  expect(page).toHaveBeenCalledWith({ status: 'En cours', q: 'vpn', major: '1', owner: 'me', page: 2, size: 25 })
  expect(screen.getByLabelText('Statut').value).toBe('En cours')
  expect(screen.getByLabelText('Rechercher').value).toBe('vpn')
  expect(screen.getByLabelText('Assignés à moi').checked).toBe(true)
  expect(screen.getByText('26–50 sur 60')).toBeTruthy()
})

it('constat 12 : changer de page garde les filtres ; changer de filtre ramène à la première page', async () => {
  renderAt('/incidents?status=Nouveau&page=2')
  await screen.findByText('Incident 5')
  fireEvent.click(screen.getByRole('button', { name: 'Suivant ›' }))
  await waitFor(() => expect(where()).toBe('/incidents?status=Nouveau&page=3'))
  await waitFor(() => expect(page).toHaveBeenLastCalledWith({ status: 'Nouveau', page: 3, size: 25 }))
  fireEvent.change(screen.getByLabelText('Statut'), { target: { value: 'En cours' } })
  await waitFor(() => expect(where()).toBe('/incidents?status=En+cours'))
  await waitFor(() => expect(page).toHaveBeenLastCalledWith({ status: 'En cours', page: 1, size: 25 }))
  fireEvent.change(screen.getByLabelText('Rechercher'), { target: { value: ' imprimante ' } })
  fireEvent.submit(screen.getByRole('search', { name: 'Filtrer : Incidents' }))
  await waitFor(() => expect(where()).toBe('/incidents?status=En+cours&q=imprimante'))
})

it('constats 11, 14 : un squelette pendant le chargement, puis des lignes qui sont de vrais liens', async () => {
  let resolve
  page = vi.fn(() => new Promise(r => { resolve = r }))
  const { container } = renderAt('/incidents')
  expect(container.querySelector('table').getAttribute('aria-busy')).toBe('true')
  expect(container.querySelectorAll('tr.skeleton-row')).toHaveLength(3)
  resolve({ items: [row(5)], total: 1 })
  const link = await screen.findByRole('link', { name: 'INC-2026-0005' })
  expect(link.getAttribute('href')).toBe('/incidents/5')
  expect(screen.getByRole('link', { name: 'Incident 5' }).getAttribute('href')).toBe('/incidents/5')
  expect(container.querySelector('table').getAttribute('aria-busy')).toBeNull()
  expect(container.querySelectorAll('tr.skeleton-row')).toHaveLength(0)
  // Une seule page : pas de pagination.
  expect(screen.queryByRole('navigation', { name: 'Pages du registre' })).toBeNull()
  fireEvent.click(link)
  expect(await screen.findByText('Fiche')).toBeTruthy()
})

it('un registre sans pagination côté API lit la liste entière, sans pages', async () => {
  const list = vi.fn(() => Promise.resolve(Array.from({ length: 30 }, (_, i) => row(i + 1))))
  renderAt('/incidents?status=Nouveau', config({ api: { list, create: vi.fn() } }))
  await screen.findByText('Incident 30')
  expect(list).toHaveBeenCalledWith({ status: 'Nouveau' })
  expect(screen.queryByRole('navigation', { name: 'Pages du registre' })).toBeNull()
})

it('constats 16, 51 : la création en deux colonnes dit ce qui manque, et la suite propre à la pratique suit la création', async () => {
  const create = vi.fn(dto => Promise.resolve({ id: 42, ...dto }))
  const afterCreate = vi.fn(() => Promise.resolve())
  renderAt('/incidents?nouveau=1', config({
    suggestOnTyping: true, afterCreate,
    api: { page: (...a) => page(...a), create },
    createExtras: ({ merge }) => <button type="button" onClick={() => merge({ _parent: 'INC-2026-0001' })}>Même panne</button>,
  }))
  const aside = await screen.findByRole('complementary', { name: 'Aide à la saisie' })
  const save = screen.getByRole('button', { name: 'Enregistrer' })
  expect(save.disabled).toBe(true)
  expect(screen.getByText('À renseigner : Titre, Impact.')).toBeTruthy()
  fireEvent.change(screen.getByLabelText(/^Titre/), { target: { value: 'VPN injoignable' } })
  fireEvent.change(screen.getByLabelText(/^Impact/), { target: { value: 'Élevé' } })
  expect(within(aside).getByText('Cas similaires à « VPN injoignable »')).toBeTruthy()
  // Ce qui remplit les champs (suggestions du tri, « même panne ») en tête : les cas similaires, parfois longs, suivent.
  expect([...aside.children].map(e => e.textContent)).toEqual(['Même panne', 'Cas similaires à « VPN injoignable »'])
  expect(screen.queryByText(/À renseigner/)).toBeNull()
  fireEvent.click(within(aside).getByRole('button', { name: 'Même panne' }))
  expect(screen.getByText('Sera rattaché à INC-2026-0001.')).toBeTruthy()
  fireEvent.click(save)
  expect(await screen.findByText('Fiche')).toBeTruthy()
  expect(create.mock.calls[0][0]).toMatchObject({ title: 'VPN injoignable', impact: 'Élevé' })
  expect(afterCreate).toHaveBeenCalledWith(expect.objectContaining({ id: 42 }), expect.objectContaining({ _parent: 'INC-2026-0001' }))
  expect(where()).toBe('/incidents/42')
})

it('constat 34 : un champ de la fiche dans l’adresse préremplit le formulaire, sans filtrer le registre', async () => {
  renderAt('/incidents?nouveau=1&impact=Faible')
  expect(await screen.findByRole('heading', { name: 'Déclarer un incident' })).toBeTruthy()
  expect(screen.getByLabelText(/^Impact/).value).toBe('Faible')
  await waitFor(() => expect(page).toHaveBeenCalledWith({ page: 1, size: 25 }))
  // Le retour au registre : le préremplissage et `nouveau` quittent l'adresse, la liste revient.
  fireEvent.click(screen.getByRole('button', { name: '← Retour au registre' }))
  await waitFor(() => expect(where()).toBe('/incidents'))
  expect(await screen.findByText('Incident 5')).toBeTruthy()
})

it('carte par ligne sur téléphone : chaque valeur porte le nom de sa colonne, référence, titre et statut ont leur place', async () => {
  renderAt('/incidents', config({ columns: [{ h: 'Priorité', v: () => 'P2' }, { h: 'Service', v: () => 'Messagerie' }] }))
  const line = (await screen.findByText('Incident 5')).closest('tr')
  expect(line.closest('table').className).toContain('cards')
  expect([...line.children].map(c => c.dataset.cell ?? c.dataset.label)).toEqual(['ref', 'title', 'Priorité', 'Service', 'status'])
})

// Audit de design du 2026-12-11, A16 : un filtre sans résultat ne dit pas que le registre est vide.
it('distingue un registre vide d’un filtre sans résultat, et propose d’effacer les filtres', async () => {
  page = vi.fn(() => Promise.resolve({ items: [], total: 0 }))
  renderAt('/incidents')
  // Registre vide : l'état vide porte le seul bouton de création (la barre n'en montre pas un second), et pas d'ordre.
  expect(await screen.findByRole('heading', { name: 'Aucun incident' })).toBeTruthy()
  expect(screen.getAllByRole('button', { name: '+ Déclarer un incident' })).toHaveLength(1)
  expect(screen.getByRole('button', { name: '+ Déclarer un incident' }).closest('.empty-state')).toBeTruthy()
  expect(screen.queryByText('Les plus récents d’abord.')).toBeNull()
  expect(screen.queryByRole('table')).toBeNull()
  expect(screen.queryByText(/Rien ne correspond/)).toBeNull()
  cleanup()
  renderAt('/incidents?q=vpn&status=En+cours')
  expect(await screen.findByRole('heading', { name: 'Rien ne correspond à ces filtres' })).toBeTruthy()
  expect(screen.queryByRole('heading', { name: 'Aucun incident' })).toBeNull()
  // Filtré : le bouton de création reste dans la barre.
  expect(screen.getByRole('button', { name: '+ Déclarer un incident' }).closest('.registry-toolbar')).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Effacer les filtres' }))
  await waitFor(() => expect(where()).toBe('/incidents'))
  expect(await screen.findByRole('heading', { name: 'Aucun incident' })).toBeTruthy()
})

it('A16 : un registre vide sans droit de création ne montre aucun bouton ; un état vide décrit peut s’expliquer', async () => {
  page = vi.fn(() => Promise.resolve({ items: [], total: 0 }))
  renderAt('/incidents', config({ noCreate: true, empty: { title: 'Aucune déclaration', text: 'Elle naît de la qualification d’un incident.' } }))
  expect(await screen.findByRole('heading', { name: 'Aucune déclaration' })).toBeTruthy()
  expect(screen.getByText('Elle naît de la qualification d’un incident.')).toBeTruthy()
  expect(screen.queryByRole('button', { name: '+ Déclarer un incident' })).toBeNull()
})

it('audit de design, A33 : un registre peut nommer son champ et son bouton (« Filtrer les articles »)', async () => {
  renderAt('/incidents', config({ searchLabel: 'Filtrer les articles', searchSubmit: 'Filtrer' }))
  await screen.findByText('Incident 5')
  expect(screen.getByLabelText('Filtrer les articles')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Filtrer' })).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Rechercher' })).toBeNull()
})

it('audit de design, A21 : la pagination commune disparaît quand tout tient sur une page', async () => {
  page = vi.fn(() => Promise.resolve({ items: [row(5)], total: 1 }))
  renderAt('/incidents')
  await screen.findByText('Incident 5')
  expect(screen.queryByRole('navigation', { name: 'Pages du registre' })).toBeNull()
})

// Audit de design, A25 : le registre dit son ordre et se trie par ses en-têtes ; le tri vit dans l'adresse.
it('A25 : l’ordre par défaut est écrit ; un en-tête triable fait le tour croissant, décroissant, par défaut', async () => {
  const c = config({ columns: [{ h: 'Priorité', sort: 'priority', v: () => 'P3' }, { h: 'Service', v: () => '—' }] })
  renderAt('/incidents?status=Nouveau&page=2', c)
  await screen.findByText('Incident 5')
  expect(screen.getByText('Les plus récents d’abord.')).toBeTruthy()
  const header = name => screen.getByRole('columnheader', { name: new RegExp('^' + name) })
  expect(header('Priorité').getAttribute('aria-sort')).toBe('none')
  // Une colonne sans clé de tri reste un en-tête inerte.
  expect(within(header('Service')).queryByRole('button')).toBeNull()
  expect(header('Service').hasAttribute('aria-sort')).toBe(false)

  fireEvent.click(within(header('Priorité')).getByRole('button'))
  // Trier ramène à la première page et garde les filtres.
  await waitFor(() => expect(where()).toBe('/incidents?status=Nouveau&sort=priority'))
  await waitFor(() => expect(page).toHaveBeenLastCalledWith({ status: 'Nouveau', sort: 'priority', page: 1, size: 25 }))
  expect(header('Priorité').getAttribute('aria-sort')).toBe('ascending')
  expect(screen.getByText(/Trié par priorité, ordre croissant\./)).toBeTruthy()

  fireEvent.click(within(header('Priorité')).getByRole('button'))
  await waitFor(() => expect(where()).toBe('/incidents?status=Nouveau&sort=-priority'))
  expect(header('Priorité').getAttribute('aria-sort')).toBe('descending')
  expect(screen.getByText(/ordre décroissant\./)).toBeTruthy()

  fireEvent.click(within(header('Priorité')).getByRole('button'))
  await waitFor(() => expect(where()).toBe('/incidents?status=Nouveau'))
  expect(screen.getByText('Les plus récents d’abord.')).toBeTruthy()
})

it('A25 : Référence et Statut se trient dans tout registre ; « Revenir aux plus récents » retire le tri', async () => {
  renderAt('/incidents?sort=-status')
  await screen.findByText('Incident 5')
  expect(page).toHaveBeenLastCalledWith({ sort: '-status', page: 1, size: 25 })
  expect(screen.getByRole('columnheader', { name: /^Statut/ }).getAttribute('aria-sort')).toBe('descending')
  expect(screen.getByRole('columnheader', { name: /^Référence/ }).getAttribute('aria-sort')).toBe('none')
  fireEvent.click(screen.getByRole('button', { name: 'Revenir aux plus récents' }))
  await waitFor(() => expect(where()).toBe('/incidents'))
})

it('A25 : un tri seul n’est pas un filtre — le registre vide garde son message', async () => {
  page = vi.fn(() => Promise.resolve({ items: [], total: 0 }))
  renderAt('/incidents?sort=reference')
  expect(await screen.findByRole('heading', { name: 'Aucun incident' })).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Effacer les filtres' })).toBeNull()
})

// Revue de #633 : une configuration sans `empty`, ou sans titre, ne fait pas échouer l'état vide.
it('A16 : sans texte d’état vide, le registre vide dit « Aucun enregistrement »', async () => {
  page = vi.fn(() => Promise.resolve({ items: [], total: 0 }))
  renderAt('/incidents', config({ empty: undefined }))
  expect(await screen.findByRole('heading', { name: 'Aucun enregistrement' })).toBeTruthy()
  expect(screen.getByRole('button', { name: '+ Déclarer un incident' }).closest('.empty-state')).toBeTruthy()
  cleanup()
  renderAt('/incidents', config({ empty: { text: 'Explication seule.' } }))
  expect(await screen.findByRole('heading', { name: 'Aucun enregistrement' })).toBeTruthy()
  expect(screen.getByText('Explication seule.')).toBeTruthy()
})

it('#946 : une erreur de chargement s’efface au chargement réussi suivant, et « Réessayer » relance', async () => {
  page.mockImplementationOnce(() => Promise.reject(new Error('Une erreur est survenue (500)')))
  renderAt('/incidents')
  expect((await screen.findByRole('alert')).textContent).toContain('Une erreur est survenue (500)')
  expect(screen.queryByText('Incident 5')).toBeNull()
  fireEvent.click(within(screen.getByRole('alert')).getByRole('button', { name: 'Réessayer' }))
  await screen.findByText('Incident 5')
  expect(screen.queryByRole('alert')).toBeNull()
  expect(page).toHaveBeenCalledTimes(2)
})

it('#946 : une coupure du réseau se dit en français, pas avec le message du navigateur', async () => {
  page.mockImplementationOnce(() => Promise.reject(new TypeError('Failed to fetch')))
  renderAt('/incidents')
  const alert = await screen.findByRole('alert')
  expect(alert.textContent).toContain('Le serveur ne répond pas')
  expect(alert.textContent).not.toContain('Failed to fetch')
})
