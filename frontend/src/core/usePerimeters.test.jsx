import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'

const mine = vi.fn()
vi.mock('../api', () => ({ api: { perimeters: { mine: (...a) => mine(...a) } } }))

afterEach(() => { cleanup(); mine.mockReset() })

describe('Mes périmètres (PER-03, PER-04)', () => {
  // #962 : seule la réponse était gardée ; plusieurs formulaires montés ensemble faisaient chacun la demande.
  it('trois formulaires montés ensemble ne font qu’une lecture', async () => {
    vi.resetModules()
    mine.mockImplementation(() => Promise.resolve([{ id: 1, name: 'Organisation', role: 'Manager' }]))
    const { default: usePerimeters } = await import('./usePerimeters')
    const Form = ({ n }) => <p>{`${n} : ${usePerimeters().map(p => p.name).join(', ')}`}</p>
    render(<><Form n="a" /><Form n="b" /><Form n="c" /></>)
    expect(await screen.findByText('c : Organisation')).toBeTruthy()
    expect(screen.getByText('a : Organisation')).toBeTruthy()
    expect(mine).toHaveBeenCalledTimes(1)
  })

  it('après un échec, la liste reste vide et une page suivante redemande', async () => {
    vi.resetModules()
    mine.mockImplementationOnce(() => Promise.reject(new Error('indisponible')))
      .mockImplementation(() => Promise.resolve([{ id: 2, name: 'Réseau', role: 'User' }]))
    const { default: usePerimeters } = await import('./usePerimeters')
    const Form = ({ n }) => <p>{`${n} : ${usePerimeters().map(p => p.name).join(', ') || 'aucun'}`}</p>
    const first = render(<><Form n="a" /><Form n="b" /></>)
    expect(await screen.findByText('b : aucun')).toBeTruthy()
    await new Promise(r => setTimeout(r, 0))
    expect(mine).toHaveBeenCalledTimes(1)
    first.unmount()
    render(<Form n="c" />)
    expect(await screen.findByText('c : Réseau')).toBeTruthy()
    expect(mine).toHaveBeenCalledTimes(2)
  })
})
