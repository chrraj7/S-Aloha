import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import Layout from './Layout'
import { MODULES, PILOTAGE, SECTIONS } from '../../modules/registry'
import { NAV_ICONS } from './icons'
import { resetNavMemory } from '../navMemory'

vi.mock('../../api', () => ({ api: {}, getUser: () => ({ username: 'u', displayName: 'U', role: 'Admin' }) }))

beforeEach(() => { localStorage.clear(); resetNavMemory() })
afterEach(cleanup)

const renderAt = (url) => render(
  <MemoryRouter initialEntries={[url]}><Routes><Route path="*" element={<Layout />} /></Routes></MemoryRouter>
)
const sidebar = () => document.querySelector('.sidebar')

it('each navigation entry has its own icon, without duplicates', () => {
  const icons = [
    ...PILOTAGE.map((e) => NAV_ICONS[e.icon]),
    ...MODULES.map((m) => NAV_ICONS[m.id]),
    ...SECTIONS.flatMap((s) => s.entries.map((e) => NAV_ICONS[e.icon])),
  ]
  expect(icons.every(Boolean)).toBe(true)
  expect(new Set(icons).size).toBe(icons.length)
})

it('the panel collapses, the rail stays, and this choice is remembered', () => {
  renderAt('/')
  expect(document.getElementById('nav-panel')).toBeTruthy()
  fireEvent.click(within(sidebar()).getByRole('button', { name: 'Collapse the panel' }))
  expect(document.querySelector('.shell').className).toContain('rail')
  expect(document.getElementById('nav-panel')).toBeNull()
  expect(localStorage.getItem('s-aloha-nav-rail')).toBe('1')
  cleanup()
  renderAt('/')
  expect(document.getElementById('nav-panel')).toBeNull()
  // A space of the rail reopens the panel on that space.
  fireEvent.click(within(sidebar()).getByRole('button', { name: 'Compliance' }))
  expect(document.querySelector('#nav-panel .panel-title').textContent).toBe('Compliance')
  expect(localStorage.getItem('s-aloha-nav-rail')).toBe('0')
})

it('a click on the space already displayed collapses the panel', () => {
  renderAt('/incidents')
  fireEvent.click(within(sidebar()).getByRole('button', { name: 'Practices' }))
  expect(document.getElementById('nav-panel')).toBeNull()
})

it('rail alone: the entries of a space go into a flyout menu on hover', () => {
  localStorage.setItem('s-aloha-nav-rail', '1')
  renderAt('/problems/3')
  const button = within(sidebar()).getByRole('button', { name: 'Practices' })
  fireEvent.mouseEnter(button.parentElement)
  const flyout = sidebar().querySelector('.rail-flyout')
  expect(within(flyout).getByText('The service management practices')).toBeTruthy()
  expect(within(flyout).getByRole('link', { name: 'Problems' }).getAttribute('aria-current')).toBe('page')
  fireEvent.mouseLeave(button.parentElement)
  expect(sidebar().querySelector('.rail-flyout')).toBeNull()
})

it('the mobile drawer shows the spaces as buttons and the panel below, then closes when navigating', () => {
  localStorage.setItem('s-aloha-nav-rail', '1')
  renderAt('/')
  fireEvent.click(screen.getByRole('button', { name: 'Open the navigation' }))
  const drawer = screen.getByRole('dialog', { name: 'Navigation' })
  // Even with the rail alone on the desktop, the drawer stays expanded.
  expect(within(drawer).getByRole('group', { name: 'Workspaces' })).toBeTruthy()
  fireEvent.click(within(drawer).getByRole('button', { name: 'Practices' }))
  fireEvent.click(within(drawer).getByRole('link', { name: 'Problems' }))
  expect(screen.queryByRole('dialog', { name: 'Navigation' })).toBeNull()
})

it('the account menu gives the preferences, the theme, sign-out and the source code', () => {
  renderAt('/')
  fireEvent.click(within(sidebar()).getByRole('button', { name: /^Your account/ }))
  const menu = document.getElementById('account-menu')
  expect(within(menu).getByRole('link', { name: 'My preferences' }).getAttribute('href')).toBe('/preferences')
  expect(within(menu).getByRole('button', { name: /Switch to/ })).toBeTruthy()
  expect(within(menu).getByRole('button', { name: 'Sign out' })).toBeTruthy()
  expect(within(menu).getByRole('link', { name: /Source code/ })).toBeTruthy()
  fireEvent.keyDown(document, { key: 'Escape' })
  expect(document.getElementById('account-menu')).toBeNull()
  // The link to the source code also stays at the foot of the panel (AGPLv3, section 13).
  expect(within(document.getElementById('nav-panel')).getByRole('link', { name: /Source code/ })).toBeTruthy()
})
