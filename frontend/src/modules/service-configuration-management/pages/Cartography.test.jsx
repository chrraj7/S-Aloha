import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Cartography from './Cartography'

// Le panneau de la carte est éprouvé à part (CmdbMapPanel.test.jsx) : ici, seuls les filtres au-dessus.
vi.mock('../map/CmdbMapPanel', () => ({ default: ({ children }) => <div>{children}</div> }))
vi.mock('../../../core/usePerimeters', () => ({ default: () => [] }))
vi.mock('../../../core/useServices', () => ({ default: () => [], serviceLabel: s => s.title }))
vi.mock('../../../api', () => ({ api: { configurationItems: {} } }))
afterEach(cleanup)

const at = path => render(<MemoryRouter initialEntries={[path]}><Cartography /></MemoryRouter>)

it('lot 10 : un bouton replie les filtres et dit combien sont réglés', () => {
  at('/configuration/map?tier=2&criticality=%C3%89lev%C3%A9e')
  const toggle = screen.getByRole('button', { name: 'Filtres (2)' })
  const bar = screen.getByRole('search', { name: 'Filtrer la cartographie' })
  expect(toggle.getAttribute('aria-expanded')).toBe('false')
  expect(toggle.getAttribute('aria-controls')).toBe(bar.id)
  expect(bar.parentElement.classList.contains('is-open')).toBe(false)
  fireEvent.click(toggle)
  expect(toggle.getAttribute('aria-expanded')).toBe('true')
  expect(toggle.textContent).toBe('Masquer les filtres (2)')
  expect(bar.parentElement.classList.contains('is-open')).toBe(true)
})

it('lot 10 : sans filtre réglé, le bouton dit seulement « Filtres » ; la carte d’un CI n’en a pas', () => {
  at('/configuration/map')
  expect(screen.getByRole('button', { name: 'Filtres' })).toBeTruthy()
  cleanup()
  at('/configuration/map?ci=4')
  expect(screen.queryByRole('button', { name: /Filtres/ })).toBeNull()
  expect(screen.queryByRole('search')).toBeNull()
})
