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
  const r = { status: 'Approved', ownerId: null }
  expect(stepLabel(requestConfig, 'Approved', 'In progress')).toBe('Prendre en charge')
  expect(missing(requestConfig, r, 'In progress')).toEqual(['ownerId'])
  expect(keys(requestConfig, { status: 'Submitted' }, 'Rejected')).toEqual(['rejectionReason'])
  expect(stepLabel(requestConfig, 'Fulfilled', 'In progress')).toBe('Contester')
  expect(keys(requestConfig, { status: 'Fulfilled', ownerId: 'tech' }, 'In progress')).toEqual(['ownerId', 'contestReason'])
  expect(missing(requestConfig, { status: 'Fulfilled', ownerId: 'tech' }, 'In progress')).toEqual(['contestReason'])
})

it('6d, changement : planifier exige les dates ; mettre en œuvre, le début réel ; clore un urgent, la revue post-implémentation', () => {
  expect(missing(changeConfig, { status: 'Authorised', changeType: 'Normal' }, 'Scheduled')).toEqual(['plannedStart', 'plannedEnd'])
  expect(keys(changeConfig, { status: 'Scheduled', changeType: 'Normal' }, 'Implemented')).toEqual(['actualStart', 'actualEnd', 'outcome'])
  expect(missing(changeConfig, { status: 'Scheduled', changeType: 'Normal' }, 'Implemented')).toEqual(['actualStart'])
  expect(keys(changeConfig, { status: 'Implemented', changeType: 'Normal', outcome: 'Successful' }, 'Closed')).toEqual(['actualEnd'])
  expect(keys(changeConfig, { status: 'Implemented', changeType: 'Emergency' }, 'Closed')).toEqual(['actualEnd', 'pirNotes'])
  expect(keys(changeConfig, { status: 'Implemented', changeType: 'Normal', outcome: 'Failed' }, 'Closed')).toEqual(['actualEnd', 'pirNotes'])
  expect(keys(changeConfig, { status: 'Assessed' }, 'Rejected')).toEqual(['rejectionReason'])
  expect(stepLabel(changeConfig, 'Scheduled', 'Implemented')).toBe('Marquer mis en œuvre')
})

it('6e, problème : erreur connue, résolution, clôture et réouverture demandent chacune ce que l’API exige', () => {
  expect(keys(problemConfig, { status: 'Under analysis' }, 'Known error')).toEqual(['knownErrorWorkaround'])
  expect(keys(problemConfig, { status: 'Under analysis' }, 'Resolved')).toEqual(['rootCause'])
  expect(keys(problemConfig, { status: 'Resolved' }, 'Closed')).toEqual(['closureCode'])
  expect(keys(problemConfig, { status: 'Closed' }, 'Under analysis')).toEqual(['reopenReason'])
  expect(stepLabel(problemConfig, 'Closed', 'Under analysis')).toBe('Rouvrir')
  expect(stepLabel(problemConfig, 'New', 'Under analysis')).toBe('Analyser')
  // Codes de clôture selon l'origine (PRB-13).
  const code = problemConfig.fields.find(fd => fd.key === 'closureCode')
  expect(code.options({}, { status: 'Resolved' })).toEqual(['Fixed'])
  expect(code.options({}, { status: 'New' })).toEqual(['Duplicate', 'Not pursued'])
  expect(code.options({}, { status: 'Closed' })).toEqual(CLOSURE_CODES)
  // L'ancien service saisi en texte repart tel quel.
  expect(problemConfig.keep({ affectedService: 'Messagerie' })).toEqual({ affectedService: 'Messagerie' })
})

it('6a, incident et 6c, déclaration : mise en attente, réouverture, envoi', () => {
  expect(keys(incidentConfig, { status: 'In progress', ownerId: 'g' }, 'On hold')).toEqual(['onHoldReason'])
  expect(stepLabel(incidentConfig, 'On hold', 'In progress')).toBe('Reprendre')
  // Un envoi ne demande que sa date (proposée à maintenant) ; « Non requise », son motif.
  expect(keys(declarationConfig, { status: 'Early warning sent', regime: 'NIS 2' }, 'Notification sent')).toEqual(['notificationSentAt'])
  expect(Object.keys(declarationConfig.stepDefaults('Notification sent'))).toEqual(['notificationSentAt'])
  expect(declarationConfig.stepDefaults('Closed')).toBeUndefined()
  expect(keys(declarationConfig, { status: 'To declare', regime: 'GDPR' }, 'Not required')).toEqual(['notRequiredReason'])
})

it('6f : toutes les pratiques nomment leurs étapes (la fiche cible est la seule fiche)', () => {
  const all = [incidentConfig, requestConfig, changeConfig, problemConfig, declarationConfig, ciConfig, knowledgeConfig, projectConfig,
    assessmentConfig, improvementConfig, serviceConfig, agreementConfig([])]
  expect(all.every(c => typeof c.stepLabel === 'function')).toBe(true)
  expect([
    stepLabel(ciConfig, 'Scheduled', 'In service'), stepLabel(knowledgeConfig, 'Draft', 'Published'),
    stepLabel(projectConfig, 'In progress', 'Suspended'), stepLabel(projectConfig, 'Suspended', 'In progress'),
    stepLabel(assessmentConfig, 'In progress', 'Validated'), stepLabel(improvementConfig, 'In progress', 'Completed'),
    stepLabel(serviceConfig, 'In service', 'Retired'), stepLabel(agreementConfig([]), 'Draft', 'Active'),
  ]).toEqual(['Mettre en service', 'Publier', 'Suspendre', 'Reprendre', 'Valider', 'Marquer réalisée', 'Retirer', 'Mettre en vigueur'])
  // Une pratique sans libellé propre : le verbe du statut, sinon « Passer à ».
  expect(stepLabel({}, 'A', 'Resolved')).toBe('Résoudre')
  expect(stepLabel({}, 'A', 'Inventé')).toBe('Passer à « Inventé »')
})

// Audit de design du 2026-12-11, A47 : « Motif d'abandon » ne s'affiche que pour un projet abandonné.
it('projet : le motif d’abandon paraît à l’étape « Abandonner », pas sur un projet en cours', async () => {
  const { projectConfig } = await import('./project-management/config')
  const { applies } = await import('../core/components/RecordForm')
  const reason = projectConfig.fields.find(f => f.key === 'abandonReason')
  const running = { status: 'In progress', title: 'Portal', abandonReason: '' }
  expect(applies(reason, running, running)).toBe(false)
  expect(stepFields(projectConfig, running, 'Abandoned').map(f => f.key)).toContain('abandonReason')
  const abandoned = { status: 'Abandoned', title: 'Portal', abandonReason: 'Budget retiré' }
  expect(applies(reason, abandoned, abandoned)).toBe(true)
})
