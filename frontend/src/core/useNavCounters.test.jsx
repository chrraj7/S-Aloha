import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import useNavCounters from './useNavCounters'
import { clearSession } from '../api'

const counters = vi.fn()
// La vraie `clearSession` (déconnexion, session expirée) est gardée : c'est elle que le changement de compte appelle.
vi.mock('../api', async importOriginal => ({ ...(await importOriginal()), api: { console: { counters: (...a) => counters(...a) } } }))

afterEach(() => { cleanup(); counters.mockReset() })

const Rail = ({ n }) => <p>{`${n} : ${useNavCounters(true, '/').staging ?? 'rien'}`}</p>

describe('Compteurs des files au changement de compte (NAV-04)', () => {
  it('après la déconnexion, le compte suivant lit ses propres compteurs', async () => {
    counters.mockImplementationOnce(() => Promise.resolve({ staging: 7 }))
      .mockImplementation(() => Promise.resolve({ staging: 2 }))
    const first = render(<Rail n="a" />)
    expect(await screen.findByText('a : 7')).toBeTruthy()
    first.unmount()
    clearSession()
    render(<Rail n="b" />)
    expect(await screen.findByText('b : 2')).toBeTruthy()
    expect(counters).toHaveBeenCalledTimes(2)
  })
})
