import { expect, it } from 'vitest'
// Design audit of 2026-12-11, A15: numbers are written in the interface's style (en-GB).
it('numberFr: thousands separator, decimal point, decimals fixed on request', async () => {
  const { numberFr } = await import('./fields')
  const plain = s => s.replace(/[  ]/g, ' ')
  expect(plain(numberFr(250000))).toBe('250,000')
  expect(numberFr(99.8)).toBe('99.8')
  expect(numberFr('99.8')).toBe('99.8')
  expect(numberFr(29, 1)).toBe('29.0')
  expect(numberFr(8.74, 1)).toBe('8.7')
  expect(numberFr('')).toBe('')
  expect(numberFr('n/a')).toBe('n/a')
})
