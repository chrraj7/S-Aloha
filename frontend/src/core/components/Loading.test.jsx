import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import Loading from './Loading'

// Finding 89 (2026-11-30 audit): a loading state looks like a loading state — a skeleton announced
// to screen readers, no more "Loading…" as raw text.
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'gest', role: 'Manager' }),
  api: { incidents: { get: () => new Promise(() => {}), transitions: () => Promise.resolve({}) } },
}))
vi.mock('../usePerimeters', () => ({ default: () => [], perimeterName: () => '' }))
afterEach(cleanup)

it('an announced skeleton: status role, busy area, text for screen readers only', () => {
  render(<Loading lines={2} />)
  const zone = screen.getByRole('status')
  expect(zone.getAttribute('aria-busy')).toBe('true')
  expect(zone.querySelector('.sr-only').textContent).toBe('Loading…')
  expect(zone.querySelectorAll('.skeleton[aria-hidden="true"]')).toHaveLength(2)
  expect(zone.querySelector('.skeleton-title')).toBeNull()
})

it('a whole page or record: a title and lines', () => {
  render(<Loading page />)
  expect(screen.getByRole('status').querySelector('.skeleton-title')).toBeTruthy()
})

it('a loading record shows the page skeleton, not a raw text', async () => {
  const { default: RecordDetail } = await import('./RecordDetail')
  const { incidentConfig } = await import('../../modules/incident-management/config')
  render(<MemoryRouter initialEntries={['/incidents/9']}>
    <Routes><Route path="/incidents/:id" element={<RecordDetail config={incidentConfig} />} /></Routes></MemoryRouter>)
  const zone = screen.getByRole('status')
  expect(zone.getAttribute('aria-busy')).toBe('true')
  expect(zone.querySelector('.skeleton-title')).toBeTruthy()
  expect(document.querySelector('p')?.textContent ?? '').not.toBe('Loading…')
})
