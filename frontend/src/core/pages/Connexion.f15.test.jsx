import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'

// F15 work, step 5e (page content audit, findings 83 and 84): after sign-in,
// back to the requested page, internal path only; sign-in failure announced.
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
  fireEvent.change(screen.getByLabelText('Username'), { target: { value: 'hery.rakoto' } })
  fireEvent.change(screen.getByLabelText('Password'), { target: { value: 'secret' } })
  fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))
}

it('finding 83: only an internal path is followed; another origin or the sign-in page itself lead back to the console', () => {
  expect(safeNext('/incidents/12?onglet=liens')).toBe('/incidents/12?onglet=liens')
  for (const bad of ['//exemple.org', '/\\exemple.org', 'https://exemple.org', 'javascript:alert(1)', '/login', '/login?next=/x', '/login#a', '', null, undefined])
    expect(safeNext(bad)).toBe('/')
  expect(loginUrl('/incidents/12?onglet=liens')).toBe('/login?next=%2Fincidents%2F12%3Fonglet%3Dliens')
  expect(loginUrl('/')).toBe('/login')
  expect(loginUrl('/login')).toBe('/login')
})

it('finding 83: after sign-in, the requested page opens', async () => {
  login.mockResolvedValue({ username: 'hery.rakoto', role: 'User' })
  at('/login?next=%2Fincidents%2F12')
  signIn()
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/incidents/12'))
  expect(login).toHaveBeenCalledWith('hery.rakoto', 'secret')
})

it('finding 83: a return address from another origin leads to the console', async () => {
  login.mockResolvedValue({ username: 'hery.rakoto', role: 'User' })
  at('/login?next=%2F%2Fexemple.org')
  signIn()
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/'))
})

it('finding 84: the sign-in failure is announced', async () => {
  login.mockRejectedValue(new Error('Username ou mot de passe incorrect.'))
  at('/login')
  signIn()
  expect((await screen.findByRole('alert')).textContent).toBe('Username ou mot de passe incorrect.')
  expect(screen.queryByTestId('where')).toBeNull()
})
