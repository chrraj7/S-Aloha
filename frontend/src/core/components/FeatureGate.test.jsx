import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

// Revue du 2026-12-11 : la CMDB assistée coupée, sa page et la convention de nommage affichaient
// « Une erreur est survenue (404) ». La page d'une fonctionnalité coupée dit pourquoi et où l'activer.
const etat = { keys: new Set(), known: true, role: 'Admin' }
vi.mock('../features', () => ({ useFeatures: () => etat.keys, featuresKnown: () => etat.known }))
vi.mock('../../api', () => ({ getUser: () => ({ role: etat.role }) }))
const { default: FeatureGate } = await import('./FeatureGate')

afterEach(cleanup)
const page = () => render(<MemoryRouter><FeatureGate feature="assisted-cmdb" title="Assisted CMDB" name="The Assisted CMDB">
  <p>Content de la page</p></FeatureGate></MemoryRouter>)

it('activée, la page s’affiche', () => {
  Object.assign(etat, { keys: new Set(['assisted-cmdb']), known: true, role: 'Manager' })
  page()
  expect(screen.getByText('Content de la page')).toBeTruthy()
})

it('coupée, la page dit qu’elle n’est pas activée et, à l’Admin, où l’activer', () => {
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

it('tant que la liste des fonctionnalités n’est pas revenue, ni la page ni le refus', () => {
  Object.assign(etat, { keys: new Set(), known: false, role: 'Admin' })
  page()
  expect(screen.queryByText('Content de la page')).toBeNull()
  expect(screen.queryByText(/n’est pas activée/)).toBeNull()
})
