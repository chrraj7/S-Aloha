import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, useLocation, useNavigate } from 'react-router-dom'
import RecordList from './RecordList'

// NAV-05 : « + Nouveau » et l'Assistance ouvrent le formulaire du registre par l'adresse.
let role = 'User'
vi.mock('../../api', () => ({ api: {}, getUser: () => ({ username: 'u', displayName: 'U', role }) }))
afterEach(cleanup)

const config = (extra = {}) => ({
  title: 'Incidents', sub: '', statuses: [], columns: [], fields: [], basePath: '/incidents', empty: 'Aucun incident.',
  createLabel: '+ Déclarer un incident', createTitle: 'Déclarer un incident',
  api: { list: () => Promise.resolve([]), create: vi.fn() }, ...extra,
})
const renderAt = (url, c) => render(<MemoryRouter initialEntries={[url]}><RecordList config={c} /></MemoryRouter>)

it('`?nouveau=1` ouvre le formulaire de création', async () => {
  renderAt('/incidents?nouveau=1', config())
  expect(await screen.findByRole('heading', { name: 'Déclarer un incident' })).toBeTruthy()
  expect(screen.getByRole('button', { name: '← Retour au registre' })).toBeTruthy()
})

it('pendant la saisie, le formulaire prend la place de la liste et de ses filtres', async () => {
  renderAt('/incidents?nouveau=1', config())
  await screen.findByRole('heading', { name: 'Déclarer un incident' })
  expect(screen.queryByRole('table')).toBeNull()
  expect(screen.queryByRole('search')).toBeNull()
  expect(screen.getByRole('heading', { level: 1, name: 'Incidents' })).toBeTruthy()
})

it('sans le paramètre, le formulaire reste fermé', () => {
  renderAt('/incidents', config())
  expect(screen.queryByRole('heading', { name: 'Déclarer un incident' })).toBeNull()
})

it('un registre réservé ne s’ouvre pas pour qui ne gère aucun périmètre', () => {
  role = 'User'
  renderAt('/assessments?nouveau=1', config({ managerOnly: true, createTitle: 'Nouvelle évaluation NIS 2' }))
  expect(screen.queryByRole('heading', { name: 'Nouvelle évaluation NIS 2' })).toBeNull()
})

// Le formulaire suit l'adresse : il ne reste pas ouvert au-dessus de la liste quand on revient au registre.
function Nav() { const go = useNavigate(); const l = useLocation(); return <><button onClick={() => go('/incidents')}>Registre</button><output data-testid="where">{l.pathname + l.search}</output></> }
const renderWithNav = (url) => render(<MemoryRouter initialEntries={[url]}><Nav /><RecordList config={config()} /></MemoryRouter>)

it('revenir au registre par le menu referme le formulaire', async () => {
  renderWithNav('/incidents?nouveau=1')
  expect(await screen.findByRole('heading', { name: 'Déclarer un incident' })).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Registre' }))
  await waitFor(() => expect(screen.queryByRole('heading', { name: 'Déclarer un incident' })).toBeNull())
})

it('« Retour au registre » retire la demande de l’adresse : la liste revient, le formulaire ne revient pas au rechargement', async () => {
  renderWithNav('/incidents?nouveau=1')
  fireEvent.click(await screen.findByRole('button', { name: '← Retour au registre' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/incidents'))
  expect(screen.queryByRole('heading', { name: 'Déclarer un incident' })).toBeNull()
  // Le registre de ce test est vide : la liste revient sous la forme de son état vide.
  expect(await screen.findByRole('heading', { name: 'Aucun incident' })).toBeTruthy()
  // Le bouton du registre ouvre le formulaire sans toucher à l'adresse ; le retour le referme.
  fireEvent.click(screen.getByRole('button', { name: '+ Déclarer un incident' }))
  expect(screen.getByRole('heading', { name: 'Déclarer un incident' })).toBeTruthy()
  expect(screen.queryByRole('heading', { name: 'Aucun incident' })).toBeNull()
  expect(screen.getByTestId('where').textContent).toBe('/incidents')
  fireEvent.click(screen.getByRole('button', { name: '← Retour au registre' }))
  expect(await screen.findByRole('heading', { name: 'Aucun incident' })).toBeTruthy()
})
