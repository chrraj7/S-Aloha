import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import NotificationBell from './NotificationBell'

const read = vi.fn(() => Promise.resolve())
const readAll = vi.fn(() => Promise.resolve())
vi.mock('../../api', () => ({
  api: { notifications: {
    list: () => Promise.resolve({ unread: 1, items: [
      { id: 5, targetType: 'incident', targetId: 12, reference: 'INC-2026-0012', title: 'Imprimante', event: 'Confié à vous',
        actorDisplayName: 'Marc', createdAt: '2026-10-13T08:00:00Z', read: false }] }),
    read: (...a) => read(...a), readAll: (...a) => readAll(...a),
  } },
}))

afterEach(() => { cleanup(); read.mockClear(); readAll.mockClear() })

describe('Cloche des notifications (SOC-21)', () => {
  it('affiche le compteur, et une notification ouverte est lue puis mène à la fiche', async () => {
    render(<MemoryRouter initialEntries={['/']}><Routes>
      <Route path="/" element={<NotificationBell />} />
      <Route path="/incidents/12" element={<p>Fiche INC</p>} />
    </Routes></MemoryRouter>)
    const bell = await screen.findByRole('button', { name: 'Notifications : 1 non lue(s)' })
    fireEvent.click(bell)
    fireEvent.click(screen.getByText('Confié à vous'))
    await waitFor(() => expect(read).toHaveBeenCalledWith(5))
    expect(await screen.findByText('Fiche INC')).toBeTruthy()
  })

  // Constat du mainteneur (2026-12-21) : le panneau ne se fermait que par un second clic sur la cloche.
  it('le panneau se ferme par Échap, le focus revenant à la cloche, et par un clic ailleurs', async () => {
    render(<MemoryRouter><p>Ailleurs</p><NotificationBell /></MemoryRouter>)
    const bell = await screen.findByRole('button', { name: 'Notifications : 1 non lue(s)' })
    fireEvent.click(bell)
    expect(screen.getByRole('dialog', { name: 'Notifications' })).toBeTruthy()
    fireEvent.keyDown(document, { key: 'Escape' })
    expect(screen.queryByRole('dialog')).toBeNull()
    expect(document.activeElement).toBe(bell)
    expect(bell.getAttribute('aria-expanded')).toBe('false')
    fireEvent.click(bell)
    // Un clic dans le panneau ne le ferme pas ; un clic ailleurs, si.
    fireEvent.mouseDown(screen.getByText('Confié à vous'))
    expect(screen.getByRole('dialog', { name: 'Notifications' })).toBeTruthy()
    fireEvent.mouseDown(screen.getByText('Ailleurs'))
    expect(screen.queryByRole('dialog')).toBeNull()
    // La cloche le ferme toujours.
    fireEvent.click(bell)
    fireEvent.click(bell)
    expect(screen.queryByRole('dialog')).toBeNull()
  })

  it('affiche une alerte si « Tout marquer lu » échoue', async () => {
    readAll.mockImplementationOnce(() => Promise.reject(new Error('Service indisponible')))
    render(<MemoryRouter><NotificationBell /></MemoryRouter>)
    fireEvent.click(await screen.findByRole('button', { name: 'Notifications : 1 non lue(s)' }))
    fireEvent.click(screen.getByRole('button', { name: 'Tout marquer lu' }))
    expect((await screen.findByRole('alert')).textContent).toBe('Service indisponible')
  })
})
