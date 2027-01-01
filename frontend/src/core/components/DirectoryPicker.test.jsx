import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { act, cleanup, fireEvent, render, screen } from '@testing-library/react'
import DirectoryPicker from './DirectoryPicker'
import { api } from '../../api'

// #941 : choisir une personne sans souris (WCAG 2.1.1), et distinguer « aucun résultat » d'un annuaire injoignable.
vi.mock('../../api', () => ({ api: { directory: { search: vi.fn() } } }))
afterEach(() => { cleanup(); vi.clearAllMocks() })

const PEOPLE = [
  { type: 'User', id: 'hery.rakoto', displayName: 'Hery Rakoto' },
  { type: 'User', id: 'lova.rabe', displayName: 'Lova Rabe' },
]

const type = async (input, text) => { await act(async () => { fireEvent.change(input, { target: { value: text } }) }) }

it('#941 : les flèches parcourent les résultats, Entrée choisit l’option active', async () => {
  api.directory.search.mockResolvedValue(PEOPLE)
  const onPick = vi.fn()
  render(<DirectoryPicker onPick={onPick} label="Responsable" />)
  const input = screen.getByRole('combobox', { name: 'Responsable' })
  await type(input, 'ra')
  expect(input.getAttribute('aria-expanded')).toBe('true')
  const options = screen.getAllByRole('option')
  expect(options).toHaveLength(2)

  fireEvent.keyDown(input, { key: 'ArrowDown' })
  fireEvent.keyDown(input, { key: 'ArrowDown' })
  expect(input.getAttribute('aria-activedescendant')).toBe(options[1].id)
  expect(options[1].getAttribute('aria-selected')).toBe('true')
  fireEvent.keyDown(input, { key: 'ArrowUp' })
  expect(input.getAttribute('aria-activedescendant')).toBe(options[0].id)

  const enter = new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true })
  act(() => { input.dispatchEvent(enter) })
  expect(enter.defaultPrevented).toBe(true)   // n'envoie pas le formulaire qui contient le champ
  expect(onPick).toHaveBeenCalledWith(PEOPLE[0])
  expect(screen.queryByRole('option')).toBeNull()
})

it('#941 : Échap ferme la liste sans fermer la boîte qui contient le champ', async () => {
  api.directory.search.mockResolvedValue(PEOPLE)
  const outer = vi.fn()
  render(<div onKeyDown={outer}><DirectoryPicker onPick={() => {}} /></div>)
  const input = screen.getByRole('combobox')
  await type(input, 'ra')
  const escape = new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true })
  act(() => { input.dispatchEvent(escape) })
  expect(escape.defaultPrevented).toBe(true)   // closesBox (useFocusTrap.js) laisse la boîte ouverte
  expect(screen.queryByRole('option')).toBeNull()
  expect(input.getAttribute('aria-expanded')).toBe('false')
  expect(outer).not.toHaveBeenCalled()
  // Liste fermée : Échap revient à la boîte.
  fireEvent.keyDown(input, { key: 'Escape' })
  expect(outer).toHaveBeenCalledTimes(1)
})

it('#941 : « aucun résultat » et « annuaire injoignable » se disent différemment', async () => {
  render(<DirectoryPicker onPick={() => {}} />)
  const input = screen.getByRole('combobox')
  api.directory.search.mockResolvedValue([])
  await type(input, 'zz')
  expect(screen.getByRole('status').textContent).toBe('Aucun résultat dans l’annuaire.')

  api.directory.search.mockRejectedValue(new Error('HTTP 503'))
  await type(input, 'zzz')
  expect(screen.getByRole('alert').textContent).toMatch(/Annuaire injoignable/)
  expect(screen.queryByRole('status')).toBeNull()
})

it('#941 : Flèche haut sans option active mène à la dernière, Flèche bas à la première', async () => {
  const three = [...PEOPLE, { type: 'User', id: 'soa.randria', displayName: 'Soa Randria' }]
  api.directory.search.mockResolvedValue(three)
  render(<DirectoryPicker onPick={() => {}} />)
  const input = screen.getByRole('combobox')
  await type(input, 'ra')
  const options = screen.getAllByRole('option')
  fireEvent.keyDown(input, { key: 'ArrowUp' })
  expect(input.getAttribute('aria-activedescendant')).toBe(options[2].id)

  // Nouvelle saisie : plus rien d'actif ; Flèche bas repart de la première.
  await type(input, 'ran')
  expect(input.getAttribute('aria-activedescendant')).toBeNull()
  fireEvent.keyDown(input, { key: 'ArrowDown' })
  expect(input.getAttribute('aria-activedescendant')).toBe(screen.getAllByRole('option')[0].id)
})
