import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Cartography from './Cartography'

// The map panel is tested separately (CmdbMapPanel.test.jsx): here, only the filters above it.
vi.mock('../map/CmdbMapPanel', () => ({ default: ({ children }) => <div>{children}</div> }))
vi.mock('../../../core/usePerimeters', () => ({ default: () => [] }))
vi.mock('../../../core/useServices', () => ({ default: () => [], serviceLabel: s => s.title }))
vi.mock('../../../api', () => ({ api: { configurationItems: {} } }))
afterEach(cleanup)

const at = path => render(<MemoryRouter initialEntries={[path]}><Cartography /></MemoryRouter>)

it('batch 10: a button collapses the filters and says how many are set', () => {
  at('/configuration/map?tier=2&criticality=%C3%89lev%C3%A9e')
  const toggle = screen.getByRole('button', { name: 'Filters (2)' })
  const bar = screen.getByRole('search', { name: 'Filter the service map' })
  expect(toggle.getAttribute('aria-expanded')).toBe('false')
  expect(toggle.getAttribute('aria-controls')).toBe(bar.id)
  expect(bar.parentElement.classList.contains('is-open')).toBe(false)
  fireEvent.click(toggle)
  expect(toggle.getAttribute('aria-expanded')).toBe('true')
  expect(toggle.textContent).toBe('Hide the filters (2)')
  expect(bar.parentElement.classList.contains('is-open')).toBe(true)
})

it('batch 10: without a filter set, the button only says "Filters"; the map of a CI has none', () => {
  at('/configuration/map')
  expect(screen.getByRole('button', { name: 'Filters' })).toBeTruthy()
  cleanup()
  at('/configuration/map?ci=4')
  expect(screen.queryByRole('button', { name: /Filters/ })).toBeNull()
  expect(screen.queryByRole('search')).toBeNull()
})
