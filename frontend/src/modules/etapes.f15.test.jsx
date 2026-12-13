import { expect, it, vi } from 'vitest'

// F15 work, step 6 (page content audit, finding 38): each step of a practice bears
// a name and asks only for its fields — those its status makes mandatory or reveals.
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
/** Fields of the step still to be filled in, as the dialog announces them. */
const missing = (config, record, to) => stepFields(config, record, to)
  .filter(fd => isRequired(fd, { status: to }) && !record[fd.key]).map(fd => fd.key)

it('6d, request: taking on requires the owner; rejecting and disputing, their reason', () => {
  const r = { status: 'Approved', ownerId: null }
  expect(stepLabel(requestConfig, 'Approved', 'In progress')).toBe('Take on')
  expect(missing(requestConfig, r, 'In progress')).toEqual(['ownerId'])
  expect(keys(requestConfig, { status: 'Submitted' }, 'Rejected')).toEqual(['rejectionReason'])
  expect(stepLabel(requestConfig, 'Fulfilled', 'In progress')).toBe('Dispute')
  expect(keys(requestConfig, { status: 'Fulfilled', ownerId: 'tech' }, 'In progress')).toEqual(['ownerId', 'contestReason'])
  expect(missing(requestConfig, { status: 'Fulfilled', ownerId: 'tech' }, 'In progress')).toEqual(['contestReason'])
})

it('6d, change: scheduling requires the dates; implementing, the actual start; closing an emergency one, the post-implementation review', () => {
  expect(missing(changeConfig, { status: 'Authorised', changeType: 'Normal' }, 'Scheduled')).toEqual(['plannedStart', 'plannedEnd'])
  expect(keys(changeConfig, { status: 'Scheduled', changeType: 'Normal' }, 'Implemented')).toEqual(['actualStart', 'actualEnd', 'outcome'])
  expect(missing(changeConfig, { status: 'Scheduled', changeType: 'Normal' }, 'Implemented')).toEqual(['actualStart'])
  expect(keys(changeConfig, { status: 'Implemented', changeType: 'Normal', outcome: 'Successful' }, 'Closed')).toEqual(['actualEnd'])
  expect(keys(changeConfig, { status: 'Implemented', changeType: 'Emergency' }, 'Closed')).toEqual(['actualEnd', 'pirNotes'])
  expect(keys(changeConfig, { status: 'Implemented', changeType: 'Normal', outcome: 'Failed' }, 'Closed')).toEqual(['actualEnd', 'pirNotes'])
  expect(keys(changeConfig, { status: 'Assessed' }, 'Rejected')).toEqual(['rejectionReason'])
  expect(stepLabel(changeConfig, 'Scheduled', 'Implemented')).toBe('Mark implemented')
})

it('6e, problem: known error, resolution, closure and reopening each ask for what the API requires', () => {
  expect(keys(problemConfig, { status: 'Under analysis' }, 'Known error')).toEqual(['knownErrorWorkaround'])
  expect(keys(problemConfig, { status: 'Under analysis' }, 'Resolved')).toEqual(['rootCause'])
  expect(keys(problemConfig, { status: 'Resolved' }, 'Closed')).toEqual(['closureCode'])
  expect(keys(problemConfig, { status: 'Closed' }, 'Under analysis')).toEqual(['reopenReason'])
  expect(stepLabel(problemConfig, 'Closed', 'Under analysis')).toBe('Reopen')
  expect(stepLabel(problemConfig, 'New', 'Under analysis')).toBe('Analyse')
  // Closure codes according to the origin (PRB-13).
  const code = problemConfig.fields.find(fd => fd.key === 'closureCode')
  expect(code.options({}, { status: 'Resolved' })).toEqual(['Fixed'])
  expect(code.options({}, { status: 'New' })).toEqual(['Duplicate', 'Not pursued'])
  expect(code.options({}, { status: 'Closed' })).toEqual(CLOSURE_CODES)
  // The old service entered as text is sent back as it is.
  expect(problemConfig.keep({ affectedService: 'Messagerie' })).toEqual({ affectedService: 'Messagerie' })
})

it('6a, incident and 6c, notification: putting on hold, reopening, sending', () => {
  expect(keys(incidentConfig, { status: 'In progress', ownerId: 'g' }, 'On hold')).toEqual(['onHoldReason'])
  expect(stepLabel(incidentConfig, 'On hold', 'In progress')).toBe('Take back')
  // A submission asks only for its date (offered as now); "Not required", its reason.
  expect(keys(declarationConfig, { status: 'Early warning sent', regime: 'NIS 2' }, 'Notification sent')).toEqual(['notificationSentAt'])
  expect(Object.keys(declarationConfig.stepDefaults('Notification sent'))).toEqual(['notificationSentAt'])
  expect(declarationConfig.stepDefaults('Closed')).toBeUndefined()
  expect(keys(declarationConfig, { status: 'To declare', regime: 'GDPR' }, 'Not required')).toEqual(['notRequiredReason'])
})

it('6f: all practices name their steps (the target record is the only record page)', () => {
  const all = [incidentConfig, requestConfig, changeConfig, problemConfig, declarationConfig, ciConfig, knowledgeConfig, projectConfig,
    assessmentConfig, improvementConfig, serviceConfig, agreementConfig([])]
  expect(all.every(c => typeof c.stepLabel === 'function')).toBe(true)
  expect([
    stepLabel(ciConfig, 'Scheduled', 'In service'), stepLabel(knowledgeConfig, 'Draft', 'Published'),
    stepLabel(projectConfig, 'In progress', 'Suspended'), stepLabel(projectConfig, 'Suspended', 'In progress'),
    stepLabel(assessmentConfig, 'In progress', 'Validated'), stepLabel(improvementConfig, 'In progress', 'Completed'),
    stepLabel(serviceConfig, 'In service', 'Retired'), stepLabel(agreementConfig([]), 'Draft', 'Active'),
  ]).toEqual(['Put in service', 'Publish', 'Suspend', 'Take back', 'Validate', 'Mark completed', 'Remove', 'Put in force'])
  // A practice without its own label: the status verb, otherwise "Move to".
  expect(stepLabel({}, 'A', 'Resolved')).toBe('Resolve')
  expect(stepLabel({}, 'A', 'Inventé')).toBe('Move to “Inventé”')
})

// Design audit of 2026-12-11, A47: "Abandonment reason" shows only for an abandoned project.
it('project: the abandonment reason appears at the "Abandon" step, not on a project in progress', async () => {
  const { projectConfig } = await import('./project-management/config')
  const { applies } = await import('../core/components/RecordForm')
  const reason = projectConfig.fields.find(f => f.key === 'abandonReason')
  const running = { status: 'In progress', title: 'Portal', abandonReason: '' }
  expect(applies(reason, running, running)).toBe(false)
  expect(stepFields(projectConfig, running, 'Abandoned').map(f => f.key)).toContain('abandonReason')
  const abandoned = { status: 'Abandoned', title: 'Portal', abandonReason: 'Budget retired' }
  expect(applies(reason, abandoned, abandoned)).toBe(true)
})
