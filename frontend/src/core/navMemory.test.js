import { beforeEach, expect, it, vi } from 'vitest'
import { isPinned, noteVisit, resetNavMemory, togglePin, useNavMemory } from './navMemory'
import { clearSession, setUser } from '../api'
import { renderHook } from '@testing-library/react'

// NAV-06 : épinglés et récents, gardés dans le navigateur, par compte.
const signIn = (username) => setUser({ username, displayName: username, role: 'User' })
beforeEach(() => { localStorage.clear(); sessionStorage.clear(); resetNavMemory(); signIn('u') })
const stored = (key) => JSON.parse(localStorage.getItem(`${key}:u`))

it('les récents : la dernière fiche en tête, sans doublon, cinq au plus', () => {
  for (let i = 1; i <= 6; i++) noteVisit({ href: `/incidents/${i}`, reference: `INC-2026-000${i}`, title: `Incident ${i}` })
  noteVisit({ href: '/incidents/3', reference: 'INC-2026-0003', title: 'Incident 3' })
  expect(stored('tafarina-nav-recent').map((e) => e.href)).toEqual(['/incidents/3', '/incidents/6', '/incidents/5', '/incidents/4', '/incidents/2'])
})

it('épingler puis retirer ; huit épinglés au plus', () => {
  togglePin({ href: '/changes/schedule', label: 'Calendrier des changements' })
  expect(isPinned('/changes/schedule')).toBe(true)
  togglePin({ href: '/changes/schedule', label: 'Calendrier des changements' })
  expect(isPinned('/changes/schedule')).toBe(false)
  for (let i = 1; i <= 9; i++) togglePin({ href: `/projects/${i}`, label: `Projet ${i}` })
  expect(stored('tafarina-nav-pinned')).toHaveLength(8)
})

it('une valeur du stockage n’est jamais une adresse externe', () => {
  localStorage.setItem('tafarina-nav-pinned:u', JSON.stringify([
    { href: 'https://exemple.invalid', label: 'Externe' }, { href: '//exemple.invalid', label: 'Externe' },
    { href: '/reports', label: 'Reporting' }, { href: '/x' }, 'texte',
  ]))
  resetNavMemory()
  expect(isPinned('/reports')).toBe(true)
  expect(isPinned('https://exemple.invalid')).toBe(false)
  expect(isPinned('//exemple.invalid')).toBe(false)
  // Une adresse externe ne s'épingle pas non plus.
  togglePin({ href: 'javascript:alert(1)', label: 'Piège' })
  expect(stored('tafarina-nav-pinned') ?? []).not.toContainEqual(expect.objectContaining({ label: 'Piège' }))
})

it('stockage indisponible (navigation privée) : les listes restent en mémoire', () => {
  const get = vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => { throw new Error('bloqué') })
  const set = vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => { throw new Error('bloqué') })
  try {
    resetNavMemory()
    togglePin({ href: '/reports', label: 'Reporting' })
    expect(isPinned('/reports')).toBe(true)
  } finally { get.mockRestore(); set.mockRestore() }
})

it('poste partagé : le compte suivant ne lit rien des récents ni des épinglés du précédent', () => {
  // Décision du mainteneur du 2027-01-02 : une liste par compte dans ce navigateur.
  signIn('compte.a')
  noteVisit({ href: '/incidents/7', reference: 'INC-2026-0007', title: 'Fiche confidentielle de A' })
  togglePin({ href: '/problems/3', label: 'Problème épinglé par A' })
  clearSession()
  signIn('compte.b')
  const { result } = renderHook(() => useNavMemory())
  expect(result.current.recent).toEqual([])
  expect(result.current.pinned).toEqual([])
  expect(isPinned('/problems/3')).toBe(false)
  // A, de retour, retrouve les siens.
  clearSession()
  signIn('Compte.A')
  expect(isPinned('/problems/3')).toBe(true)
  expect(JSON.parse(localStorage.getItem('tafarina-nav-recent:compte.a'))[0].label).toBe('Fiche confidentielle de A')
})

it('les listes communes d’avant la clé par compte sont effacées et ne se lisent plus', () => {
  localStorage.setItem('tafarina-nav-recent', JSON.stringify([{ href: '/incidents/9', label: 'Ancienne liste commune' }]))
  localStorage.setItem('tafarina-nav-pinned', JSON.stringify([{ href: '/reports', label: 'Reporting' }]))
  resetNavMemory()
  expect(isPinned('/reports')).toBe(false)
  expect(localStorage.getItem('tafarina-nav-recent')).toBeNull()
  expect(localStorage.getItem('tafarina-nav-pinned')).toBeNull()
})

it('sans compte connecté, rien ne s’écrit dans le stockage', () => {
  sessionStorage.clear()
  resetNavMemory()
  togglePin({ href: '/reports', label: 'Reporting' })
  expect(Object.keys(localStorage).filter((k) => k.startsWith('tafarina-nav-'))).toEqual([])
})
