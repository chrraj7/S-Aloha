import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import Layout from './Layout'

// Groupes de modules (ADR-0027) : chaque groupe du registre a son espace dans le rail —
// Pratiques, Projets, Conformité — et le panneau ne montre que l'espace affiché.
vi.mock('../../api', () => ({ api: {}, getUser: () => ({ username: 'u', displayName: 'U', role: 'User' }) }))

beforeEach(() => localStorage.clear())
afterEach(cleanup)

const renderAt = (url) => render(
  <MemoryRouter initialEntries={[url]}><Routes><Route path="*" element={<Layout />} /></Routes></MemoryRouter>
)
const sidebar = () => document.querySelector('.sidebar')
const panel = () => document.getElementById('nav-panel')
const show = (space) => fireEvent.click(within(sidebar()).getByRole('button', { name: space }))

it('Évaluations est rangé dans l’espace Conformité, pas dans les pratiques ITIL', () => {
  renderAt('/')
  show('Compliance')
  expect(panel().querySelector('.panel-title').textContent).toBe('Compliance')
  expect(within(panel()).getByRole('link', { name: 'Assessments' })).toBeTruthy()
  expect(within(panel()).getByRole('link', { name: 'Notifications' })).toBeTruthy()
  show('Practices')
  expect(within(panel()).queryByRole('link', { name: 'Assessments' })).toBeNull()
  expect(within(panel()).getByRole('link', { name: 'Incidents' })).toBeTruthy()
})

it('Projets a son propre espace, hors des pratiques', () => {
  renderAt('/')
  show('Projects')
  expect(within(panel()).getByRole('link', { name: 'Projects' })).toBeTruthy()
  show('Practices')
  expect(within(panel()).queryByRole('link', { name: 'Projects' })).toBeNull()
})

it('la page ouverte affiche son espace et y reste marquée, même après un autre choix', () => {
  renderAt('/assessments/3')
  expect(panel().querySelector('.panel-title').textContent).toBe('Compliance')
  expect(within(panel()).getByRole('link', { name: 'Assessments' }).getAttribute('aria-current')).toBe('page')
  show('Practices')
  expect(within(sidebar()).getByRole('button', { name: 'Compliance' }).getAttribute('aria-current')).toBe('true')
})

it('reste utilisable sans stockage local (navigation privée)', () => {
  const get = vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => { throw new Error('bloqué') })
  const set = vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => { throw new Error('bloqué') })
  try {
    renderAt('/')
    expect(panel()).toBeTruthy()
    fireEvent.click(within(sidebar()).getByRole('button', { name: 'Collapse the panel' }))
    expect(panel()).toBeNull()
    show('Practices')
    expect(panel().querySelector('.panel-title').textContent).toBe('Practices')
  } finally { get.mockRestore(); set.mockRestore() }
})
