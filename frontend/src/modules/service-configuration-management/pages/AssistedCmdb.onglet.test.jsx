import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { act, cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import AssistedCmdb from './AssistedCmdb'

// #1018 : une analyse en cours se relisait toutes les 10 secondes, même onglet caché.
const analyses = vi.fn(() => Promise.resolve([{ id: 8, perimeterId: 7, perimeterName: 'Siège', tasks: ['normalize'], wholePerimeter: true,
  itemCount: 40, status: 'En cours', proposalCount: 0, rejectedCount: 0, requestedBy: 'Hery Rakoto', requestedAt: '2026-11-24T08:00:00Z' }]))
vi.mock('../../../api', () => ({
  api: {
    perimeters: { mine: () => Promise.resolve([{ id: 7, name: 'Siège', role: 'Manager' }]) },
    assistedCmdb: {
      analyses: () => analyses(),
      settings: () => Promise.resolve({ tasks: ['normalize'], maxItems: 500, stagingHelp: true }),
      proposals: () => Promise.resolve([]),
    },
  },
  getUser: () => ({ role: 'Manager' }),
}))

let hidden = false
beforeEach(() => {
  // Seuls l'intervalle et l'horloge sont simulés : les promesses et l'attente de waitFor restent réelles.
  vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval', 'Date'] })
  Object.defineProperty(document, 'hidden', { configurable: true, get: () => hidden })
})
afterEach(() => { cleanup(); vi.useRealTimers(); vi.clearAllMocks(); hidden = false })

const show = async visible => {
  hidden = !visible
  await act(async () => { document.dispatchEvent(new Event('visibilitychange')) })
}
const wait = async ms => { await act(async () => { vi.advanceTimersByTime(ms) }) }
// waitFor ne relance ses essais que par setInterval, simulé ici : sans changement du DOM, il n'essayait qu'une fois, et
// l'intervalle de la page, posé par un effet, pouvait arriver après l'horloge avancée (main rouge du 2027-01-02, #1064).
// Les essais se relancent donc par setTimeout, réel, et l'horloge n'avance qu'une fois l'intervalle posé.
const until = async check => {
  for (let i = 0; i < 100; i++) {
    try { return check() } catch { await act(() => new Promise(resolve => setTimeout(resolve, 10))) }
  }
  return check()
}
const polling = () => until(() => expect(vi.getTimerCount()).toBe(1))

it('#1018 : une analyse en cours ne se relit pas onglet caché, et se relit au retour sur l’onglet', async () => {
  render(<MemoryRouter><AssistedCmdb /></MemoryRouter>)
  expect(await screen.findByText(/dont 1 en cours/)).toBeTruthy()
  await polling()
  expect(analyses).toHaveBeenCalledTimes(1)

  // Onglet visible : une lecture toutes les 10 secondes.
  await wait(10000)
  await until(() => expect(analyses).toHaveBeenCalledTimes(2))

  // Onglet caché : aucune lecture pendant une minute.
  await show(false)
  await wait(60000)
  await act(async () => { await Promise.resolve() })
  expect(analyses).toHaveBeenCalledTimes(2)

  // Retour sur l'onglet : la liste, vieille de plus de 10 secondes, se relit aussitôt.
  await show(true)
  await until(() => expect(analyses).toHaveBeenCalledTimes(3))
})

it('#1018 : un retour rapide sur l’onglet ne relit pas une liste lue il y a moins de 10 secondes', async () => {
  render(<MemoryRouter><AssistedCmdb /></MemoryRouter>)
  expect(await screen.findByText(/dont 1 en cours/)).toBeTruthy()
  await polling()
  await show(false)
  await wait(3000)
  await show(true)
  await act(async () => { await Promise.resolve() })
  expect(analyses).toHaveBeenCalledTimes(1)
})
