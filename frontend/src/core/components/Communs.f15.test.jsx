import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import CopyButton, { copyText } from './CopyButton'
import Notice from './Notice'
import { confirmAction } from './ConfirmDialog'

// F15 work, steps 5a and 5b (page content audit, findings 73, 88, 92): "Copy"
// that confirms, shared feedback message, shared confirmation dialog.
const clipboard = navigator.clipboard
afterEach(() => {
  cleanup()
  Object.defineProperty(navigator, 'clipboard', { value: clipboard, configurable: true })
  delete document.execCommand
  vi.useRealTimers()
})
const withClipboard = writeText => Object.defineProperty(navigator, 'clipboard', { value: writeText && { writeText }, configurable: true })

it('finding 73: "Copy" says "Copied", announces it, then goes back to its label', async () => {
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] })
  const writeText = vi.fn(() => Promise.resolve())
  withClipboard(writeText)
  render(<CopyButton text="sat_jeton" label="Copy the token" />)
  await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Copy the token' })) })
  expect(writeText).toHaveBeenCalledWith('sat_jeton')
  expect(screen.getByRole('button', { name: 'Copied ✓' })).toBeTruthy()
  expect(screen.getByRole('status').textContent).toBe('Copied to the clipboard.')
  await act(async () => { vi.advanceTimersByTime(2000) })
  expect(screen.getByRole('button', { name: 'Copy the token' })).toBeTruthy()
  expect(screen.getByRole('status').textContent).toBe('')
})

it('finding 73: without a clipboard (http address), copying goes through a selection; otherwise a message says so', async () => {
  withClipboard(null)
  document.execCommand = vi.fn(() => true)
  expect(await copyText('abc')).toBe(true)
  expect(document.execCommand).toHaveBeenCalledWith('copy')
  // The fallback text area does not stay in the page.
  expect(document.querySelector('textarea')).toBeNull()

  document.execCommand = vi.fn(() => false)
  render(<CopyButton text="https://s-aloha.test/mcp" />)
  await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Copy' })) })
  expect(screen.getByRole('alert').textContent).toBe('Copy impossible here: select the text and copy it (Ctrl C).')
  expect(screen.getByRole('button', { name: 'Copy' })).toBeTruthy()
})

it('finding 73: a clipboard refusal also goes through the selection', async () => {
  withClipboard(vi.fn(() => Promise.reject(new Error('refusé'))))
  document.execCommand = vi.fn(() => true)
  expect(await copyText('abc')).toBe(true)
})

it('finding 88: an error is announced at once, the rest without interrupting reading; nothing without text', () => {
  const { container, rerender } = render(<Notice tone="error">Échec</Notice>)
  expect(screen.getByRole('alert').className).toBe('error')
  rerender(<Notice tone="ok">Saved.</Notice>)
  expect(screen.getByRole('status').className).toBe('notice ok')
  rerender(<Notice tone="warn">Attention.</Notice>)
  expect(screen.getByRole('status').className).toBe('notice warn')
  rerender(<Notice>Pour information.</Notice>)
  expect(screen.getByRole('status').className).toBe('notice info')
  rerender(<Notice msg={{ ok: true, text: 'Preferences saved.' }} />)
  expect(screen.getByRole('status').textContent).toBe('Preferences saved.')
  rerender(<Notice msg={{ ok: false, text: 'Refusé.' }} />)
  expect(screen.getByRole('alert').textContent).toBe('Refusé.')
  rerender(<Notice msg={null} />)
  expect(container.innerHTML).toBe('')
  rerender(<Notice tone="error">{''}</Notice>)
  expect(container.innerHTML).toBe('')
})

it('finding 92: the dialog names the action, puts the focus on "Cancel", closes with Escape without acting and gives the focus back', async () => {
  render(<button type="button">Delete…</button>)
  const opener = screen.getByRole('button', { name: 'Delete…' })
  opener.focus()
  let answer
  act(() => { confirmAction({ title: 'Delete “Agences” from the vault?', body: 'Les tâches perdent leur accès.', confirmLabel: 'Delete', danger: true }).then(a => { answer = a }) })
  const dialog = await screen.findByRole('alertdialog', { name: 'Delete “Agences” from the vault?' })
  expect(dialog.getAttribute('aria-modal')).toBe('true')
  // The identifier comes from useId (A27): we check what it designates, not its value.
  expect(document.getElementById(dialog.getAttribute('aria-describedby')).textContent).toBe('Les tâches perdent leur accès.')
  expect(dialog.className).toBe('modal')
  expect(within(dialog).getByRole('button', { name: 'Delete' }).className).toBe('btn danger')
  expect(document.activeElement.textContent).toBe('Cancel')
  fireEvent.keyDown(window, { key: 'Escape' })
  await waitFor(() => expect(answer).toBe(false))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
  expect(document.activeElement).toBe(opener)
})

it('finding 92: confirming returns true; a click outside the dialog cancels it; without danger, the dialog is neutral', async () => {
  let answer
  act(() => { confirmAction({ title: 'Switch on “MCP server” ?', confirmLabel: 'Switch on' }).then(a => { answer = a }) })
  let dialog = await screen.findByRole('alertdialog', { name: 'Switch on “MCP server” ?' })
  expect(dialog.className).toBe('modal neutral')
  expect(dialog.getAttribute('aria-describedby')).toBeNull()
  fireEvent.click(within(dialog).getByRole('button', { name: 'Switch on' }))
  await waitFor(() => expect(answer).toBe(true))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())

  act(() => { confirmAction({ title: 'Couper “MCP server” ?', confirmLabel: 'Couper' }).then(a => { answer = a }) })
  dialog = await screen.findByRole('alertdialog', { name: 'Couper “MCP server” ?' })
  fireEvent.click(dialog.parentElement)
  await waitFor(() => expect(answer).toBe(false))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
})
