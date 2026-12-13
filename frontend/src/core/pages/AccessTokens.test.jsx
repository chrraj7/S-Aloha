import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import AccessTokens from './AccessTokens'

const token = { id: 7, name: 'Éditeur', username: 'tech.mcp', displayName: 'Tech MCP', createdAt: '2026-11-24T10:00:00Z', expiresAt: '2026-12-24T10:00:00Z', lastUsedAt: null }
const api = vi.hoisted(() => ({ tokens: {} }))
vi.mock('../../api', () => ({ api }))
afterEach(() => { cleanup(); vi.restoreAllMocks() })

it('MCP-03: the created token is shown only once; the list never shows it; revocation', async () => {
  let list = []
  api.tokens = {
    mine: vi.fn(() => Promise.resolve(list)),
    create: vi.fn(dto => { list = [{ ...token, name: dto.name }]; return Promise.resolve({ token: list[0], secret: 'sat_secret-une-time(s)' }) }),
    revoke: vi.fn(() => { list = []; return Promise.resolve() }),
  }
  render(<AccessTokens />)
  expect(await screen.findByText('No active token.')).toBeTruthy()
  expect(screen.getByText('Create a token').disabled).toBe(true)
  fireEvent.change(screen.getByLabelText('Token name'), { target: { value: ' Éditeur ' } })
  fireEvent.change(screen.getByLabelText('Duration'), { target: { value: '90' } })
  fireEvent.click(screen.getByText('Create a token'))
  await waitFor(() => expect(api.tokens.create).toHaveBeenCalledWith({ name: 'Éditeur', days: 90 }))
  expect((await screen.findByTestId('token-secret')).textContent).toBe('sat_secret-une-time(s)')
  expect(await screen.findByText('never')).toBeTruthy()   // last use
  fireEvent.click(screen.getByText('I have copied the token'))
  expect(screen.queryByTestId('token-secret')).toBeNull()
  expect(document.body.textContent).not.toContain('sat_secret-une-time(s)')

  // F15, finding 92: the revocation is confirmed in the shared dialog.
  fireEvent.click(screen.getByRole('button', { name: 'Revoke the token “Éditeur”' }))
  const dialog = await screen.findByRole('alertdialog', { name: 'Revoke the token “Éditeur”?' })
  fireEvent.click(within(dialog).getByRole('button', { name: 'Revoke' }))
  await waitFor(() => expect(api.tokens.revoke).toHaveBeenCalledWith(7))
  expect(await screen.findByText('No active token.')).toBeTruthy()
})

it('MCP-03: the Admin sees the tokens of all accounts and revokes them, without creating any', async () => {
  api.tokens = { all: vi.fn(() => Promise.resolve([token])), revokeAny: vi.fn(() => Promise.resolve()) }
  render(<AccessTokens admin />)
  expect(await screen.findByText('Tech MCP')).toBeTruthy()
  expect(screen.queryByText('Create a token')).toBeNull()
  fireEvent.click(screen.getByRole('button', { name: 'Revoke the token “Éditeur”' }))
  const dialog = await screen.findByRole('alertdialog', { name: 'Revoke the token “Éditeur”?' })
  fireEvent.click(within(dialog).getByRole('button', { name: 'Revoke' }))
  await waitFor(() => expect(api.tokens.revokeAny).toHaveBeenCalledWith(7))
})
