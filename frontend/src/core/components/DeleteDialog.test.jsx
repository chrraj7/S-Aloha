import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import RecordDetail from './RecordDetail'

vi.mock('../../api', () => ({
  getUser: () => ({ username: 'u', displayName: 'U', role: 'Admin' }),
  api: { links: { list: () => Promise.resolve([]) } }
}))

const remove = vi.fn(() => Promise.resolve(null))
const config = {
  title: 'Changements', basePath: '/changes', linkType: 'change', fields: [],
  statuses: [{ value: 'Nouveau' }],
  api: {
    get: () => Promise.resolve({ id: 7, reference: 'CHG-2026-0007', title: 'Test', status: 'Nouveau',
      createdByDisplayName: 'U', createdAt: '2026-10-07T08:00:00Z' }),
    transitions: () => Promise.resolve({ Nouveau: [] }),
    deletion: () => Promise.resolve({ id: 7, reference: 'CHG-2026-0007', title: 'Test',
      impacts: [{ label: 'liens vers d\'autres enregistrements', count: 2 }, { label: 'décisions du CAB', count: 1 }] }),
    remove: (...a) => remove(...a),
  }
}

afterEach(() => { cleanup(); remove.mockClear() })
// Fiche cible (F15, étape 6) : la suppression de l'Admin est dans « ⋯ Plus ».
const supprimer = async () => {
  fireEvent.click(await screen.findByText('⋯ Plus'))
  const item = screen.getByRole('button', { name: 'Supprimer…' })
  expect(item.className).toBe('more-menu-item danger')
  fireEvent.click(item)
}

const open = () => render(
  <MemoryRouter initialEntries={['/changes/7']}>
    <Routes>
      <Route path="/changes/:id" element={<RecordDetail config={config} />} />
      <Route path="/changes" element={<p>Registre</p>} />
    </Routes>
  </MemoryRouter>)

// SOC-14 : la confirmation rappelle la référence et compte ce qui part avec la suppression.
it('la suppression demande confirmation, liste ce qui part avec et revient au registre', async () => {
  open()
  await supprimer()
  const dialog = await screen.findByRole('alertdialog')
  expect(dialog.textContent).toContain('CHG-2026-0007')
  expect(dialog.textContent).toContain('2 liens vers d\'autres enregistrements')
  expect(dialog.textContent).toContain('1 décisions du CAB')
  // Le focus est posé par un effet, après le rendu : on l'attend.
  await waitFor(() => expect(document.activeElement.textContent).toBe('Annuler'))
  fireEvent.click(screen.getByRole('button', { name: 'Supprimer définitivement' }))
  await waitFor(() => expect(remove).toHaveBeenCalledWith(7))
  expect(await screen.findByText('Registre')).toBeTruthy()
})

it('Annuler ou Échap ferme sans rien supprimer', async () => {
  open()
  await supprimer()
  await screen.findByRole('alertdialog')
  // L'écoute d'Échap est posée par le même effet que le focus : l'attendre avant d'appuyer.
  await waitFor(() => expect(document.activeElement.textContent).toBe('Annuler'))
  fireEvent.keyDown(window, { key: 'Escape' })
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
  expect(remove).not.toHaveBeenCalled()
})

// #1017 : pendant la suppression, Échap ne ferme pas plus que le clic sur le fond ; deux boîtes ont chacune leurs
// identifiants, et chacune est nommée par son propre titre.
it('pendant la suppression, Échap ne ferme pas la boîte', async () => {
  const { default: DeleteDialog } = await import('./DeleteDialog')
  const onClose = vi.fn()
  render(<DeleteDialog reference="CHG-2026-0007" onConfirm={() => new Promise(() => {})} onClose={onClose} />)
  fireEvent.click(screen.getByRole('button', { name: 'Supprimer définitivement' }))
  expect(await screen.findByRole('button', { name: 'En cours…' })).toBeTruthy()
  fireEvent.keyDown(window, { key: 'Escape' })
  fireEvent.click(document.querySelector('.modal-backdrop'))
  expect(onClose).not.toHaveBeenCalled()
})

it('deux boîtes rendues ensemble ont chacune leur titre et leur texte', async () => {
  const { default: DeleteDialog } = await import('./DeleteDialog')
  render(<><DeleteDialog reference="CHG-2026-0007" onConfirm={() => {}} onClose={() => {}} />
    <DeleteDialog heading="Fusionner les doublons ?" onConfirm={() => {}} onClose={() => {}} /></>)
  const [a, b] = screen.getAllByRole('alertdialog')
  expect(a.getAttribute('aria-labelledby')).not.toBe(b.getAttribute('aria-labelledby'))
  expect(a.getAttribute('aria-describedby')).not.toBe(b.getAttribute('aria-describedby'))
  expect(screen.getByRole('alertdialog', { name: 'Supprimer CHG-2026-0007 ?' })).toBe(a)
  expect(screen.getByRole('alertdialog', { name: 'Fusionner les doublons ?' })).toBe(b)
})
