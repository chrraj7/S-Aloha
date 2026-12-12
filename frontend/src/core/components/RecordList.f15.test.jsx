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
vi.mock('./TypingSuggestions', () => ({ default: ({ text }) => <p>Similar cases à “{text}”</p> }))

const { default: RecordList } = await import('./RecordList')

const row = id => ({ id, reference: `INC-2026-${String(id).padStart(4, '0')}`, title: `Incident ${id}`, status: 'New' })
let page
beforeEach(() => { page = vi.fn(() => Promise.resolve({ items: [row(5), row(6)], total: 60 })) })
afterEach(cleanup)

const config = (extra = {}) => ({
  title: 'Incidents', sub: '', basePath: '/incidents', empty: 'Aucun incident.', ownerLabel: 'Assigned to me',
  statuses: [{ value: 'New' }, { value: 'In progress' }], columns: [],
  fields: [{ key: 'title', label: 'Title', required: true }, { key: 'impact', label: 'Impact', type: 'select', options: ['Low', 'High'], required: true }],
  createLabel: '+ Report an incident', createTitle: 'Report an incident',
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
  renderAt('/incidents?status=In+progress&q=vpn&mine=1&page=2&major=1')
  await screen.findByText('Incident 5')
  expect(page).toHaveBeenCalledWith({ status: 'In progress', q: 'vpn', major: '1', owner: 'me', page: 2, size: 25 })
  expect(screen.getByLabelText('Status').value).toBe('In progress')
  expect(screen.getByLabelText('Search').value).toBe('vpn')
  expect(screen.getByLabelText('Assigned to me').checked).toBe(true)
  expect(screen.getByText('26–50 of 60')).toBeTruthy()
})

it('constat 12 : changer de page garde les filtres ; changer de filtre ramène à la première page', async () => {
  renderAt('/incidents?status=New&page=2')
  await screen.findByText('Incident 5')
  fireEvent.click(screen.getByRole('button', { name: 'Next ›' }))
  await waitFor(() => expect(where()).toBe('/incidents?status=New&page=3'))
  await waitFor(() => expect(page).toHaveBeenLastCalledWith({ status: 'New', page: 3, size: 25 }))
  fireEvent.change(screen.getByLabelText('Status'), { target: { value: 'In progress' } })
  await waitFor(() => expect(where()).toBe('/incidents?status=In+progress'))
  await waitFor(() => expect(page).toHaveBeenLastCalledWith({ status: 'In progress', page: 1, size: 25 }))
  fireEvent.change(screen.getByLabelText('Search'), { target: { value: ' imprimante ' } })
  fireEvent.submit(screen.getByRole('search', { name: 'Filter: Incidents' }))
  await waitFor(() => expect(where()).toBe('/incidents?status=In+progress&q=imprimante'))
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
  expect(screen.queryByRole('navigation', { name: 'Register pages' })).toBeNull()
  fireEvent.click(link)
  expect(await screen.findByText('Fiche')).toBeTruthy()
})

it('un registre sans pagination côté API lit la liste entière, sans pages', async () => {
  const list = vi.fn(() => Promise.resolve(Array.from({ length: 30 }, (_, i) => row(i + 1))))
  renderAt('/incidents?status=New', config({ api: { list, create: vi.fn() } }))
  await screen.findByText('Incident 30')
  expect(list).toHaveBeenCalledWith({ status: 'New' })
  expect(screen.queryByRole('navigation', { name: 'Register pages' })).toBeNull()
})

it('constats 16, 51 : la création en deux colonnes dit ce qui manque, et la suite propre à la pratique suit la création', async () => {
  const create = vi.fn(dto => Promise.resolve({ id: 42, ...dto }))
  const afterCreate = vi.fn(() => Promise.resolve())
  renderAt('/incidents?new=1', config({
    suggestOnTyping: true, afterCreate,
    api: { page: (...a) => page(...a), create },
    createExtras: ({ merge }) => <button type="button" onClick={() => merge({ _parent: 'INC-2026-0001' })}>Same outage</button>,
  }))
  const aside = await screen.findByRole('complementary', { name: 'Typing help' })
  const save = screen.getByRole('button', { name: 'Save' })
  expect(save.disabled).toBe(true)
  expect(screen.getByText('To fill in: Title, Impact.')).toBeTruthy()
  fireEvent.change(screen.getByLabelText(/^Title/), { target: { value: 'VPN injoignable' } })
  fireEvent.change(screen.getByLabelText(/^Impact/), { target: { value: 'High' } })
  expect(within(aside).getByText('Similar cases à “VPN injoignable”')).toBeTruthy()
  // Ce qui remplit les champs (suggestions du tri, « même panne ») en tête : les cas similaires, parfois longs, suivent.
  expect([...aside.children].map(e => e.textContent)).toEqual(['Same outage', 'Similar cases à “VPN injoignable”'])
  expect(screen.queryByText(/À renseigner/)).toBeNull()
  fireEvent.click(within(aside).getByRole('button', { name: 'Same outage' }))
  expect(screen.getByText('Will be attached to INC-2026-0001.')).toBeTruthy()
  fireEvent.click(save)
  expect(await screen.findByText('Fiche')).toBeTruthy()
  expect(create.mock.calls[0][0]).toMatchObject({ title: 'VPN injoignable', impact: 'High' })
  expect(afterCreate).toHaveBeenCalledWith(expect.objectContaining({ id: 42 }), expect.objectContaining({ _parent: 'INC-2026-0001' }))
  expect(where()).toBe('/incidents/42')
})

