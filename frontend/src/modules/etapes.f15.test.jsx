import { expect, it, vi } from 'vitest'

// Chantier F15, étape 6 (audit du contenu des pages, constat 38) : chaque étape d'une pratique porte
// un nom et ne demande que ses champs — ceux que son statut rend obligatoires ou fait paraître.
vi.mock('../api', () => ({ api: new Proxy({}, { get: () => new Proxy({}, { get: () => () => Promise.resolve([]) }) }), getUser: () => null }))
const { stepFields, stepLabel } = await import('../core/components/RecordActions')
const { isRequired } = await import('../core/components/RecordForm')
const { requestConfig } = await import('./service-request-management/config')
const { changeConfig } = await import('./change-enablement/config')
const { problemConfig, CLOSURE_CODES } = await import('./problem-management/config')
const { incidentConfig } = await import('./incident-management/config')
const { declarationConfig } = await import('./regulatory-notifications/config')
const { ciConfig } = await import('./service-configuration-management/config')
const { knowledgeConfig } = await import('./knowledge-management/config')
const { projectConfig } = await import('./project-management/config')
const { assessmentConfig } = await import('./compliance-assessment/config')
const { improvementConfig } = await import('./continual-improvement/config')
const { serviceConfig, agreementConfig } = await import('./service-level-management/config')

const keys = (config, record, to) => stepFields(config, record, to).map(fd => fd.key)
/** Champs de l'étape qui restent à renseigner, comme la boîte les annonce. */
const missing = (config, record, to) => stepFields(config, record, to)
  .filter(fd => isRequired(fd, { status: to }) && !record[fd.key]).map(fd => fd.key)

it('6d, demande : prendre en charge exige le responsable ; rejeter et contester, leur motif', () => {
  const r = { status: 'Approuvée', ownerId: null }
  expect(stepLabel(requestConfig, 'Approuvée', 'En cours')).toBe('Prendre en charge')
  expect(missing(requestConfig, r, 'En cours')).toEqual(['ownerId'])
  expect(keys(requestConfig, { status: 'Soumise' }, 'Rejetée')).toEqual(['rejectionReason'])
  expect(stepLabel(requestConfig, 'Satisfaite', 'En cours')).toBe('Contester')
  expect(keys(requestConfig, { status: 'Satisfaite', ownerId: 'tech' }, 'En cours')).toEqual(['ownerId', 'contestReason'])
  expect(missing(requestConfig, { status: 'Satisfaite', ownerId: 'tech' }, 'En cours')).toEqual(['contestReason'])
})

it('6d, changement : planifier exige les dates ; mettre en œuvre, le début réel ; clore un urgent, la revue post-implémentation', () => {
  expect(missing(changeConfig, { status: 'Autorisé', changeType: 'Normal' }, 'Planifié')).toEqual(['plannedStart', 'plannedEnd'])
  expect(keys(changeConfig, { status: 'Planifié', changeType: 'Normal' }, 'Mis en œuvre')).toEqual(['actualStart', 'actualEnd', 'outcome'])
  expect(missing(changeConfig, { status: 'Planifié', changeType: 'Normal' }, 'Mis en œuvre')).toEqual(['actualStart'])
  expect(keys(changeConfig, { status: 'Mis en œuvre', changeType: 'Normal', outcome: 'Réussi' }, 'Clos')).toEqual(['actualEnd'])
  expect(keys(changeConfig, { status: 'Mis en œuvre', changeType: 'Urgent' }, 'Clos')).toEqual(['actualEnd', 'pirNotes'])
  expect(keys(changeConfig, { status: 'Mis en œuvre', changeType: 'Normal', outcome: 'Échoué' }, 'Clos')).toEqual(['actualEnd', 'pirNotes'])
  expect(keys(changeConfig, { status: 'Évalué' }, 'Rejeté')).toEqual(['rejectionReason'])
  expect(stepLabel(changeConfig, 'Planifié', 'Mis en œuvre')).toBe('Marquer mis en œuvre')
})

