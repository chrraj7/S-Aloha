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
  createLabel: '+ Report an incident', createTitle: 'Report an incident',
  api: { list: () => Promise.resolve([]), create: vi.fn() }, ...extra,
})
const renderAt = (url, c) => render(<MemoryRouter initialEntries={[url]}><RecordList config={c} /></MemoryRouter>)

it('`?new=1` ouvre le formulaire de création', async () => {
  renderAt('/incidents?new=1', config())
  expect(await screen.findByRole('heading', { name: 'Report an incident' })).toBeTruthy()
  expect(screen.getByRole('button', { name: '← Back to the register' })).toBeTruthy()
})

it('pendant la saisie, le formulaire prend la place de la liste et de ses filtres', async () => {
  renderAt('/incidents?new=1', config())
  await screen.findByRole('heading', { name: 'Report an incident' })
  expect(screen.queryByRole('table')).toBeNull()
  expect(screen.queryByRole('search')).toBeNull()
  expect(screen.getByRole('heading', { level: 1, name: 'Incidents' })).toBeTruthy()
})

it('sans le paramètre, le formulaire reste fermé', () => {
  renderAt('/incidents', config())
  expect(screen.queryByRole('heading', { name: 'Report an incident' })).toBeNull()
})

it('un registre réservé ne s’ouvre pas pour qui ne gère aucun périmètre', () => {
  role = 'User'
  renderAt('/assessments?new=1', config({ managerOnly: true, createTitle: 'New NIS 2 assessment' }))
  expect(screen.queryByRole('heading', { name: 'New NIS 2 assessment' })).toBeNull()
})

// Le formulaire suit l'adresse : il ne reste pas ouvert au-dessus de la liste quand on revient au registre.
function Nav() { const go = useNavigate(); const l = useLocation(); return <><button onClick={() => go('/incidents')}>Register</button><output data-testid="where">{l.pathname + l.search}</output></> }
const renderWithNav = (url) => render(<MemoryRouter initialEntries={[url]}><Nav /><RecordList config={config()} /></MemoryRouter>)

it('revenir au registre par le menu referme le formulaire', async () => {
  renderWithNav('/incidents?new=1')
  expect(await screen.findByRole('heading', { name: 'Report an incident' })).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'Register' }))
  await waitFor(() => expect(screen.queryByRole('heading', { name: 'Report an incident' })).toBeNull())
})

it('« Retour au registre » retire la demande de l’adresse : la liste revient, le formulaire ne revient pas au rechargement', async () => {
  renderWithNav('/incidents?new=1')
  fireEvent.click(await screen.findByRole('button', { name: '← Back to the register' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/incidents'))
  expect(screen.queryByRole('heading', { name: 'Report an incident' })).toBeNull()
  // Le registre de ce test est vide : la liste revient sous la forme de son état vide.
  expect(await screen.findByRole('heading', { name: 'Aucun incident' })).toBeTruthy()
  // Le bouton du registre ouvre le formulaire sans toucher à l'adresse ; le retour le referme.
  fireEvent.click(screen.getByRole('button', { name: '+ Report an incident' }))
  expect(screen.getByRole('heading', { name: 'Report an incident' })).toBeTruthy()
  expect(screen.queryByRole('heading', { name: 'Aucun incident' })).toBeNull()
  expect(screen.getByTestId('where').textContent).toBe('/incidents')
  fireEvent.click(screen.getByRole('button', { name: '← Back to the register' }))
  expect(await screen.findByRole('heading', { name: 'Aucun incident' })).toBeTruthy()
})