it('constat 34 : un champ de la fiche dans l’adresse préremplit le formulaire, sans filtrer le registre', async () => {
  renderAt('/incidents?new=1&impact=Faible')
  expect(await screen.findByRole('heading', { name: 'Report an incident' })).toBeTruthy()
  expect(screen.getByLabelText(/^Impact/).value).toBe('Low')
  await waitFor(() => expect(page).toHaveBeenCalledWith({ page: 1, size: 25 }))
  // Le retour au registre : le préremplissage et `nouveau` quittent l'adresse, la liste revient.
  fireEvent.click(screen.getByRole('button', { name: '← Back to the register' }))
  await waitFor(() => expect(where()).toBe('/incidents'))
  expect(await screen.findByText('Incident 5')).toBeTruthy()
})

it('carte par ligne sur téléphone : chaque valeur porte le nom de sa colonne, référence, titre et statut ont leur place', async () => {
  renderAt('/incidents', config({ columns: [{ h: 'Priority', v: () => 'P2' }, { h: 'Service', v: () => 'Messagerie' }] }))
  const line = (await screen.findByText('Incident 5')).closest('tr')
  expect(line.closest('table').className).toContain('cards')
  expect([...line.children].map(c => c.dataset.cell ?? c.dataset.label)).toEqual(['ref', 'title', 'Priority', 'Service', 'status'])
})

// Audit de design du 2026-12-11, A16 : un filtre sans résultat ne dit pas que le registre est vide.
it('distingue un registre vide d’un filtre sans résultat, et propose d’effacer les filtres', async () => {
  page = vi.fn(() => Promise.resolve({ items: [], total: 0 }))
  renderAt('/incidents')
  // Registre vide : l'état vide porte le seul bouton de création (la barre n'en montre pas un second), et pas d'ordre.
  expect(await screen.findByRole('heading', { name: 'Aucun incident' })).toBeTruthy()
  expect(screen.getAllByRole('button', { name: '+ Report an incident' })).toHaveLength(1)
  expect(screen.getByRole('button', { name: '+ Report an incident' }).closest('.empty-state')).toBeTruthy()
  expect(screen.queryByText('Most recent first.')).toBeNull()
  expect(screen.queryByRole('table')).toBeNull()
  expect(screen.queryByText(/Nothing ne correspond/)).toBeNull()
  cleanup()
  renderAt('/incidents?q=vpn&status=In+progress')
  expect(await screen.findByRole('heading', { name: 'Nothing matches these filters' })).toBeTruthy()
  expect(screen.queryByRole('heading', { name: 'Aucun incident' })).toBeNull()
  // Filtré : le bouton de création reste dans la barre.
  expect(screen.getByRole('button', { name: '+ Report an incident' }).closest('.registry-toolbar')).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Clear the filters' }))
  await waitFor(() => expect(where()).toBe('/incidents'))
  expect(await screen.findByRole('heading', { name: 'Aucun incident' })).toBeTruthy()
})

it('A16 : un registre vide sans droit de création ne montre aucun bouton ; un état vide décrit peut s’expliquer', async () => {
  page = vi.fn(() => Promise.resolve({ items: [], total: 0 }))
  renderAt('/incidents', config({ noCreate: true, empty: { title: 'No notification', text: 'Elle naît de la qualification d’un incident.' } }))
  expect(await screen.findByRole('heading', { name: 'No notification' })).toBeTruthy()
  expect(screen.getByText('Elle naît de la qualification d’un incident.')).toBeTruthy()
  expect(screen.queryByRole('button', { name: '+ Report an incident' })).toBeNull()
})