it('6e, problème : erreur connue, résolution, clôture et réouverture demandent chacune ce que l’API exige', () => {
  expect(keys(problemConfig, { status: 'En analyse' }, 'Erreur connue')).toEqual(['knownErrorWorkaround'])
  expect(keys(problemConfig, { status: 'En analyse' }, 'Résolu')).toEqual(['rootCause'])
  expect(keys(problemConfig, { status: 'Résolu' }, 'Clos')).toEqual(['closureCode'])
  expect(keys(problemConfig, { status: 'Clos' }, 'En analyse')).toEqual(['reopenReason'])
  expect(stepLabel(problemConfig, 'Clos', 'En analyse')).toBe('Rouvrir')
  expect(stepLabel(problemConfig, 'Nouveau', 'En analyse')).toBe('Analyser')
  // Codes de clôture selon l'origine (PRB-13).
  const code = problemConfig.fields.find(fd => fd.key === 'closureCode')
  expect(code.options({}, { status: 'Résolu' })).toEqual(['Corrigé'])
  expect(code.options({}, { status: 'Nouveau' })).toEqual(['Doublon', 'Non retenu'])
  expect(code.options({}, { status: 'Clos' })).toEqual(CLOSURE_CODES)
  // L'ancien service saisi en texte repart tel quel.
  expect(problemConfig.keep({ affectedService: 'Messagerie' })).toEqual({ affectedService: 'Messagerie' })
})

it('6a, incident et 6c, déclaration : mise en attente, réouverture, envoi', () => {
  expect(keys(incidentConfig, { status: 'En cours', ownerId: 'g' }, 'En attente')).toEqual(['onHoldReason'])
  expect(stepLabel(incidentConfig, 'En attente', 'En cours')).toBe('Reprendre')
  // Un envoi ne demande que sa date (proposée à maintenant) ; « Non requise », son motif.
  expect(keys(declarationConfig, { status: 'Alerte précoce envoyée', regime: 'NIS 2' }, 'Notification envoyée')).toEqual(['notificationSentAt'])
  expect(Object.keys(declarationConfig.stepDefaults('Notification envoyée'))).toEqual(['notificationSentAt'])
  expect(declarationConfig.stepDefaults('Close')).toBeUndefined()
  expect(keys(declarationConfig, { status: 'À déclarer', regime: 'RGPD' }, 'Non requise')).toEqual(['notRequiredReason'])
})

it('6f : toutes les pratiques nomment leurs étapes (la fiche cible est la seule fiche)', () => {
  const all = [incidentConfig, requestConfig, changeConfig, problemConfig, declarationConfig, ciConfig, knowledgeConfig, projectConfig,
    assessmentConfig, improvementConfig, serviceConfig, agreementConfig([])]
  expect(all.every(c => typeof c.stepLabel === 'function')).toBe(true)
  expect([
    stepLabel(ciConfig, 'Planifié', 'En service'), stepLabel(knowledgeConfig, 'Brouillon', 'Publié'),
    stepLabel(projectConfig, 'En cours', 'Suspendu'), stepLabel(projectConfig, 'Suspendu', 'En cours'),
    stepLabel(assessmentConfig, 'En cours', 'Validée'), stepLabel(improvementConfig, 'En cours', 'Réalisée'),
    stepLabel(serviceConfig, 'En service', 'Retiré'), stepLabel(agreementConfig([]), 'Brouillon', 'En vigueur'),
  ]).toEqual(['Mettre en service', 'Publier', 'Suspendre', 'Reprendre', 'Valider', 'Marquer réalisée', 'Retirer', 'Mettre en vigueur'])
  // Une pratique sans libellé propre : le verbe du statut, sinon « Passer à ».
  expect(stepLabel({}, 'A', 'Résolu')).toBe('Résoudre')
  expect(stepLabel({}, 'A', 'Inventé')).toBe('Passer à « Inventé »')
})

// Audit de design du 2026-12-11, A47 : « Motif d'abandon » ne s'affiche que pour un projet abandonné.
it('projet : le motif d’abandon paraît à l’étape « Abandonner », pas sur un projet en cours', async () => {
  const { projectConfig } = await import('./project-management/config')
  const { applies } = await import('../core/components/RecordForm')
  const reason = projectConfig.fields.find(f => f.key === 'abandonReason')
  const running = { status: 'En cours', title: 'Portail', abandonReason: '' }
  expect(applies(reason, running, running)).toBe(false)
  expect(stepFields(projectConfig, running, 'Abandonné').map(f => f.key)).toContain('abandonReason')
  const abandoned = { status: 'Abandonné', title: 'Portail', abandonReason: 'Budget retiré' }
  expect(applies(reason, abandoned, abandoned)).toBe(true)
})
