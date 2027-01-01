import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { api } from '../../api'
import History from './History'

vi.mock('../../api', () => ({ api: { audit: { page: vi.fn(), origins: vi.fn() } } }))

// 150 saisies, puis une proposition appliquée, la plus ancienne : elle n'est pas sur la première page.
const LINES = [
  ...Array.from({ length: 150 }, (_, i) => ({ id: 200 - i, at: '2026-11-23T08:00:00Z', authorDisplayName: 'Fara Rasoa', action: 'Modification',
    field: 'title', oldValue: '', newValue: `Titre ${150 - i}`, origin: 'Saisie' })),
  { id: 1, at: '2026-11-22T08:00:00Z', authorDisplayName: 'Fara Rasoa', action: 'Modification',
    field: 'category', oldValue: '', newValue: 'Messagerie', origin: 'Tri assisté des tickets' }
]

beforeEach(() => {
  api.audit.origins.mockResolvedValue(['Saisie', 'Tri assisté des tickets'])
  api.audit.page.mockImplementation(async (type, id, { page, size, origin }) => {
    const found = LINES.filter(l => !origin || l.origin === origin)
    return { total: found.length, items: found.slice((page - 1) * size, page * size) }
  })
})
afterEach(cleanup)

it('filtre par origine dans tout l’historique, pas dans la page affichée (OPT-08)', async () => {
  render(<History type="incident" id={1} />)
  expect(await screen.findByText('Titre 150')).toBeTruthy()
  expect(screen.queryByText('Messagerie')).toBeNull()
  expect(screen.queryByText('Saisie', { selector: '.badge' })).toBeNull()
  fireEvent.change(await screen.findByLabelText('Origine'), { target: { value: 'Tri assisté des tickets' } })
  expect(await screen.findByText('Messagerie')).toBeTruthy()
  expect(screen.getByText('Tri assisté des tickets', { selector: '.badge' })).toBeTruthy()
  expect(screen.queryByText('Titre 150')).toBeNull()
})

it('parcourt l’historique par pages de 100, et le filtre ramène à la première (SOC-20)', async () => {
  render(<History type="incident" id={1} />)
  expect(await screen.findByText('1–100 sur 151')).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: /Suivant/ }))
  expect(await screen.findByText('101–151 sur 151')).toBeTruthy()
  expect(screen.getByText('Messagerie')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Origine'), { target: { value: 'Saisie' } })
  expect(await screen.findByText('1–100 sur 150')).toBeTruthy()
})
