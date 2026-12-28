import { beforeEach, expect, it, vi } from 'vitest'
import { isPinned, noteVisit, resetNavMemory, togglePin } from './navMemory'

// NAV-06 : épinglés et récents, gardés dans le navigateur.
beforeEach(() => { localStorage.clear(); resetNavMemory() })
const stored = (key) => JSON.parse(localStorage.getItem(key))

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
  localStorage.setItem('tafarina-nav-pinned', JSON.stringify([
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
