import { expect, it, vi } from 'vitest'

// Chantier F15, étape 5i (audit du contenu des pages, constats 25 et 94) : un identifiant de règle
// (« (CFG-40) », « (DRG-05) ») est une référence interne, sans sens pour l'utilisateur ; aucun texte
// affiché par les configurations des pratiques n'en porte.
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

/** Les textes qu'une configuration affiche : intitulés, aides, exemples, cases, étiquettes d'options. */
const shown = c => [c.title, c.sub, c.createLabel, c.createTitle, c.empty, c.ownerLabel, c.linkHint,
  ...c.fields.flatMap(fd => [fd.label, typeof fd.hint === 'string' ? fd.hint : null, fd.placeholder, fd.checkboxLabel,
    ...(Array.isArray(fd.options) ? fd.options.map(o => (typeof o === 'object' ? o.label : o)) : [])]),
  ...(c.blocks ?? []).map(b => b.title), ...(c.actions ?? []).flatMap(a => [a.label, a.intro])].filter(t => typeof t === 'string')

it('constats 25, 94 : aucun identifiant de règle dans les textes que les pratiques affichent', () => {
  expect(configs).toHaveLength(12)
  const found = configs.flatMap(c => shown(c).filter(t => RULE.test(t)).map(t => `${c.title} : ${t}`))
  expect(found).toEqual([])
})
