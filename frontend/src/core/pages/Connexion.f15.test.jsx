import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'

// Chantier F15, étape 5e (audit du contenu des pages, constats 83 et 84) : après la connexion,
// retour à la page demandée, chemin interne seulement ; échec de connexion annoncé.
const login = vi.fn()
vi.mock('../../api', async () => {
  const actual = await vi.importActual('../../api')
  return { ...actual, api: { login: (...a) => login(...a) }, setUser: vi.fn() }
})
vi.mock('../features', () => ({ refreshFeatures: vi.fn() }))
afterEach(() => { cleanup(); login.mockReset() })

const { safeNext, loginUrl } = await import('../../api')
const { default: Login } = await import('./Login')

function Where() { const l = useLocation(); return <output data-testid="where">{l.pathname + l.search}</output> }
const at = url => render(<MemoryRouter initialEntries={[url]}><Routes>
  <Route path="/login" element={<Login />} />
  <Route path="*" element={<Where />} />
</Routes></MemoryRouter>)
const signIn = () => {
  fireEvent.change(screen.getByLabelText('Identifiant'), { target: { value: 'hery.rakoto' } })
  fireEvent.change(screen.getByLabelText('Mot de passe'), { target: { value: 'secret' } })
  fireEvent.click(screen.getByRole('button', { name: 'Se connecter' }))
}

it('constat 83 : seul un chemin interne est suivi ; une autre origine ou la connexion elle-même ramènent à la console', () => {
  expect(safeNext('/incidents/12?onglet=liens')).toBe('/incidents/12?onglet=liens')
  for (const bad of ['//exemple.org', '/\\exemple.org', 'https://exemple.org', 'javascript:alert(1)', '/login', '/login?next=/x', '/login#a', '', null, undefined])
    expect(safeNext(bad)).toBe('/')
  expect(loginUrl('/incidents/12?onglet=liens')).toBe('/login?next=%2Fincidents%2F12%3Fonglet%3Dliens')
  expect(loginUrl('/')).toBe('/login')
  expect(loginUrl('/login')).toBe('/login')
})

it('constat 83 : après la connexion, la page demandée s’ouvre', async () => {
  login.mockResolvedValue({ username: 'hery.rakoto', role: 'User' })
  at('/login?next=%2Fincidents%2F12')
  signIn()
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/incidents/12'))
  expect(login).toHaveBeenCalledWith('hery.rakoto', 'secret')
})

it('constat 83 : une adresse de retour d’une autre origine mène à la console', async () => {
  login.mockResolvedValue({ username: 'hery.rakoto', role: 'User' })
  at('/login?next=%2F%2Fexemple.org')
  signIn()
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/'))
})

it('constat 84 : l’échec de connexion est annoncé', async () => {
  login.mockRejectedValue(new Error('Identifiant ou mot de passe incorrect.'))
  at('/login')
  signIn()
  expect((await screen.findByRole('alert')).textContent).toBe('Identifiant ou mot de passe incorrect.')
  expect(screen.queryByTestId('where')).toBeNull()
})
