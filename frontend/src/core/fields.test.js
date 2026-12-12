import { expect, it } from 'vitest'
// Audit de design du 2026-12-11, A15 : les nombres s'écrivent à la française.
it('numberFr : espace des milliers, virgule décimale, décimales fixées sur demande', async () => {
  const { numberFr } = await import('./fields')
  const plain = s => s.replace(/[  ]/g, ' ')
  expect(plain(numberFr(250000))).toBe('250 000')
  expect(numberFr(99.8)).toBe('99,8')
  expect(numberFr('99.8')).toBe('99,8')
  expect(numberFr(29, 1)).toBe('29,0')
  expect(numberFr(8.74, 1)).toBe('8,7')
  expect(numberFr('')).toBe('')
  expect(numberFr('n/a')).toBe('n/a')
})
