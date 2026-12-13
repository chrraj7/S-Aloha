import { describe, expect, it, vi } from 'vitest'

vi.mock('../../api', () => ({ api: {} }))
import { changeConfig } from './config'

describe('Changes: actual dates and review (CHG-14, CHG-15)', () => {
  it('offers the actual dates and the review on the record only', () => {
    const keys = changeConfig.fields.map(f => f.key)
    expect(keys).toEqual(expect.arrayContaining(['actualStart', 'actualEnd', 'pirNotes']))
    expect(changeConfig.fields.filter(f => ['actualStart', 'actualEnd', 'pirNotes'].includes(f.key)).every(f => f.create === false)).toBe(true)
  })

  it('flags an overrun of the planned end', () => {
    const meta = changeConfig.meta({ overrun: true, plannedEnd: '2026-10-20T18:00:00Z', actualEnd: '2026-10-20T21:00:00Z' }).filter(Boolean)
    expect(meta.some(m => m.startsWith('Overrun'))).toBe(true)
    expect(changeConfig.meta({ overrun: false }).filter(Boolean)).toEqual([])
  })
})
