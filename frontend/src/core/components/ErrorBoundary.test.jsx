import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import Layout from './Layout'
import ErrorBoundary from './ErrorBoundary'

vi.mock('../../api', () => ({ api: {}, getUser: () => ({ username: 'u', displayName: 'U', role: 'User' }) }))

const Boom = () => { throw new Error('api.me.mailPreferences is not a function') }

// React logs the caught error: of no interest in the test output.
beforeEach(() => vi.spyOn(console, 'error').mockImplementation(() => {}))
afterEach(() => { cleanup(); vi.restoreAllMocks() })

it('a page that crashes shows a message, the navigation stays, and changing page rearms the guard', () => {
  render(
    <MemoryRouter initialEntries={['/preferences']}>
      <Routes>
        <Route path="/" element={<Layout />}>
          <Route path="preferences" element={<Boom />} />
          <Route path="reports" element={<p>Tableau de bord</p>} />
        </Route>
      </Routes>
    </MemoryRouter>
  )
  const alert = screen.getByRole('alert')
  expect(within(alert).getByText('This page could not be displayed')).toBeTruthy()
  expect(within(alert).getByText('api.me.mailPreferences is not a function')).toBeTruthy()

  // The open page is in the Settings space: we switch to Steering to reach Reporting (ADR-0027).
  const sidebar = document.querySelector('.sidebar')
  fireEvent.click(within(sidebar).getByRole('button', { name: 'Steering' }))
  fireEvent.click(within(sidebar).getByRole('link', { name: 'Reporting' }))
  expect(screen.queryByRole('alert')).toBeNull()
  expect(screen.getByText('Tableau de bord')).toBeTruthy()
})

it('the root guard replaces the blank page', () => {
  render(<ErrorBoundary level="app"><Boom /></ErrorBoundary>)
  expect(screen.getByText('S-Aloha could not be displayed')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Reload the page' })).toBeTruthy()
})
