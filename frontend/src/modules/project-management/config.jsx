import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateTimeFr, calendarFr } from '../../core/fields'

export const METHODS = ['Scrum', 'Kanban', 'V-model', 'PRINCE2', 'Hybrid']

/** Composants (PRJ-03) : libellé et rôle, pour le choix d'un projet hybride. */
export const COMPONENTS = [
  { id: 'backlog', label: 'Backlog', hint: 'Prioritised user stories, tasks and bugs' },
  { id: 'sprints', label: 'Sprints', hint: 'Goal-driven iterations, one active at a time' },
  { id: 'board', label: 'Tableau', hint: 'Columns To do → Done' },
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

// Gestion de projet : la méthode active des composants, et les composants
// décident des onglets de la fiche (docs/reference/processus/gestion-de-projet.md).
export const projectConfig = {
  // F15, étape 6 : fiche cible (en-tête d'action, informations en lecture par blocs).
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => (['Suspended', 'Abandoned'].includes(to) || (to === 'Closed' && from === 'In progress') ? 'stop' : to === 'Scoping' ? 'back' : undefined),
  stepLabel: (from, to) => (to === 'In progress' ? (from === 'Suspended' ? 'Take back' : 'Lancer') : { Suspended: 'Suspend', Closed: 'Close', Abandoned: 'Abandon', Scoping: 'Back to scoping' }[to]),
  // F15, constat 58 : l’équipe vient pour le tableau ou le backlog : la fiche s'ouvre sur cet onglet.
  defaultTab: ['Tableau', 'Backlog'],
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
    // Le motif n'a de sens que pour un projet abandonné (ou qui l'a été) : ailleurs, le champ ne s'affiche pas.
    { key: 'abandonReason', label: 'Abandonment reason', type: 'textarea', rows: 2, create: false,
      placeholder: 'Required to abandon the project.', when: f => f.status === 'Abandoned' || !!f.abandonReason },
  ],
  // Champs édités hors du formulaire Informations, renvoyés tels quels.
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
