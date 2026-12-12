import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateTimeFr, calendarFr } from '../../core/fields'

export const CATEGORIES = ['Important entity', 'Essential entity']

// Conformité NIS 2 (ITIL : gestion de la sécurité de l'information) :
// évaluation d'un périmètre au regard du Référentiel Cyber France (ReCyF) de
// l'ANSSI. Règles NIS-xx : docs/reference/processus/conformite-nis2.md.
export const assessmentConfig = {
  // F15, étape 6 : fiche cible (en-tête d'action, informations en lecture par blocs).
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => (to === 'Draft' || (to === 'In progress' && from === 'Validated') ? 'back' : undefined),
  stepLabel: (from, to) => ({ 'In progress': 'Start', Validated: 'Validate', Draft: 'Back to draft' }[to]),
  // F15, constat 60 : on vient répondre au questionnaire : la fiche s'ouvre sur cet onglet.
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
    // NIS-16 : 12 mois après la validation si vide ; reste modifiable une fois l'évaluation validée.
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
