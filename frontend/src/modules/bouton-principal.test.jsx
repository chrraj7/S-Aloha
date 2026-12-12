import { expect, it, vi } from 'vitest'

// Bouton principal d'une fiche (décision du mainteneur du 2026-12-12) : le premier pas qui avance. Le graphe de
// chaque pratique est celui que sert l'API (`…/transitions`) ; le classement des étapes est celui validé.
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

/** Libellé du bouton plein au statut donné, ou `null` s'il n'y en a pas. */
const main = (config, from, steps) => { const s = mainStep(config, from, steps); return s ? stepLabel(config, from, s) : null }

it.each([
  ['incident nouveau', incidentConfig, 'New', ['In progress', 'Resolved'], 'Prendre en charge'],
  ['incident en cours', incidentConfig, 'In progress', ['On hold', 'Resolved'], 'Résoudre'],
  ['incident en attente', incidentConfig, 'On hold', ['In progress'], 'Reprendre'],
  ['incident résolu', incidentConfig, 'Resolved', ['In progress', 'Closed'], 'Clore'],
  ['demande soumise', requestConfig, 'Submitted', ['Approved', 'Rejected', 'Cancelled'], 'Approuver'],
  ['demande satisfaite', requestConfig, 'Fulfilled', ['In progress', 'Closed'], 'Confirmer la clôture'],
  ['problème nouveau', problemConfig, 'New', ['Under analysis', 'Closed'], 'Analyser'],
  ['problème résolu', problemConfig, 'Resolved', ['Closed', 'Under analysis'], 'Clore'],
  ['problème clos', problemConfig, 'Closed', ['Under analysis'], null],
  ['changement évalué', changeConfig, 'Assessed', ['Authorised', 'Rejected'], 'Autoriser'],
  ['CI planifié', ciConfig, 'Scheduled', ['In service', 'Retired'], 'Mettre en service'],
  ['CI en service', ciConfig, 'In service', ['Out of service', 'Retired'], null],
  ['CI hors service', ciConfig, 'Out of service', ['In service', 'Retired'], 'Mettre en service'],
  ['service en service', serviceConfig, 'In service', ['Retired'], null],
  ['accord en vigueur', agreementConfig([]), 'Active', ['Expired', 'Draft'], null],
  ['article publié', knowledgeConfig, 'Published', ['Archived', 'Draft'], null],
  ['amélioration en cours', improvementConfig, 'In progress', ['Completed', 'Abandoned'], 'Marquer réalisée'],
  ['amélioration abandonnée', improvementConfig, 'Abandoned', ['Proposed'], null],
  ['projet au cadrage', projectConfig, 'Scoping', ['In progress', 'Abandoned'], 'Lancer'],
  ['projet en cours', projectConfig, 'In progress', ['Suspended', 'Closed', 'Abandoned'], null],
  ['projet suspendu', projectConfig, 'Suspended', ['In progress', 'Abandoned'], 'Reprendre'],
  ['évaluation en cours', assessmentConfig, 'In progress', ['Draft', 'Validated'], 'Valider'],
  ['évaluation validée', assessmentConfig, 'Validated', ['Draft', 'In progress'], null],
  ['déclaration à qualifier', declarationConfig, 'To qualify', ['To declare', 'Not required'], 'Confirmer : à déclarer'],
])('%s : le bouton plein est le premier pas qui avance', (_, config, from, steps, expected) => {
  expect(main(config, from, steps)).toBe(expected)
})

it('une pratique sans intention déclarée garde la première étape en bouton plein', () => {
  expect(mainStep({}, 'A', ['B', 'C'])).toBe('B')
  expect(mainStep({}, 'A', [])).toBeUndefined()
})
