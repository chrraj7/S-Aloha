import { describe, expect, it } from 'vitest'
import { serviceConfig } from './service-level-management/config'
import { ciConfig } from './service-configuration-management/config'

// English edition: the examples of the forms are written in English ("E.g.:"), like their labels.
const placeholder = (config, key) => config.fields.find(f => f.key === key)?.placeholder

describe('English edition: examples of the forms', () => {
  it('SLM-14: the service hours example reads in English', () => {
    expect(placeholder(serviceConfig, 'serviceHours')).toBe('E.g.: Mon–Fri 7am–7pm')
  })

  it('a CI name example starts with "E.g.:"', () => {
    expect(placeholder(ciConfig, 'title')).toBe('E.g.: srv-erp-01')
  })
})
