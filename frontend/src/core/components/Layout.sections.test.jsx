import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import Layout from './Layout'

let role = 'Admin'
vi.mock('../../api', () => ({ api: {}, getUser: () => ({ username: 'u', displayName: 'U', role }) }))
afterEach(cleanup)

const titles = () => [...document.querySelectorAll('#nav-panel .nav-section')].map((p) => p.textContent)
const spaces = () => [...document.querySelectorAll('.space-rail .rail-btn[aria-pressed]')].map((b) => b.getAttribute('aria-label'))

// Real registry (ADR-0027). The Settings space brings together My account (everyone), Settings (managers,
// with "Network discovery", CFG-46) and Administration (Admin). A section without a visible entry
// for the role is not shown (neither title nor rule).
it.each([
  ['Admin', ['My account', 'Settings', 'Administration']],
  ['Manager', ['My account', 'Settings']],
  ['User', ['My account']],
])('registre réel: in Settings, un %s voit les sections %j, never une section vide', (r, expected) => {
  role = r
  render(<MemoryRouter initialEntries={['/preferences']}><Routes><Route path="*" element={<Layout />} /></Routes></MemoryRouter>)
  expect(titles()).toEqual(expected)
  // The rail keeps the same spaces for everyone; Assistance waits for an enabled feature.
  expect(spaces()).toEqual(['Steering', 'Practices', 'Projects', 'Compliance', 'Settings'])
})
