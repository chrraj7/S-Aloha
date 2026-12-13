import { beforeEach, expect, it, vi } from 'vitest'
import { isPinned, noteVisit, resetNavMemory, togglePin } from './navMemory'

// NAV-06: pinned and recent items, kept in the browser.
beforeEach(() => { localStorage.clear(); resetNavMemory() })
const stored = (key) => JSON.parse(localStorage.getItem(key))

it('the recent items: the last record first, without duplicates, five at most', () => {
  for (let i = 1; i <= 6; i++) noteVisit({ href: `/incidents/${i}`, reference: `INC-2026-000${i}`, title: `Incident ${i}` })
  noteVisit({ href: '/incidents/3', reference: 'INC-2026-0003', title: 'Incident 3' })
  expect(stored('s-aloha-nav-recent').map((e) => e.href)).toEqual(['/incidents/3', '/incidents/6', '/incidents/5', '/incidents/4', '/incidents/2'])
})

it('pin then unpin; eight pinned items at most', () => {
  togglePin({ href: '/changes/schedule', label: 'Change schedule' })
  expect(isPinned('/changes/schedule')).toBe(true)
  togglePin({ href: '/changes/schedule', label: 'Change schedule' })
  expect(isPinned('/changes/schedule')).toBe(false)
  for (let i = 1; i <= 9; i++) togglePin({ href: `/projects/${i}`, label: `Project ${i}` })
  expect(stored('s-aloha-nav-pinned')).toHaveLength(8)
})

it('a stored value is never an external address', () => {
  localStorage.setItem('s-aloha-nav-pinned', JSON.stringify([
    { href: 'https://exemple.invalid', label: 'Externe' }, { href: '//exemple.invalid', label: 'Externe' },
    { href: '/reports', label: 'Reporting' }, { href: '/x' }, 'texte',
  ]))
  resetNavMemory()
  expect(isPinned('/reports')).toBe(true)
  expect(isPinned('https://exemple.invalid')).toBe(false)
  expect(isPinned('//exemple.invalid')).toBe(false)
  // An external address cannot be pinned either.
  togglePin({ href: 'javascript:alert(1)', label: 'Piège' })
  expect(stored('s-aloha-nav-pinned') ?? []).not.toContainEqual(expect.objectContaining({ label: 'Piège' }))
})

it('storage unavailable (private browsing): the lists stay in memory', () => {
  const get = vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => { throw new Error('bloqué') })
  const set = vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => { throw new Error('bloqué') })
  try {
    resetNavMemory()
    togglePin({ href: '/reports', label: 'Reporting' })
    expect(isPinned('/reports')).toBe(true)
  } finally { get.mockRestore(); set.mockRestore() }
})
