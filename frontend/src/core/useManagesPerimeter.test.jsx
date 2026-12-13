import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { fireEvent, cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import Layout from './components/Layout'
import StandardChanges from '../modules/change-enablement/pages/StandardChanges'
import { Freezes } from '../modules/change-enablement/pages/ChangeSchedule'
import RequestCatalog from '../modules/service-request-management/pages/RequestCatalog'
import DiscoverySettings from '../modules/service-configuration-management/pages/DiscoverySettings'
import { DiscoveryTrace } from '../modules/service-configuration-management/pages/ConfigurationItemDetail'
import RecordList from './components/RecordList'
import { serviceConfig } from '../modules/service-level-management/config'

let role = 'User'
let perimeters = []
vi.mock('../api', () => ({
  getUser: () => ({ username: 'lova', displayName: 'Lova', role }),
  api: {
    standardChanges: { list: () => Promise.resolve([]) },
    changeFreezes: { list: () => Promise.resolve([]) },
    requestCatalog: { list: () => Promise.resolve([]) },
    services: { list: () => Promise.resolve([]) },
    discovery: {
      endOfLife: { list: () => Promise.resolve([]) },
      staging: { list: () => Promise.resolve([{ id: 4, hostname: 'srv-fic-01', status: 'Reconciled', sources: 'nmap',
        lastSeenAt: '2026-11-01T08:00:00Z' }]) },
    },
  }
}))
vi.mock('./usePerimeters', () => ({ default: () => perimeters, perimeterName: () => '' }))

afterEach(() => { cleanup(); role = 'User'; perimeters = [] })

// PER-13 (ADR-0014 D4): like the API's "Manager" policy, the reference data without a
// perimeter follow the manager role on at least one perimeter, not the AD role.
const MANAGER_SIEGE = { role: 'User', perimeters: [{ id: 1, name: 'Siège', role: 'Manager' }] }
const USER_PARTOUT = { role: 'Manager', perimeters: [{ id: 1, name: 'Siège', role: 'User' }] }
const as = ({ role: r, perimeters: p }) => { role = r; perimeters = p }

const sections = () => [...document.querySelectorAll('.sidebar .nav-section')].map((p) => p.textContent)

describe('Reference data without a perimeter (PER-13)', () => {
  it.each([
    ['User AD, Manager du Siège', MANAGER_SIEGE, true],
    ['Manager AD, User partout', USER_PARTOUT, false],
  ])('%s: boutons des modèles, des gels et des fins de support', async (_, who, shown) => {
    as(who)
    render(<StandardChanges />)
    await screen.findByText('Standard change models')
    expect(!!screen.queryByText('+ New model')).toBe(shown)
    cleanup()

    render(<MemoryRouter><RequestCatalog /></MemoryRouter>)
    await screen.findByRole('heading', { level: 1 })
    // F15, finding 35: catalogue management opens through "Manage the catalogue", reserved for managers.
    const manage = screen.queryByRole('button', { name: 'Manage the catalogue' })
    expect(!!manage).toBe(shown)
    if (manage) fireEvent.click(manage)
    expect(!!screen.queryByText('+ New model')).toBe(shown)
    cleanup()

    render(<Freezes />)
    expect(!!screen.queryByLabelText('Start')).toBe(shown)
    cleanup()

    render(<MemoryRouter initialEntries={['/settings/discovery?tab=eol']}><DiscoverySettings /></MemoryRouter>)
    expect(!!screen.queryByLabelText('Product')).toBe(shown)
  })

  it.each([
    ['User AD, Manager du Siège', MANAGER_SIEGE, true],
    ['Manager AD, User partout', USER_PARTOUT, false],
  ])('%s: section Settings du menu', (_, who, shown) => {
    as(who)
    // Settings space (ADR-0027): My account for everyone, Settings for whoever manages a perimeter.
    render(<MemoryRouter initialEntries={['/preferences']}><Routes><Route path="*" element={<Layout />} /></Routes></MemoryRouter>)
    expect(sections().includes('My account')).toBe(true)
    expect(sections().includes('Settings')).toBe(shown)
    expect(!!document.querySelector('.sidebar a[href="/settings/categories"]')).toBe(shown)
    // The NIS 2 referential stays with the Admin.
    expect(document.querySelector('.sidebar a[href="/settings/nis2"]')).toBeNull()
  })

  // The API decides on the perimeter chosen at creation (`ActOn`, then `CanCreate`); the discovery
  // staging area is filtered on the managed perimeters (#268).
  it.each([
    ['User AD, Manager du Siège', MANAGER_SIEGE, true],
    ['Manager AD, User partout', USER_PARTOUT, false],
  ])('%s: création in un registre réservé et encadré “Discovery” d\'a CI', async (_, who, shown) => {
    as(who)
    render(<MemoryRouter><RecordList config={serviceConfig} /></MemoryRouter>)
    await screen.findByText('Service catalogue')
    expect(!!screen.queryByText('+ New service')).toBe(shown)
    cleanup()

    render(<MemoryRouter><DiscoveryTrace ci={{ id: 6, perimeterId: 1 }} /></MemoryRouter>)
    if (shown) expect(await screen.findByText('srv-fic-01')).toBeTruthy()
    else {
      await new Promise((r) => setTimeout(r, 0))
      expect(screen.queryByText('srv-fic-01')).toBeNull()
    }
  })

  it('list not loaded: the AD role as a fallback', () => {
    as({ role: 'Manager', perimeters: [] })
    render(<Freezes />)
    expect(screen.getByLabelText('Start')).toBeTruthy()
  })
})
