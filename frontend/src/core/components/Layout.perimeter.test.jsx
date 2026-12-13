import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// ADR-0014 D4, PER-03: the staging area (CFG-40) and the Assisted CMDB (CMA-01, CMA-03) follow the manager
// role on a perimeter, like the API (StagingController, AssistedCmdb), not the AD
// role. Real registry; `usePerimeters` and `features` keep their list in a module cache:
// each case reloads the modules (development guide, #206).
let role = 'User'
let mine = []
vi.mock('../../api', () => ({
  api: {
    features: () => Promise.resolve(['assisted-cmdb']),
    perimeters: { mine: () => Promise.resolve(mine) },
  },
  getUser: () => ({ username: 'u', displayName: 'U', role }),
}))

afterEach(cleanup)

// Panel sub-entries (ADR-0027): a short label keeps its full label as the accessible name.
const sublinks = () => [...document.querySelectorAll('#nav-panel .nav-chip')].map((a) => a.getAttribute('aria-label') ?? a.textContent)
const MANAGERS = ['Staging area', 'Assisted CMDB']

const renderAs = async (adRole, perimeterRole) => {
  role = adRole
  mine = [{ id: 1, name: 'Siège', role: perimeterRole }]
  vi.resetModules()
  const { default: Layout } = await import('./Layout')
  render(<MemoryRouter initialEntries={['/configuration']}>
    <Routes><Route path="*" element={<Layout />} /></Routes>
  </MemoryRouter>)
  // Control: the list of features has come back ("Assisted CMDB" depends on it).
  await waitFor(() => expect(sublinks()).toContain('Inventory'))
}

it('an AD User who manages a perimeter sees the staging area and the Assisted CMDB', async () => {
  await renderAs('User', 'Manager')
  await waitFor(() => expect(sublinks()).toEqual(expect.arrayContaining(MANAGERS)))
})

it('an AD Manager who is a plain user of their perimeters does not see them', async () => {
  await renderAs('Manager', 'User')
  await waitFor(() => expect(sublinks()).not.toContain('Staging area'))
  expect(sublinks()).not.toContain('Assisted CMDB')
  expect(sublinks()).toEqual(expect.arrayContaining(['CI register', 'Inventory']))
})

it('controls: Manager everywhere and AD Admin see them, User everywhere does not', async () => {
  await renderAs('Manager', 'Manager')
  await waitFor(() => expect(sublinks()).toEqual(expect.arrayContaining(MANAGERS)))
  cleanup()
  await renderAs('Admin', 'User')
  await waitFor(() => expect(sublinks()).toEqual(expect.arrayContaining(MANAGERS)))
  cleanup()
  await renderAs('User', 'User')
  await waitFor(() => expect(sublinks()).toContain('Inventory'))
  expect(sublinks()).not.toContain('Staging area')
})
