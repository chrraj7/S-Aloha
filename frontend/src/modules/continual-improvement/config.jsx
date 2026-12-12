import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateTimeFr, calendarFr } from '../../core/fields'

/** Modèle d'amélioration continue ITIL, étapes 1 à 7. */
export const STEPS = [
  'What is the vision?', 'Where are we now?', 'Where do we want to be?', 'How do we get there?',
  'Take action', 'Did we get there?', 'How do we keep the momentum going?',
]

// CSI-12 (#336) : une fois l'amélioration validée, sa note et sa priorité sont celles du gestionnaire.
const arbitrated = form => ['Validated', 'In progress'].includes(form.status)

// Amélioration continue (ITIL) : aligner les services sur l'évolution des
// besoins par l'amélioration continue des produits, services et pratiques.
export const improvementConfig = {
  // F15, étape 6 : fiche cible (en-tête d'action, informations en lecture par blocs).
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => ({ Abandoned: 'stop', Proposed: 'back' }[to]),
  stepLabel: (from, to) => ({ Validated: 'Validate', 'In progress': 'Start', Completed: 'Mark completed', Abandoned: 'Abandon', Proposed: 'Back to proposal' }[to]),
  title: 'Continual improvement',
  sub: 'Continual improvement register: opportunities, expected value, measures and progress following the ITIL 7-step model.',
  api: api.improvements, basePath: '/improvements', linkType: 'improvement',
  createLabel: '+ Propose an improvement', createTitle: 'Propose an improvement',
  empty: 'No improvement in the register.', ownerLabel: 'That I own',
  statuses: [
    { value: 'Proposed', tone: 'new' }, { value: 'Validated', tone: 'progress', manager: true },
    { value: 'In progress', tone: 'progress' }, { value: 'Completed', tone: 'done' },
    { value: 'Abandoned', tone: 'closed', manager: true },
  ],
  fields: [
    titleField('Title', 'E.g.: Reduce the handling time of access requests'),
    { key: 'source', label: 'Source', type: 'select', required: true, default: 'Suggestion',
      options: ['Suggestion', 'Incident', 'Problem', 'SLA', 'Audit', 'Customer feedback'] },
    { key: 'originReference', label: 'Originating record', onlyCreate: true, placeholder: 'E.g.: INC-2026-0012 (optional)' },
    { key: 'priority', label: 'Priority', type: 'select', options: ['Low', 'Medium', 'High'], required: true, default: 'Medium',
      managerOnly: arbitrated },
    { key: 'value', label: 'Business value (1 to 3)', type: 'select', numeric: true, create: false, managerOnly: arbitrated,
      options: [{ value: 1, label: '1 — low' }, { value: 2, label: '2 — medium' }, { value: 3, label: '3 — forte' }] },
    { key: 'effort', label: 'Estimated effort (1 to 3)', type: 'select', numeric: true, create: false, managerOnly: arbitrated,
      options: [{ value: 1, label: '1 — low' }, { value: 2, label: '2 — medium' }, { value: 3, label: '3 — important' }] },
    { key: 'step', label: 'Model step', type: 'select', required: true, numeric: true, default: 1,
      options: STEPS.map((s, i) => ({ value: i + 1, label: `${i + 1}. ${s}` })) },
    ownerField('Owner'),
    { key: 'dueDate', label: 'Due date', type: 'date' },
    // CSI-15 : date de contrôle de la durabilité (étape 7), une fois l'amélioration réalisée.
    { key: 'followUpDate', label: 'Sustainability check on', type: 'date', create: false },
    descriptionField('Opportunity', 'Finding, pain point, business need…', 3),
    { key: 'benefit', label: 'Expected value', type: 'textarea', rows: 2 },
    { key: 'baseline', label: 'Baseline measure', placeholder: 'E.g.: 5 days on average' },
    { key: 'target', label: 'Target measure', placeholder: 'E.g.: 2 days' },
    { key: 'outcome', label: 'Observed outcome', type: 'textarea', rows: 2, create: false,
      placeholder: 'Required to declare the improvement completed.' },
    { key: 'abandonReason', label: 'Abandonment reason', type: 'textarea', rows: 2, create: false,
      placeholder: 'Required to abandon.' },
  ],
  columns: [
    { h: 'Step', fold: true, v: r => `${r.step}. ${STEPS[r.step - 1]}` },
    { h: 'Source', fold: true, v: r => r.source },
    { h: 'Priority', v: r => r.priority },
    { h: 'Owner', fold: true, v: r => r.ownerDisplayName || '—' },
    { h: 'Due date', sort: 'dueDate', v: r => calendarFr(r.dueDate) },
  ],
  meta: r => [r.validatedAt && `Validated by ${r.validatedBy} on ${dateTimeFr(r.validatedAt)}`],
  help: 'Validation by a manager, with expected value, baseline and target measures, and the value and effort score (1 to 3) from which the priority follows. Completed: at step 6 at the earliest, with the observed outcome. An abandonment is justified.',
  linkHint: 'Problems, recurring incidents, services or SLAs at the origin of the improvement…',
}
