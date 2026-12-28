import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import CopyButton, { copyText } from './CopyButton'
import Notice from './Notice'
import { confirmAction } from './ConfirmDialog'

// Chantier F15, étapes 5a et 5b (audit du contenu des pages, constats 73, 88, 92) : « Copier »
// qui confirme, message de retour commun, boîte de confirmation commune.
const clipboard = navigator.clipboard
afterEach(() => {
  cleanup()
  Object.defineProperty(navigator, 'clipboard', { value: clipboard, configurable: true })
  delete document.execCommand
  vi.useRealTimers()
})
const withClipboard = writeText => Object.defineProperty(navigator, 'clipboard', { value: writeText && { writeText }, configurable: true })

it('constat 73 : « Copier » dit « Copié », l’annonce, puis revient à son libellé', async () => {
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] })
  const writeText = vi.fn(() => Promise.resolve())
  withClipboard(writeText)
  render(<CopyButton text="sat_jeton" label="Copier le jeton" />)
  await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Copier le jeton' })) })
  expect(writeText).toHaveBeenCalledWith('sat_jeton')
  expect(screen.getByRole('button', { name: 'Copié ✓' })).toBeTruthy()
  expect(screen.getByRole('status').textContent).toBe('Copié dans le presse-papiers.')
  await act(async () => { vi.advanceTimersByTime(2000) })
  expect(screen.getByRole('button', { name: 'Copier le jeton' })).toBeTruthy()
  expect(screen.getByRole('status').textContent).toBe('')
})

it('constat 73 : sans presse-papiers (adresse en http), la copie passe par une sélection ; sinon un message le dit', async () => {
  withClipboard(null)
  document.execCommand = vi.fn(() => true)
  expect(await copyText('abc')).toBe(true)
  expect(document.execCommand).toHaveBeenCalledWith('copy')
  // La zone de texte de secours ne reste pas dans la page.
  expect(document.querySelector('textarea')).toBeNull()

  document.execCommand = vi.fn(() => false)
  render(<CopyButton text="https://tafarina.test/mcp" />)
  await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Copier' })) })
  expect(screen.getByRole('alert').textContent).toBe('Copie impossible ici : sélectionnez le texte et copiez-le (Ctrl C).')
  expect(screen.getByRole('button', { name: 'Copier' })).toBeTruthy()
})

it('constat 73 : un refus du presse-papiers passe aussi par la sélection', async () => {
  withClipboard(vi.fn(() => Promise.reject(new Error('refusé'))))
  document.execCommand = vi.fn(() => true)
  expect(await copyText('abc')).toBe(true)
})

it('constat 88 : une erreur est annoncée tout de suite, le reste sans couper la lecture ; rien sans texte', () => {
  const { container, rerender } = render(<Notice tone="error">Échec</Notice>)
  expect(screen.getByRole('alert').className).toBe('error')
  rerender(<Notice tone="ok">Enregistré.</Notice>)
  expect(screen.getByRole('status').className).toBe('notice ok')
  rerender(<Notice tone="warn">Attention.</Notice>)
  expect(screen.getByRole('status').className).toBe('notice warn')
  rerender(<Notice>Pour information.</Notice>)
  expect(screen.getByRole('status').className).toBe('notice info')
  rerender(<Notice msg={{ ok: true, text: 'Préférences enregistrées.' }} />)
  expect(screen.getByRole('status').textContent).toBe('Préférences enregistrées.')
  rerender(<Notice msg={{ ok: false, text: 'Refusé.' }} />)
  expect(screen.getByRole('alert').textContent).toBe('Refusé.')
  rerender(<Notice msg={null} />)
  expect(container.innerHTML).toBe('')
  rerender(<Notice tone="error">{''}</Notice>)
  expect(container.innerHTML).toBe('')
})

it('constat 92 : la boîte nomme l’action, met le focus sur « Annuler », se ferme par Échap sans agir et rend le focus', async () => {
  render(<button type="button">Supprimer…</button>)
  const opener = screen.getByRole('button', { name: 'Supprimer…' })
  opener.focus()
  let answer
  act(() => { confirmAction({ title: 'Supprimer « Agences » du coffre ?', body: 'Les tâches perdent leur accès.', confirmLabel: 'Supprimer', danger: true }).then(a => { answer = a }) })
  const dialog = await screen.findByRole('alertdialog', { name: 'Supprimer « Agences » du coffre ?' })
  expect(dialog.getAttribute('aria-modal')).toBe('true')
  // L'identifiant vient de useId (A27) : on vérifie ce qu'il désigne, pas sa valeur.
  expect(document.getElementById(dialog.getAttribute('aria-describedby')).textContent).toBe('Les tâches perdent leur accès.')
  expect(dialog.className).toBe('modal')
  expect(within(dialog).getByRole('button', { name: 'Supprimer' }).className).toBe('btn danger')
  expect(document.activeElement.textContent).toBe('Annuler')
  fireEvent.keyDown(window, { key: 'Escape' })
  await waitFor(() => expect(answer).toBe(false))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
  expect(document.activeElement).toBe(opener)
})

it('constat 92 : confirmer rend vrai ; un clic hors de la boîte l’annule ; sans danger, la boîte est neutre', async () => {
  let answer
  act(() => { confirmAction({ title: 'Activer « Serveur MCP » ?', confirmLabel: 'Activer' }).then(a => { answer = a }) })
  let dialog = await screen.findByRole('alertdialog', { name: 'Activer « Serveur MCP » ?' })
  expect(dialog.className).toBe('modal neutral')
  expect(dialog.getAttribute('aria-describedby')).toBeNull()
  fireEvent.click(within(dialog).getByRole('button', { name: 'Activer' }))
  await waitFor(() => expect(answer).toBe(true))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())

  act(() => { confirmAction({ title: 'Couper « Serveur MCP » ?', confirmLabel: 'Couper' }).then(a => { answer = a }) })
  dialog = await screen.findByRole('alertdialog', { name: 'Couper « Serveur MCP » ?' })
  fireEvent.click(dialog.parentElement)
  await waitFor(() => expect(answer).toBe(false))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
})
