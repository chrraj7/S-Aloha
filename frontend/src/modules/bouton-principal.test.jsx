import { expect, it, vi } from 'vitest'

// Main button of a record (maintainer's decision of 2026-12-12): the first step that moves forward. The graph of
// each practice is the one the API serves (`…/transitions`); the ranking of the steps is the validated one.
vi.mock('../api', () => ({ api: new Proxy({}, { get: () => new Proxy({}, { get: () => () => Promise.resolve([]) }) }), getUser: () => ({ username: 'u', role: 'Manager' }) }))

const { mainStep, stepLabel } = await import('../core/components/RecordActions')
const { incidentConfig } = await import('./incident-management/config')
const { requestConfig } = await import('./service-request-management/config')
const { problemConfig } = await import('./problem-management/config')
const { changeConfig } = await import('./change-enablement/config')
const { ciConfig } = await import('./service-configuration-management/config')
const { serviceConfig, agreementConfig } = await import('./service-level-management/config')
const { knowledgeConfig } = await import('./knowledge-management/config')
const { improvementConfig } = await import('./continual-improvement/config')
const { projectConfig } = await import('./project-management/config')
const { assessmentConfig } = await import('./compliance-assessment/config')
const { declarationConfig } = await import('./regulatory-notifications/config')

/** Label of the filled button at the given status, or `null` if there is none. */
const main = (config, from, steps) => { const s = mainStep(config, from, steps); return s ? stepLabel(config, from, s) : null }

it.each([
  ['incident nouveau', incidentConfig, 'New', ['In progress', 'Resolved'], 'Take on'],
  ['incident in progress', incidentConfig, 'In progress', ['On hold', 'Resolved'], 'Resolve'],
  ['incident en attente', incidentConfig, 'On hold', ['In progress'], 'Take back'],
  ['incident résolu', incidentConfig, 'Resolved', ['In progress', 'Closed'], 'Close'],
  ['demande soumise', requestConfig, 'Submitted', ['Approved', 'Rejected', 'Cancelled'], 'Approve'],
  ['demande satisfaite', requestConfig, 'Fulfilled', ['In progress', 'Closed'], 'Confirm the closure'],
  ['problème nouveau', problemConfig, 'New', ['Under analysis', 'Closed'], 'Analyse'],
  ['problème résolu', problemConfig, 'Resolved', ['Closed', 'Under analysis'], 'Close'],
  ['problème clos', problemConfig, 'Closed', ['Under analysis'], null],
  ['changement évalué', changeConfig, 'Assessed', ['Authorised', 'Rejected'], 'Authorise'],
  ['CI planifié', ciConfig, 'Scheduled', ['In service', 'Retired'], 'Put in service'],
  ['CI in service', ciConfig, 'In service', ['Out of service', 'Retired'], null],
  ['CI hors service', ciConfig, 'Out of service', ['In service', 'Retired'], 'Put in service'],
  ['service in service', serviceConfig, 'In service', ['Retired'], null],
  ['accord en vigueur', agreementConfig([]), 'Active', ['Expired', 'Draft'], null],
  ['article publié', knowledgeConfig, 'Published', ['Archived', 'Draft'], null],
  ['amélioration in progress', improvementConfig, 'In progress', ['Completed', 'Abandoned'], 'Mark completed'],
  ['amélioration abandonnée', improvementConfig, 'Abandoned', ['Proposed'], null],
  ['projet au cadrage', projectConfig, 'Scoping', ['In progress', 'Abandoned'], 'Launch'],
  ['projet in progress', projectConfig, 'In progress', ['Suspended', 'Closed', 'Abandoned'], null],
  ['projet suspendu', projectConfig, 'Suspended', ['In progress', 'Abandoned'], 'Take back'],
  ['évaluation in progress', assessmentConfig, 'In progress', ['Draft', 'Validated'], 'Validate'],
  ['évaluation validée', assessmentConfig, 'Validated', ['Draft', 'In progress'], null],
  ['déclaration à qualifier', declarationConfig, 'To qualify', ['To declare', 'Not required'], 'Confirm: to declare'],
])('%s: le bouton plein est le premier pas qui avance', (_, config, from, steps, expected) => {
  expect(main(config, from, steps)).toBe(expected)
})

it('a practice without a declared intent keeps the first step as the filled button', () => {
  expect(mainStep({}, 'A', ['B', 'C'])).toBe('B')
  expect(mainStep({}, 'A', [])).toBeUndefined()
})
