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

it('chaque entrée de la navigation a sa propre icône, sans doublon', () => {
  const icons = [
    ...PILOTAGE.map((e) => NAV_ICONS[e.icon]),
    ...MODULES.map((m) => NAV_ICONS[m.id]),
    ...SECTIONS.flatMap((s) => s.entries.map((e) => NAV_ICONS[e.icon])),
  ]
  expect(icons.every(Boolean)).toBe(true)
  expect(new Set(icons).size).toBe(icons.length)
})

it('le panneau se replie, le rail reste, et ce choix est mémorisé', () => {
  renderAt('/')
  expect(document.getElementById('nav-panel')).toBeTruthy()
  fireEvent.click(within(sidebar()).getByRole('button', { name: 'Replier le panneau' }))
  expect(document.querySelector('.shell').className).toContain('rail')
  expect(document.getElementById('nav-panel')).toBeNull()
  expect(localStorage.getItem('tafarina-nav-rail')).toBe('1')
  cleanup()
  renderAt('/')
  expect(document.getElementById('nav-panel')).toBeNull()
  // Un espace du rail rouvre le panneau sur cet espace.
  fireEvent.click(within(sidebar()).getByRole('button', { name: 'Conformité' }))
  expect(document.querySelector('#nav-panel .panel-title').textContent).toBe('Conformité')
  expect(localStorage.getItem('tafarina-nav-rail')).toBe('0')
})

it('un clic sur l’espace déjà affiché replie le panneau', () => {
  renderAt('/incidents')
  fireEvent.click(within(sidebar()).getByRole('button', { name: 'Pratiques' }))
  expect(document.getElementById('nav-panel')).toBeNull()
})

it('rail seul : les entrées d’un espace passent dans un menu volant au survol', () => {
  localStorage.setItem('tafarina-nav-rail', '1')
  renderAt('/problems/3')
  const button = within(sidebar()).getByRole('button', { name: 'Pratiques' })
  fireEvent.mouseEnter(button.parentElement)
  const flyout = sidebar().querySelector('.rail-flyout')
  expect(within(flyout).getByText('Les pratiques de gestion des services')).toBeTruthy()
  expect(within(flyout).getByRole('link', { name: 'Problèmes' }).getAttribute('aria-current')).toBe('page')
  fireEvent.mouseLeave(button.parentElement)
  expect(sidebar().querySelector('.rail-flyout')).toBeNull()
})

it('le tiroir mobile montre les espaces en boutons et le panneau dessous, puis se ferme en naviguant', () => {
  localStorage.setItem('tafarina-nav-rail', '1')
  renderAt('/')
  fireEvent.click(screen.getByRole('button', { name: 'Ouvrir la navigation' }))
  const drawer = screen.getByRole('dialog', { name: 'Navigation' })
  // Même avec le rail seul sur le bureau, le tiroir reste déployé.
  expect(within(drawer).getByRole('group', { name: 'Espaces' })).toBeTruthy()
  fireEvent.click(within(drawer).getByRole('button', { name: 'Pratiques' }))
  fireEvent.click(within(drawer).getByRole('link', { name: 'Problèmes' }))
  expect(screen.queryByRole('dialog', { name: 'Navigation' })).toBeNull()
})

it('le menu du compte donne les préférences, le thème, la déconnexion et le code source', () => {
  renderAt('/')
  fireEvent.click(within(sidebar()).getByRole('button', { name: /^Votre compte/ }))
  const menu = document.getElementById('account-menu')
  expect(within(menu).getByRole('link', { name: 'Mes préférences' }).getAttribute('href')).toBe('/preferences')
  expect(within(menu).getByRole('button', { name: /Passer en mode/ })).toBeTruthy()
  expect(within(menu).getByRole('button', { name: 'Se déconnecter' })).toBeTruthy()
  expect(within(menu).getByRole('link', { name: /Code source/ })).toBeTruthy()
  fireEvent.keyDown(document, { key: 'Escape' })
  expect(document.getElementById('account-menu')).toBeNull()
  // Le lien vers le code source reste aussi au pied du panneau (AGPLv3, section 13).
  expect(within(document.getElementById('nav-panel')).getByRole('link', { name: /Code source/ })).toBeTruthy()
})
