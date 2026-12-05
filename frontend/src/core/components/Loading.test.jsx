import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import Loading from './Loading'

// Constat 89 (audit du 2026-11-30) : un chargement ressemble à un chargement — un squelette annoncé
// aux lecteurs d'écran, plus « Chargement… » en texte brut.
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'gest', role: 'Manager' }),
  api: { incidents: { get: () => new Promise(() => {}), transitions: () => Promise.resolve({}) } },
}))
vi.mock('../usePerimeters', () => ({ default: () => [], perimeterName: () => '' }))
afterEach(cleanup)

it('un squelette annoncé : rôle status, zone occupée, texte pour les lecteurs d’écran seulement', () => {
  render(<Loading lines={2} />)
  const zone = screen.getByRole('status')
  expect(zone.getAttribute('aria-busy')).toBe('true')
  expect(zone.querySelector('.sr-only').textContent).toBe('Chargement…')
  expect(zone.querySelectorAll('.skeleton[aria-hidden="true"]')).toHaveLength(2)
  expect(zone.querySelector('.skeleton-title')).toBeNull()
})

it('une page ou une fiche entière : un titre et des lignes', () => {
  render(<Loading page />)
  expect(screen.getByRole('status').querySelector('.skeleton-title')).toBeTruthy()
})

it('une fiche en chargement montre le squelette de page, pas un texte brut', async () => {
  const { default: RecordDetail } = await import('./RecordDetail')
  const { incidentConfig } = await import('../../modules/incident-management/config')
  render(<MemoryRouter initialEntries={['/incidents/9']}>
    <Routes><Route path="/incidents/:id" element={<RecordDetail config={incidentConfig} />} /></Routes></MemoryRouter>)
  const zone = screen.getByRole('status')
  expect(zone.getAttribute('aria-busy')).toBe('true')
  expect(zone.querySelector('.skeleton-title')).toBeTruthy()
  expect(document.querySelector('p')?.textContent ?? '').not.toBe('Chargement…')
})
