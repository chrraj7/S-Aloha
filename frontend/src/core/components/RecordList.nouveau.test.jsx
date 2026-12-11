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
  expect(screen.getByRole('button', { name: 'Fermer' })).toBeTruthy()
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

it('« Fermer » retire la demande de l’adresse : le formulaire ne revient pas au rechargement', async () => {
  renderWithNav('/incidents?nouveau=1')
  fireEvent.click(await screen.findByRole('button', { name: 'Fermer' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/incidents'))
  expect(screen.queryByRole('heading', { name: 'Déclarer un incident' })).toBeNull()
  // Le bouton du registre l'ouvre et le referme toujours, sans toucher à l'adresse.
  fireEvent.click(screen.getByRole('button', { name: '+ Déclarer un incident' }))
  expect(screen.getByRole('heading', { name: 'Déclarer un incident' })).toBeTruthy()
  expect(screen.getByTestId('where').textContent).toBe('/incidents')
})

it('un filtre posé pendant la saisie garde le formulaire ouvert', async () => {
  render(<MemoryRouter initialEntries={['/incidents?nouveau=1']}><Nav /><RecordList config={config({ ownerLabel: 'Assignés à moi' })} /></MemoryRouter>)
  await screen.findByRole('heading', { name: 'Déclarer un incident' })
  fireEvent.click(screen.getByLabelText('Assignés à moi'))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/incidents?mine=1'))
  expect(screen.getByRole('heading', { name: 'Déclarer un incident' })).toBeTruthy()
})
