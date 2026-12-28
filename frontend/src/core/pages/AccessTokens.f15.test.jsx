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
  expect(await screen.findByRole('heading', { name: /Créez un jeton/ })).toBeTruthy()
  expect(screen.getByRole('heading', { name: /Configurez votre assistant/ })).toBeTruthy()
  expect(screen.getByRole('heading', { name: /Vérifiez/ })).toBeTruthy()
  const config = JSON.parse(screen.getByTestId('mcp-config').textContent)
  expect(config).toEqual({ mcpServers: { tafarina: { type: 'http', url: server, headers: { Authorization: 'Bearer <votre jeton>' } } } })
  expect(screen.getByText('Remplacez <votre jeton> par le jeton créé à l’étape 1.')).toBeTruthy()
  expect(screen.getByText('Ce que l’assistant pourra lire')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Copier l’adresse' })).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Copier la configuration' })).toBeTruthy()
})

it('constat 72 : le jeton créé remplit la configuration tant qu’il est affiché, et n’y reste pas ensuite', async () => {
  let list = []
  api.tokens = {
    mine: vi.fn(() => Promise.resolve(list)),
    create: vi.fn(dto => { list = [token({ name: dto.name })]; return Promise.resolve({ token: list[0], secret: 'sat_une-fois' }) }),
  }
  render(<AccessTokens />)
  fireEvent.change(await screen.findByLabelText('Nom du jeton'), { target: { value: 'Éditeur' } })
  fireEvent.click(screen.getByRole('button', { name: 'Créer un jeton' }))
  await waitFor(() => expect(screen.getByTestId('mcp-config').textContent).toContain('Bearer sat_une-fois'))
  expect(screen.getByText('Le jeton créé y figure déjà.')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Copier le jeton' })).toBeTruthy()
  fireEvent.click(screen.getByRole('button', { name: 'J’ai copié le jeton' }))
  expect(screen.getByTestId('mcp-config').textContent).toContain('Bearer <votre jeton>')
  expect(document.body.textContent).not.toContain('sat_une-fois')
  expect(mcpConfig('u', 't')).toContain('"Authorization": "Bearer t"')
})

it('constat 72 : « Vérifier » relit la liste et dit si un appel est arrivé', async () => {
  let list = []
  api.tokens = { mine: vi.fn(() => Promise.resolve(list)) }
  render(<AccessTokens />)
  const verify = await screen.findByRole('button', { name: 'Vérifier' })
  fireEvent.click(verify)
  expect((await screen.findByText(/Aucun jeton actif : créez-en un/)).getAttribute('role')).toBe('status')
  list = [token()]
  fireEvent.click(verify)
  expect(await screen.findByText(/Aucun appel reçu pour l’instant/)).toBeTruthy()
  list = [token(), token({ id: 8, name: 'Poste', lastUsedAt: '2026-12-01T09:30:00Z' })]
  fireEvent.click(verify)
  expect(await screen.findByText(/Ça marche : le serveur a reçu un appel avec le jeton « Poste »/)).toBeTruthy()
  expect(api.tokens.mine).toHaveBeenCalledTimes(4)
})

it('constat 74 : une erreur est annoncée (role="alert")', async () => {
  api.tokens = { mine: vi.fn(() => Promise.reject(new Error('Le serveur MCP n’est pas activé.'))) }
  render(<AccessTokens />)
  expect((await screen.findByRole('alert')).textContent).toBe('Le serveur MCP n’est pas activé.')
})

it('constat 74 : les préférences présentent l’accès de l’assistant, la fonctionnalité activée seulement', async () => {
  api.preferences = { mail: () => Promise.resolve({ mode: 'Aucun', address: null, mailEnabled: true }) }
  resetFeatures()
  api.features = () => Promise.resolve(['mcp-server'])
  render(<MemoryRouter><Preferences /></MemoryRouter>)
  const card = (await screen.findByRole('heading', { name: 'Interroger Tafarina depuis votre assistant' })).closest('.card')
  expect(within(card).getByRole('link', { name: 'Mettre en route ou gérer mes jetons' }).getAttribute('href')).toBe('/preferences/tokens')
  expect(screen.getByText('Vos notifications par courriel et l’accès de votre assistant à Tafarina.')).toBeTruthy()
  cleanup()
  resetFeatures()
  api.features = () => Promise.resolve([])
  render(<MemoryRouter><Preferences /></MemoryRouter>)
  expect(await screen.findByText('Vos notifications par courriel.')).toBeTruthy()
  expect(screen.queryByRole('heading', { name: 'Interroger Tafarina depuis votre assistant' })).toBeNull()
})
