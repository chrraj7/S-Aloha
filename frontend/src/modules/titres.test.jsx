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

// Audit de design, A26 : le sous-titre d'un registre dit ce qu'on y fait, sans réciter le référentiel ;
// le titre de la page est le libellé de son entrée de menu.
const configs = [incidentConfig, requestConfig, problemConfig, changeConfig, ciConfig, serviceConfig, agreementConfig([]), knowledgeConfig]
const menu = MODULES.flatMap(m => m.pages ?? [])
const labelOf = href => menu.find(e => e.href === href)?.label

describe('Registres : titres et sous-titres', () => {
  it('aucun sous-titre ne finit par « (ITIL) »', () => {
    for (const c of configs) expect(c.sub, c.title).not.toMatch(/\(ITIL\)/)
  })
  it('le registre des CI et les accords portent le titre de leur entrée de menu', () => {
    expect(ciConfig.title).toBe('Registre des CI')
    expect(labelOf(ciConfig.basePath)).toBe(ciConfig.title)
    const agreements = agreementConfig([])
    expect(agreements.title).toBe('Accords (SLA)')
    expect(labelOf(agreements.basePath)).toBe(agreements.title)
  })
})
