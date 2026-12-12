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
  ['incident nouveau', incidentConfig, 'Nouveau', ['En cours', 'Résolu'], 'Prendre en charge'],
  ['incident en cours', incidentConfig, 'En cours', ['En attente', 'Résolu'], 'Résoudre'],
  ['incident en attente', incidentConfig, 'En attente', ['En cours'], 'Reprendre'],
  ['incident résolu', incidentConfig, 'Résolu', ['En cours', 'Clos'], 'Clore'],
  ['demande soumise', requestConfig, 'Soumise', ['Approuvée', 'Rejetée', 'Annulée'], 'Approuver'],
  ['demande satisfaite', requestConfig, 'Satisfaite', ['En cours', 'Close'], 'Confirmer la clôture'],
  ['problème nouveau', problemConfig, 'Nouveau', ['En analyse', 'Clos'], 'Analyser'],
  ['problème résolu', problemConfig, 'Résolu', ['Clos', 'En analyse'], 'Clore'],
  ['problème clos', problemConfig, 'Clos', ['En analyse'], null],
  ['changement évalué', changeConfig, 'Évalué', ['Autorisé', 'Rejeté'], 'Autoriser'],
  ['CI planifié', ciConfig, 'Planifié', ['En service', 'Retiré'], 'Mettre en service'],
  ['CI en service', ciConfig, 'En service', ['Hors service', 'Retiré'], null],
  ['CI hors service', ciConfig, 'Hors service', ['En service', 'Retiré'], 'Mettre en service'],
  ['service en service', serviceConfig, 'En service', ['Retiré'], null],
  ['accord en vigueur', agreementConfig([]), 'En vigueur', ['Expiré', 'Brouillon'], null],
  ['article publié', knowledgeConfig, 'Publié', ['Archivé', 'Brouillon'], null],
  ['amélioration en cours', improvementConfig, 'En cours', ['Réalisée', 'Abandonnée'], 'Marquer réalisée'],
  ['amélioration abandonnée', improvementConfig, 'Abandonnée', ['Proposée'], null],
  ['projet au cadrage', projectConfig, 'Cadrage', ['En cours', 'Abandonné'], 'Lancer'],
  ['projet en cours', projectConfig, 'En cours', ['Suspendu', 'Clôturé', 'Abandonné'], null],
  ['projet suspendu', projectConfig, 'Suspendu', ['En cours', 'Abandonné'], 'Reprendre'],
  ['évaluation en cours', assessmentConfig, 'En cours', ['Brouillon', 'Validée'], 'Valider'],
  ['évaluation validée', assessmentConfig, 'Validée', ['Brouillon', 'En cours'], null],
  ['déclaration à qualifier', declarationConfig, 'À qualifier', ['À déclarer', 'Non requise'], 'Confirmer : à déclarer'],
])('%s : le bouton plein est le premier pas qui avance', (_, config, from, steps, expected) => {
  expect(main(config, from, steps)).toBe(expected)
})

it('une pratique sans intention déclarée garde la première étape en bouton plein', () => {
  expect(mainStep({}, 'A', ['B', 'C'])).toBe('B')
  expect(mainStep({}, 'A', [])).toBeUndefined()
})
