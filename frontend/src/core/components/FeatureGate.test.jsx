import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

// Review of 2026-12-11: with the Assisted CMDB switched off, its page and the naming convention showed
// "An error occurred (404)". The page of a switched-off feature says why and where to enable it.
const etat = { keys: new Set(), known: true, role: 'Admin' }
vi.mock('../features', () => ({ useFeatures: () => etat.keys, featuresKnown: () => etat.known }))
vi.mock('../../api', () => ({ getUser: () => ({ role: etat.role }) }))
const { default: FeatureGate } = await import('./FeatureGate')

afterEach(cleanup)
const page = () => render(<MemoryRouter><FeatureGate feature="assisted-cmdb" title="Assisted CMDB" name="The Assisted CMDB">
  <p>Content de la page</p></FeatureGate></MemoryRouter>)

it('enabled, the page shows', () => {
  Object.assign(etat, { keys: new Set(['assisted-cmdb']), known: true, role: 'Manager' })
  page()
  expect(screen.getByText('Content de la page')).toBeTruthy()
})

it('switched off, the page says it is not enabled and, to the Admin, where to enable it', () => {
  Object.assign(etat, { keys: new Set(), known: true, role: 'Admin' })
  page()
  expect(screen.queryByText('Content de la page')).toBeNull()
  expect(screen.getByRole('heading', { name: 'Assisted CMDB' })).toBeTruthy()
  expect(screen.getByRole('status').textContent).toContain('The Assisted CMDB is not switched on.')
  expect(screen.getByRole('link', { name: 'Administration › Optional features' }).getAttribute('href')).toBe('/admin/features#assisted-cmdb')
  cleanup()
  Object.assign(etat, { role: 'Manager' })
  page()
  expect(screen.getByRole('status').textContent).toContain('The Admin switches it on in Administration › Optional features.')
  expect(screen.queryByRole('link')).toBeNull()
})

it('as long as the list of features has not come back, neither the page nor the refusal', () => {
  Object.assign(etat, { keys: new Set(), known: false, role: 'Admin' })
  page()
  expect(screen.queryByText('Content de la page')).toBeNull()
  expect(screen.queryByText(/n’est pas activée/)).toBeNull()
})
