import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateTimeFr, calendarFr } from '../../core/fields'

export const METHODS = ['Scrum', 'Kanban', 'V-model', 'PRINCE2', 'Hybrid']

/** Components (PRJ-03): label and role, for the choice of a hybrid project. */
export const COMPONENTS = [
  { id: 'backlog', label: 'Backlog', hint: 'Prioritised user stories, tasks and bugs' },
  { id: 'sprints', label: 'Sprints', hint: 'Goal-driven iterations, one active at a time' },
  { id: 'board', label: 'Board', hint: 'Columns To do → Done' },
  { id: 'burndown', label: 'Burndown', hint: 'Remaining sprint points, day by day' },
  { id: 'phases', label: 'Phases', hint: 'Sequential phases (V-model)' },
  { id: 'milestones', label: 'Milestones', hint: 'Key dates' },
  { id: 'deliverables', label: 'Deliverables', hint: 'Expected products, validated by the project manager' },
  { id: 'stages', label: 'Steps', hint: 'PRINCE2 management stages, end-of-stage approval' },
  { id: 'business-case', label: 'Business case', hint: 'Business justification' },
  { id: 'risks', label: 'Risks', hint: 'Risk register' },
  { id: 'issues', label: 'Project issues', hint: 'Requests for change, off-specifications, concerns' },
  { id: 'tolerances', label: 'Tolerances', hint: 'Schedule and cost beyond which an exception is raised' },
]

export const componentsOf = (project) => (project.components || '').split(',').filter(Boolean)

const money = (v) => (v === null || v === undefined ? '—' : Number(v).toLocaleString('en-GB', { maximumFractionDigits: 2 }))

// Project management: the method enables the components, and the components
// decide the tabs of the record (docs/reference/practices/project-management.md).
export const projectConfig = {
  // F15, step 6: target record (action header, information in reading mode by blocks).
  // Intent of the step (main button of the record): a step that stops or goes back is never the filled button.
  stepIntent: (from, to) => (['Suspended', 'Abandoned'].includes(to) || (to === 'Closed' && from === 'In progress') ? 'stop' : to === 'Scoping' ? 'back' : undefined),
  stepLabel: (from, to) => (to === 'In progress' ? (from === 'Suspended' ? 'Take back' : 'Launch') : { Suspended: 'Suspend', Closed: 'Close', Abandoned: 'Abandon', Scoping: 'Back to scoping' }[to]),
  // F15, finding 58: the team comes for the board or the backlog: the record opens on that tab.
  defaultTab: ['Board', 'Backlog'],
  title: 'Projects',
  sub: 'Project tracking according to their method: Scrum, Kanban, V-model, PRINCE2 or hybrid.',
  api: api.projects, basePath: '/projects', linkType: 'project',
  createLabel: '+ New project', createTitle: 'Propose a project',
  empty: 'No project.', ownerLabel: 'That I lead',
  statuses: [
    { value: 'Scoping', tone: 'new' }, { value: 'In progress', tone: 'progress' },
    { value: 'Suspended', tone: 'wait' }, { value: 'Closed', tone: 'done' }, { value: 'Abandoned', tone: 'closed' },
  ],
  fields: [
    titleField('Title', 'E.g.: Redesign of the HR portal'),
    { key: 'method', label: 'Method', type: 'select', options: METHODS, required: true, default: 'Scrum' },
    ownerField('Project manager'),
    { key: 'startDate', label: 'Start', type: 'date' },
    { key: 'targetEndDate', label: 'Target end', type: 'date' },
    { key: 'budget', label: 'Budget', type: 'number' },
    { key: 'actualCost', label: 'Actual cost', type: 'number', create: false },
    descriptionField('Goal and scope', 'What the project must produce, for whom…', 3),
    // The reason only makes sense for an abandoned project (or one that was): elsewhere, the field is not shown.
    { key: 'abandonReason', label: 'Abandonment reason', type: 'textarea', rows: 2, create: false,
      placeholder: 'Required to abandon the project.', when: f => f.status === 'Abandoned' || !!f.abandonReason },
  ],
  // Fields edited outside the Information form, sent back as they are.
  keep: (r) => ({
    components: componentsOf(r), justification: r.justification, expectedBenefits: r.expectedBenefits,
    expectedCosts: r.expectedCosts, majorRisks: r.majorRisks, toleranceDays: r.toleranceDays,
    toleranceCostPercent: r.toleranceCostPercent, toleranceScope: r.toleranceScope, toleranceQuality: r.toleranceQuality,
  }),
  columns: [
    { h: 'Method', fold: true, v: r => r.method },
    { h: 'Project manager', fold: true, v: r => r.ownerDisplayName || '—' },
    { h: 'Target end', v: r => calendarFr(r.targetEndDate) },
  ],
  meta: r => [r.method, r.validatedAt && `Validated by ${r.validatedBy} on ${dateTimeFr(r.validatedAt)}`,
    r.budget !== null && r.budget !== undefined && `Budget ${money(r.budget)}`],
  help: 'The project manager proposes the project (Scoping); a manager validates it by moving it to “In progress”. Closed and Abandoned are final.',
  linkHint: 'Changes delivered by the project, problems it fixes, improvements it carries, CIs and services concerned…',
}
