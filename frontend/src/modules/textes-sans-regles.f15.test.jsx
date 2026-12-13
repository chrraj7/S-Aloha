import { expect, it, vi } from 'vitest'

// F15 work, step 5i (page content audit, findings 25 and 94): a rule identifier
// ("(CFG-40)", "(DRG-05)") is an internal reference, meaningless to the user; no text
// displayed by the configurations of the practices carries one.
vi.mock('../api', () => ({ api: new Proxy({}, { get: () => new Proxy({}, { get: () => () => Promise.resolve([]) }) }), getUser: () => null }))

const RULE = /\b[A-Z]{2,4}-\d{2}\b/
const configs = await Promise.all([
  import('./compliance-assessment/config').then(m => m.assessmentConfig),
  import('./change-enablement/config').then(m => m.changeConfig),
  import('./service-configuration-management/config').then(m => m.ciConfig),
  import('./project-management/config').then(m => m.projectConfig),
  import('./knowledge-management/config').then(m => m.knowledgeConfig),
  import('./problem-management/config').then(m => m.problemConfig),
  import('./incident-management/config').then(m => m.incidentConfig),
  import('./continual-improvement/config').then(m => m.improvementConfig),
  import('./service-request-management/config').then(m => m.requestConfig),
  import('./regulatory-notifications/config').then(m => m.declarationConfig),
  import('./service-level-management/config').then(m => m.serviceConfig),
  import('./service-level-management/config').then(m => m.agreementConfig([])),
])

/** The texts a configuration displays: titles, help, examples, checkboxes, option labels. */
const shown = c => [c.title, c.sub, c.createLabel, c.createTitle, c.empty, c.ownerLabel, c.linkHint,
  ...c.fields.flatMap(fd => [fd.label, typeof fd.hint === 'string' ? fd.hint : null, fd.placeholder, fd.checkboxLabel,
    ...(Array.isArray(fd.options) ? fd.options.map(o => (typeof o === 'object' ? o.label : o)) : [])]),
  ...(c.blocks ?? []).map(b => b.title), ...(c.actions ?? []).flatMap(a => [a.label, a.intro])].filter(t => typeof t === 'string')

it('findings 25, 94: no rule identifier in the texts the practices display', () => {
  expect(configs).toHaveLength(12)
  const found = configs.flatMap(c => shown(c).filter(t => RULE.test(t)).map(t => `${c.title}: ${t}`))
  expect(found).toEqual([])
})
