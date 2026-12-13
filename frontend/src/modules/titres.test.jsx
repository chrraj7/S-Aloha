import { describe, expect, it, vi } from 'vitest'

vi.mock('../api', () => ({ api: {}, getUser: () => null }))

import { MODULES } from './registry'
import { incidentConfig } from './incident-management/config'
import { requestConfig } from './service-request-management/config'
import { problemConfig } from './problem-management/config'
import { changeConfig } from './change-enablement/config'
import { ciConfig } from './service-configuration-management/config'
import { serviceConfig, agreementConfig } from './service-level-management/config'
import { knowledgeConfig } from './knowledge-management/config'

// Design audit, A26: the subtitle of a register says what is done there, without reciting the framework;
// the title of the page is the label of its menu entry.
const configs = [incidentConfig, requestConfig, problemConfig, changeConfig, ciConfig, serviceConfig, agreementConfig([]), knowledgeConfig]
const menu = MODULES.flatMap(m => m.pages ?? [])
const labelOf = href => menu.find(e => e.href === href)?.label

describe('Registers: titles and subtitles', () => {
  it('no subtitle ends with "(ITIL)"', () => {
    for (const c of configs) expect(c.sub, c.title).not.toMatch(/\(ITIL\)/)
  })
  it('the CI register and the agreements carry the title of their menu entry', () => {
    expect(ciConfig.title).toBe('CI register')
    expect(labelOf(ciConfig.basePath)).toBe(ciConfig.title)
    const agreements = agreementConfig([])
    expect(agreements.title).toBe('Agreements (SLA)')
    expect(labelOf(agreements.basePath)).toBe(agreements.title)
  })
})
