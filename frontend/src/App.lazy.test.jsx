import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

// Pages chargées à la demande (#995) : la fabrique d'un module simulé ne s'exécute qu'à son premier import.
const loaded = vi.hoisted(() => [])
vi.mock('./modules/service-configuration-management/pages/Cartography', () => { loaded.push('cartographie'); return { default: () => <p>Carte</p> } })
vi.mock('./core/pages/Reporting', () => { loaded.push('reporting'); return { default: () => <p>Indicateurs</p> } })
vi.mock('./core/components/Layout', async () => {
  const { Outlet } = await import('react-router-dom')
  return { default: () => <main><nav>Menu</nav><Outlet /></main> }
})
vi.mock('./core/pages/Login', () => ({ default: () => <p>Connexion</p> }))
vi.mock('./core/pages/Console', () => ({ default: () => <p>Console</p> }))
vi.mock('./api', async (original) => ({ ...await original(), getUser: () => ({ username: 'lova.rabe', role: 'User' }) }))

import App from './App'

const open = path => render(<MemoryRouter initialEntries={[path]}><App /></MemoryRouter>)

afterEach(cleanup)

it('la connexion ne charge ni la cartographie ni les indicateurs, chargés à leur ouverture (#995)', async () => {
  open('/login')
  expect(await screen.findByText('Connexion')).toBeTruthy()
  expect(loaded).toEqual([])
  cleanup()

  open('/configuration/map')
  expect(await screen.findByText('Carte')).toBeTruthy()
  expect(loaded).toEqual(['cartographie'])
})
