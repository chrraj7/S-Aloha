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

// Registre réel (ADR-0027). L'espace Réglages réunit Mon compte (tous), Paramétrage (gestionnaires,
// avec « Découverte du réseau », CFG-46) et Administration (Admin). Une section sans entrée visible
// pour le rôle ne s'affiche pas (ni titre ni filet).
it.each([
  ['Admin', ['Mon compte', 'Paramétrage', 'Administration']],
  ['Manager', ['Mon compte', 'Paramétrage']],
  ['User', ['Mon compte']],
])('registre réel : dans Réglages, un %s voit les sections %j, jamais une section vide', (r, expected) => {
  role = r
  render(<MemoryRouter initialEntries={['/preferences']}><Routes><Route path="*" element={<Layout />} /></Routes></MemoryRouter>)
  expect(titles()).toEqual(expected)
  // Le rail garde les mêmes espaces pour tous ; l'Assistance attend une fonctionnalité activée.
  expect(spaces()).toEqual(['Pilotage', 'Reconstruction', 'Cartographie', 'Conformité', 'Pratiques', 'Projets', 'Réglages'])
})
