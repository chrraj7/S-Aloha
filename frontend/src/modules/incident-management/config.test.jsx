import { describe, expect, it, vi } from 'vitest'

vi.mock('../../api', () => ({ api: {} }))
import { incidentConfig } from './config'
import { toForm, toPayload } from '../../core/components/RecordForm'

// Body sent by RecordDetail when the record is saved (keep, then the form fields).
const saved = (record) => ({ ...(incidentConfig.keep?.(record) ?? {}), ...toPayload(incidentConfig.fields, toForm(incidentConfig.fields, record)) })

describe('Saved incident record (INC-27)', () => {
  it('sends back the observed start, absent from the form, without clearing it', () => {
    const record = { id: 3, title: 'Supervision: lien WAN coupé', impact: 'Medium', urgency: 'Medium', channel: 'Monitoring',
      occurredAt: '2026-11-03T06:12:00Z', status: 'New' }
    expect(saved(record).occurredAt).toBe('2026-11-03T06:12:00Z')
  })

  it('sends back a missing observed start as it is (null)', () => {
    expect(saved({ id: 4, title: 'Sans début', impact: 'Low', urgency: 'Low', occurredAt: null, status: 'New' }).occurredAt).toBeNull()
  })
})
