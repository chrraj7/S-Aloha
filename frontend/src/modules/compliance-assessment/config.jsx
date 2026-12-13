import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateTimeFr, calendarFr } from '../../core/fields'

export const CATEGORIES = ['Important entity', 'Essential entity']

// NIS 2 compliance (ITIL: information security management):
// assessment of a perimeter against ANSSI's Référentiel Cyber France (ReCyF).
// NIS-xx rules: docs/reference/practices/nis2-compliance.md.
export const assessmentConfig = {
  // F15, step 6: target record (action header, information in reading mode by blocks).
  // Intent of the step (main button of the record): a step that stops or goes back is never the filled button.
  stepIntent: (from, to) => (to === 'Draft' || (to === 'In progress' && from === 'Validated') ? 'back' : undefined),
  stepLabel: (from, to) => ({ 'In progress': 'Start', Validated: 'Validate', Draft: 'Back to draft' }[to]),
  // F15, finding 60: one comes to answer the questionnaire: the record opens on that tab.
  defaultTab: 'Questionnaire',
  title: 'Assessments',
  sub: 'Compliance assessments against ANSSI\'s French Cyber Framework (ReCyF): an answer scored from 0 to 3 for each applicable requirement, score and maturity level.',
  api: api.assessments, basePath: '/assessments', linkType: 'assessment',
  createLabel: '+ New assessment', createTitle: 'New NIS 2 assessment',
  empty: 'No assessment.', ownerLabel: 'That I lead',
  managerOnly: true,
  statuses: [
    { value: 'Draft', tone: 'new' }, { value: 'In progress', tone: 'progress' },
    { value: 'Validated', tone: 'done', manager: true },
  ],
  fields: [
    titleField('Title', 'E.g.: NIS 2 assessment — production IT, 2026'),
    { key: 'entityCategory', label: 'Entity category', type: 'select', options: CATEGORIES, required: true,
      default: CATEGORIES[0] },
    ownerField('Lead'),
    // NIS-16: 12 months after validation if empty; stays editable once the assessment is validated.
    { key: 'nextAssessmentDate', label: 'Next assessment', type: 'date', create: false },
    descriptionField('Perimeter', 'Information systems, sites and activities covered…', 3),
  ],
  columns: [
    { h: 'Category', fold: true, v: r => r.entityCategory },
    { h: 'Lead', fold: true, v: r => r.ownerDisplayName || '—' },
    { h: 'Next assessment', v: r => calendarFr(r.nextAssessmentDate) },
  ],
  meta: r => [r.validatedAt && `Validated by ${r.validatedBy} on ${dateTimeFr(r.validatedAt)}`,
    r.nextAssessmentDate && `Next assessment on ${calendarFr(r.nextAssessmentDate)}`],
  help: 'An important entity is assessed on the “EI/EE” requirements, an essential entity on all of them. Created and validated by a manager; everyone can answer the questionnaire. A validated assessment is frozen: reopen it (status “In progress”) to change it; only the date of the next assessment (12 months after validation by default) stays editable, and the lead is reminded when it is due.',
  linkHint: 'Improvement actions from the gaps, CIs and services of the perimeter…',
}

export const SCORE_LABELS = ['0 — Absent', '1 — Partial', '2 — Largely in place', '3 — Controlled']
