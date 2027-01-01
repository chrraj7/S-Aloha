import React from 'react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import usePerimeters from './usePerimeters'
import { clearSession } from '../api'

const mine = vi.fn()
// La vraie `clearSession` (déconnexion, session expirée) est gardée : c'est elle que le changement de compte appelle.
// Imports fixes, sans `vi.resetModules()` : le module simulé resterait lié à la première instance des caches.
vi.mock('../api', async importOriginal => ({ ...(await importOriginal()), api: { perimeters: { mine: (...a) => mine(...a) } } }))

beforeEach(() => clearSession())
afterEach(() => { cleanup(); mine.mockReset() })

const Form = ({ n }) => <p>{`${n} : ${usePerimeters().map(p => `${p.name} (${p.role})`).join(', ') || 'aucun'}`}</p>

// Déconnexion puis connexion d'un autre compte dans le même onglet, sans rechargement de la page.
describe('Mes périmètres au changement de compte (PER-03, PER-04)', () => {
  it('après la déconnexion, le compte suivant lit ses propres périmètres', async () => {
    mine.mockImplementationOnce(() => Promise.resolve([{ id: 1, name: 'Direction', role: 'Manager' }]))
      .mockImplementation(() => Promise.resolve([{ id: 2, name: 'Réseau', role: 'User' }]))
    const first = render(<Form n="a" />)
    expect(await screen.findByText('a : Direction (Manager)')).toBeTruthy()
    first.unmount()
    clearSession()
    render(<Form n="b" />)
    expect(await screen.findByText('b : Réseau (User)')).toBeTruthy()
    expect(mine).toHaveBeenCalledTimes(2)
  })

  it('une réponse demandée avant la déconnexion et arrivée après n’est ni affichée ni gardée', async () => {
    let answerFirst
    mine.mockImplementationOnce(() => new Promise(r => { answerFirst = r }))
      .mockImplementation(() => Promise.resolve([{ id: 2, name: 'Réseau', role: 'User' }]))
    const first = render(<Form n="a" />)
    expect(screen.getByText('a : aucun')).toBeTruthy()
    first.unmount()
    clearSession()
    render(<Form n="b" />)
    expect(await screen.findByText('b : Réseau (User)')).toBeTruthy()
    answerFirst([{ id: 1, name: 'Direction', role: 'Manager' }])
    await new Promise(r => setTimeout(r, 0))
    expect(screen.getByText('b : Réseau (User)')).toBeTruthy()
    render(<Form n="c" />)
    expect(await screen.findByText('c : Réseau (User)')).toBeTruthy()
    expect(mine).toHaveBeenCalledTimes(2)
  })
})