it('audit de design, A33 : un registre peut nommer son champ et son bouton (« Filtrer les articles »)', async () => {
  renderAt('/incidents', config({ searchLabel: 'Filter the articles', searchSubmit: 'Filter' }))
  await screen.findByText('Incident 5')
  expect(screen.getByLabelText('Filter the articles')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Filter' })).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Search' })).toBeNull()
})

it('audit de design, A21 : la pagination commune disparaît quand tout tient sur une page', async () => {
  page = vi.fn(() => Promise.resolve({ items: [row(5)], total: 1 }))
  renderAt('/incidents')
  await screen.findByText('Incident 5')
  expect(screen.queryByRole('navigation', { name: 'Register pages' })).toBeNull()
})

// Audit de design, A25 : le registre dit son ordre et se trie par ses en-têtes ; le tri vit dans l'adresse.
it('A25 : l’ordre par défaut est écrit ; un en-tête triable fait le tour croissant, décroissant, par défaut', async () => {
  const c = config({ columns: [{ h: 'Priority', sort: 'priority', v: () => 'P3' }, { h: 'Service', v: () => '—' }] })
  renderAt('/incidents?status=New&page=2', c)
  await screen.findByText('Incident 5')
  expect(screen.getByText('Most recent first.')).toBeTruthy()
  const header = name => screen.getByRole('columnheader', { name: new RegExp('^' + name) })
  expect(header('Priority').getAttribute('aria-sort')).toBe('none')
  // Une colonne sans clé de tri reste un en-tête inerte.
  expect(within(header('Service')).queryByRole('button')).toBeNull()
  expect(header('Service').hasAttribute('aria-sort')).toBe(false)

  fireEvent.click(within(header('Priority')).getByRole('button'))
  // Trier ramène à la première page et garde les filtres.
  await waitFor(() => expect(where()).toBe('/incidents?status=New&sort=priority'))
  await waitFor(() => expect(page).toHaveBeenLastCalledWith({ status: 'New', sort: 'priority', page: 1, size: 25 }))
  expect(header('Priority').getAttribute('aria-sort')).toBe('ascending')
  expect(screen.getByText(/Sorted by priority, order ascending\./)).toBeTruthy()

  fireEvent.click(within(header('Priority')).getByRole('button'))
  await waitFor(() => expect(where()).toBe('/incidents?status=New&sort=-priority'))
  expect(header('Priority').getAttribute('aria-sort')).toBe('descending')
  expect(screen.getByText(/order descending\./)).toBeTruthy()

  fireEvent.click(within(header('Priority')).getByRole('button'))
  await waitFor(() => expect(where()).toBe('/incidents?status=New'))
  expect(screen.getByText('Most recent first.')).toBeTruthy()
})

it('A25 : Référence et Statut se trient dans tout registre ; « Revenir aux plus récents » retire le tri', async () => {
  renderAt('/incidents?sort=-status')
  await screen.findByText('Incident 5')
  expect(page).toHaveBeenLastCalledWith({ sort: '-status', page: 1, size: 25 })
  expect(screen.getByRole('columnheader', { name: /^Status/ }).getAttribute('aria-sort')).toBe('descending')
  expect(screen.getByRole('columnheader', { name: /^Reference/ }).getAttribute('aria-sort')).toBe('none')
  fireEvent.click(screen.getByRole('button', { name: 'Back to most recent' }))
  await waitFor(() => expect(where()).toBe('/incidents'))
})

it('A25 : un tri seul n’est pas un filtre — le registre vide garde son message', async () => {
  page = vi.fn(() => Promise.resolve({ items: [], total: 0 }))
  renderAt('/incidents?sort=reference')
  expect(await screen.findByRole('heading', { name: 'Aucun incident' })).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Clear the filters' })).toBeNull()
})

// Revue de #633 (ANDRANA) : une configuration sans `empty`, ou sans titre, ne fait pas échouer l'état vide.
it('A16 : sans texte d’état vide, le registre vide dit « Aucun enregistrement »', async () => {
  page = vi.fn(() => Promise.resolve({ items: [], total: 0 }))
  renderAt('/incidents', config({ empty: undefined }))
  expect(await screen.findByRole('heading', { name: 'No record' })).toBeTruthy()
  expect(screen.getByRole('button', { name: '+ Report an incident' }).closest('.empty-state')).toBeTruthy()
  cleanup()
  renderAt('/incidents', config({ empty: { text: 'Explication seule.' } }))
  expect(await screen.findByRole('heading', { name: 'No record' })).toBeTruthy()
  expect(screen.getByText('Explication seule.')).toBeTruthy()
})
