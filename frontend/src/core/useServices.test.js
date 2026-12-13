import { describe, expect, it } from 'vitest'
import { withServices } from './useServices'

const services = [{ id: 1, title: 'Messagerie', status: 'In service' }, { id: 2, title: 'Fax', status: 'Retired' }]

describe('Catalogue service (SLM-10)', () => {
  it('replaces the free text with the choice of service', () => {
    const c = withServices({ fields: [{ key: 'title' }, { key: 'affectedService' }] }, services)
    expect(c.fields.map(f => f.key)).toEqual(['title', 'serviceId'])
    expect(c.fields[1].options).toEqual([{ value: 1, label: 'Messagerie' }, { value: 2, label: 'Fax (retired)' }])
    expect(c.fields[1].numeric).toBe(true)
  })

  it('adds the choice of service after the given field', () => {
    const c = withServices({ fields: [{ key: 'title' }, { key: 'requestedItem' }, { key: 'owner' }] }, services, 'requestedItem')
    expect(c.fields.map(f => f.key)).toEqual(['title', 'requestedItem', 'serviceId', 'owner'])
  })
})
