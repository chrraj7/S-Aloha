import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateTimeFr, calendarFr } from '../../core/fields'

export const CATEGORIES = ['Entité importante', 'Entité essentielle']

// Conformité NIS 2 (ITIL : gestion de la sécurité de l'information) :
// évaluation d'un périmètre au regard du Référentiel Cyber France (ReCyF) de
// l'ANSSI. Règles NIS-xx : docs/reference/processus/conformite-nis2.md.
export const assessmentConfig = {
  // F15, étape 6 : fiche cible (en-tête d'action, informations en lecture par blocs).
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => (to === 'Brouillon' || (to === 'En cours' && from === 'Validée') ? 'recule' : undefined),
  stepLabel: (from, to) => ({ 'En cours': 'Commencer', Validée: 'Valider', Brouillon: 'Repasser en brouillon' }[to]),
  // F15, constat 60 : on vient répondre au questionnaire : la fiche s'ouvre sur cet onglet.
  defaultTab: 'Questionnaire',
  title: 'Évaluations',
  sub: 'Évaluations de conformité au Référentiel Cyber France (ReCyF) de l\'ANSSI : une réponse notée de 0 à 3 par exigence applicable, score et niveau de maturité.',
  api: api.assessments, basePath: '/assessments', linkType: 'assessment',
  createLabel: '+ Nouvelle évaluation', createTitle: 'Nouvelle évaluation NIS 2',
  empty: 'Aucune évaluation.', ownerLabel: 'Que je pilote',
  managerOnly: true,
  statuses: [
    { value: 'Brouillon', tone: 'new' }, { value: 'En cours', tone: 'progress' },
    { value: 'Validée', tone: 'done', manager: true },
  ],
  fields: [
    titleField('Intitulé', 'Ex. : Évaluation NIS 2 — SI de production, 2026'),
    { key: 'entityCategory', label: 'Catégorie d\'entité', type: 'select', options: CATEGORIES, required: true,
      default: CATEGORIES[0] },
    ownerField('Pilote'),
    // NIS-16 : 12 mois après la validation si vide ; reste modifiable une fois l'évaluation validée.
    { key: 'nextAssessmentDate', label: 'Prochaine évaluation', type: 'date', create: false },
    descriptionField('Périmètre', 'Systèmes d\'information, sites et activités couverts…', 3),
  ],
  columns: [
    { h: 'Catégorie', fold: true, v: r => r.entityCategory },
    { h: 'Pilote', fold: true, v: r => r.ownerDisplayName || '—' },
    { h: 'Prochaine évaluation', v: r => calendarFr(r.nextAssessmentDate) },
  ],
  meta: r => [r.validatedAt && `Validée par ${r.validatedBy} le ${dateTimeFr(r.validatedAt)}`,
    r.nextAssessmentDate && `Prochaine évaluation le ${calendarFr(r.nextAssessmentDate)}`],
  help: 'Une entité importante est évaluée sur les exigences « EI/EE », une entité essentielle sur toutes. Créée et validée par un gestionnaire ; tout le monde peut répondre au questionnaire. Une évaluation validée est figée : la rouvrir (statut « En cours ») pour la modifier ; seule la date de la prochaine évaluation (12 mois après la validation par défaut) reste modifiable, le pilote est relancé à l\'échéance.',
  linkHint: 'Actions d\'amélioration issues des écarts, CI et services du périmètre…',
}

export const SCORE_LABELS = ['0 — Absent', '1 — Partiel', '2 — Largement en place', '3 — Maîtrisé']
