import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// F15, constat 71 (audit du 2026-11-30) : le cycle de l'article et ses versions sont dans la colonne
// de contexte de sa fiche.
const article = { id: 5, reference: 'KB-2026-0005', title: 'Réinitialiser un mot de passe', status: 'Published', articleType: 'Procedure',
  content: 'Steps', ownerType: 'User', ownerId: 'gest', perimeterId: 1, createdByDisplayName: 'U', createdAt: '2026-11-30T08:00:00Z',
  reviewDate: '2027-11-30T00:00:00Z', version: 2 }
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'gest', role: 'Manager' }),
  api: {
    knowledge: { get: () => Promise.resolve({ ...article }), transitions: () => Promise.resolve({}),
      usage: () => Promise.resolve({ incidents: 2, requests: 0 }), myFeedback: () => Promise.resolve(null),
      versions: () => Promise.resolve([{ version: 1, publishedAt: '2026-11-01T08:00:00Z', publishedBy: 'gest', authors: 'gest', title: 't', content: 'c' }]) },
    services: { list: () => Promise.resolve([]) },
    links: { list: () => Promise.resolve([]) },
    comments: { list: () => Promise.resolve({ comments: [] }) },
    attachments: { list: () => Promise.resolve({ enabled: false, items: [] }) },
  },
}))
vi.mock('../../../core/usePerimeters', () => ({ default: () => [], perimeterName: () => '' }))
vi.mock('../../../core/useManagerOn', () => ({ default: () => true }))
const { default: ArticleDetail } = await import('./ArticleDetail')
afterEach(cleanup)

it('constat 71 : le cycle de l’article et ses versions dans la colonne de contexte', async () => {
  render(<MemoryRouter initialEntries={['/knowledge/5']}>
    <Routes><Route path="/knowledge/:id" element={<ArticleDetail />} /></Routes></MemoryRouter>)
  // La fiche s'ouvre sur la lecture : la colonne accompagne les informations.
  await screen.findByRole('heading', { name: 'KB-2026-0005 — Réinitialiser un mot de passe' })
  const aside = screen.getByRole('complementary', { name: 'Context', hidden: true })
  expect(within(aside).getByRole('heading', { name: 'Article lifecycle', hidden: true })).toBeTruthy()
  expect(await within(aside).findByRole('region', { name: 'Published versions', hidden: true })).toBeTruthy()
  // KB-10 : l'onglet de lecture porte son nom anglais.
  // La fiche s'ouvre sur cet onglet : le libellé préféré de la configuration doit être le même.
  expect(screen.getByRole('tab', { name: 'Reading', hidden: true }).getAttribute('aria-selected')).toBe('true')
})
