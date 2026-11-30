import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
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
