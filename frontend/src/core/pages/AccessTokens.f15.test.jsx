import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

// Chantier F15, étape 5a (audit du contenu des pages, constats 72 à 74) : mise en route du serveur
// MCP en trois étapes, configuration préremplie, vérification par la dernière utilisation ;
// préférences présentées.
const token = (extra = {}) => ({ id: 7, name: 'Éditeur', createdAt: '2026-11-24T10:00:00Z', expiresAt: '2026-12-24T10:00:00Z', lastUsedAt: null, ...extra })
const api = vi.hoisted(() => ({ tokens: {}, preferences: {}, features: () => Promise.resolve([]) }))
vi.mock('../../api', () => ({ api }))
afterEach(() => { cleanup(); vi.restoreAllMocks() })

const { default: AccessTokens, mcpConfig } = await import('./AccessTokens')
const { default: Preferences } = await import('./Preferences')
const { resetFeatures } = await import('../features')
const server = `${window.location.origin}/mcp`

it('constat 72 : trois étapes ; la configuration porte l’adresse et un jeton à remplacer', async () => {
  api.tokens = { mine: vi.fn(() => Promise.resolve([])) }
  render(<AccessTokens />)
  expect(await screen.findByRole('heading', { name: /Create your token/ })).toBeTruthy()
  expect(screen.getByRole('heading', { name: /Configure your assistant/ })).toBeTruthy()
  expect(screen.getByRole('heading', { name: /Check/ })).toBeTruthy()
  const config = JSON.parse(screen.getByTestId('mcp-config').textContent)
  expect(config).toEqual({ mcpServers: { 's-aloha': { type: 'http', url: server, headers: { Authorization: 'Bearer <your token>' } } } })
  expect(screen.getByText('Replace <your token> with the token created in step 1.')).toBeTruthy()
  expect(screen.getByText('What the assistant will be able to read')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Copy the address' })).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Copy the configuration' })).toBeTruthy()
})

it('constat 72 : le jeton créé remplit la configuration tant qu’il est affiché, et n’y reste pas ensuite', async () => {
  let list = []
  api.tokens = {
    mine: vi.fn(() => Promise.resolve(list)),
    create: vi.fn(dto => { list = [token({ name: dto.name })]; return Promise.resolve({ token: list[0], secret: 'sat_une-time(s)' }) }),
  }
  render(<AccessTokens />)
  fireEvent.change(await screen.findByLabelText('Token name'), { target: { value: 'Éditeur' } })
  fireEvent.click(screen.getByRole('button', { name: 'Create a token' }))
  await waitFor(() => expect(screen.getByTestId('mcp-config').textContent).toContain('Bearer sat_une-time(s)'))
  expect(screen.getByText('The token created is already in it.')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Copy the token' })).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'I have copied the token' }))
  expect(screen.getByTestId('mcp-config').textContent).toContain('Bearer <your token>')
  expect(document.body.textContent).not.toContain('sat_une-time(s)')
  expect(mcpConfig('u', 't')).toContain('"Authorization": "Bearer t"')
})

it('constat 72 : « Vérifier » relit la liste et dit si un appel est arrivé', async () => {
  let list = []
  api.tokens = { mine: vi.fn(() => Promise.resolve(list)) }
  render(<AccessTokens />)
  const verify = await screen.findByRole('button', { name: 'Check' })
  fireEvent.click(verify)
  expect((await screen.findByText(/No active token: create one/)).getAttribute('role')).toBe('status')
  list = [token()]
  fireEvent.click(verify)
  expect(await screen.findByText(/No call received yet/)).toBeTruthy()
  list = [token(), token({ id: 8, name: 'Workstation', lastUsedAt: '2026-12-01T09:30:00Z' })]
  fireEvent.click(verify)
  expect(await screen.findByText(/It works: the server received a call with the token “Workstation”/)).toBeTruthy()
  expect(api.tokens.mine).toHaveBeenCalledTimes(4)
})

it('constat 74 : une erreur est annoncée (role="alert")', async () => {
  api.tokens = { mine: vi.fn(() => Promise.reject(new Error('Le serveur MCP n’est pas activé.'))) }
  render(<AccessTokens />)
  expect((await screen.findByRole('alert')).textContent).toBe('Le serveur MCP n’est pas activé.')
})

it('constat 74 : les préférences présentent l’accès de l’assistant, la fonctionnalité activée seulement', async () => {
  api.preferences = { mail: () => Promise.resolve({ mode: 'None', address: null, mailEnabled: true }) }
  resetFeatures()
  api.features = () => Promise.resolve(['mcp-server'])
  render(<MemoryRouter><Preferences /></MemoryRouter>)
  const card = (await screen.findByRole('heading', { name: 'Query S-Aloha from your assistant' })).closest('.card')
  expect(within(card).getByRole('link', { name: 'Set up or manage my tokens' }).getAttribute('href')).toBe('/preferences/tokens')
  expect(screen.getByText('Your email notifications and your assistant\'s access to S-Aloha.')).toBeTruthy()
  cleanup()
  resetFeatures()
  api.features = () => Promise.resolve([])
  render(<MemoryRouter><Preferences /></MemoryRouter>)
  expect(await screen.findByText('Your email notifications.')).toBeTruthy()
  expect(screen.queryByRole('heading', { name: 'Query S-Aloha from your assistant' })).toBeNull()
})
