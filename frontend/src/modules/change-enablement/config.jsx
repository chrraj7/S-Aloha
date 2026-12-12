import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateTimeFr } from '../../core/fields'

// Habilitation des changements (ITIL) : maximiser le nombre de changements
// réussis en évaluant les risques, en autorisant et en gérant le calendrier.
export const changeStatuses = [
  { value: 'Requested', tone: 'new' }, { value: 'Assessed', tone: 'wait' },
  { value: 'Authorised', tone: 'progress', manager: true }, { value: 'Rejected', tone: 'bad', manager: true },
  { value: 'Scheduled', tone: 'progress' }, { value: 'Implemented', tone: 'done' }, { value: 'Closed', tone: 'closed' },
]

/** Statuts de la mise en œuvre : dates réelles et résultat (CHG-14). */
const DONE = ['Implemented', 'Closed']

export const changeConfig = {
  title: 'Changements',
  sub: 'Proposez un changement, faites-le autoriser et planifiez-le ; suivez sa mise en œuvre.',
  api: api.changes, basePath: '/changes', linkType: 'change',
  createLabel: '+ Demander un changement', createTitle: 'Request for change',
  empty: 'Aucun changement enregistré.', ownerLabel: 'Sous ma responsabilité',
  statuses: changeStatuses,
  fields: [
    titleField('Titre', 'Ex. : Migration du serveur de fichiers vers le nouveau stockage'),
    { key: 'changeType', label: 'Type', type: 'select', options: ['Standard', 'Normal', 'Emergency'], required: true, default: 'Normal' },
    { key: 'risk', label: 'Risque', type: 'select', options: ['Low', 'Medium', 'High'], required: true, default: 'Medium' },
    { key: 'plannedStart', label: 'Début planifié', type: 'datetime', requiredIn: ['Scheduled'] },
    { key: 'plannedEnd', label: 'Fin planifiée', type: 'datetime', requiredIn: ['Scheduled'] },
    ownerField('Responsable du changement'),
    descriptionField('Justification et périmètre'),
    { key: 'implementationPlan', label: 'Plan de mise en œuvre', type: 'textarea', rows: 3 },
    { key: 'backoutPlan', label: 'Plan de retour arrière', type: 'textarea', rows: 3 },
    // CHG-14 : dates réelles (début exigé pour Mis en œuvre, fin pour Clos).
    { key: 'actualStart', label: 'Début réel', type: 'datetime', create: false, requiredIn: ['Implemented'],
      when: f => DONE.includes(f.status) || !!f.actualStart },
    { key: 'actualEnd', label: 'Fin réelle', type: 'datetime', create: false, requiredIn: ['Closed'], when: f => DONE.includes(f.status) || !!f.actualEnd },
    { key: 'outcome', label: 'Résultat', type: 'select', options: ['Successful', 'Failed'], create: false, when: f => DONE.includes(f.status) || !!f.outcome },
    // CHG-15 : exigée avant de clore un changement urgent ou échoué.
    { key: 'pirNotes', label: 'Revue post-implémentation', type: 'textarea', rows: 3, create: false, requiredIn: ['Closed'],
      when: f => !!f.pirNotes || (f.status === 'Closed' && (f.changeType === 'Emergency' || f.outcome === 'Failed')),
      placeholder: 'Ce qui s\'est passé, causes, enseignements. Obligatoire pour clore un changement urgent ou échoué.' },
    // CHG-22 : exigé de l'autorité qui autorise un changement en conflit de calendrier.
    { key: 'conflictComment', label: 'Commentaire sur le conflit de calendrier', type: 'textarea', rows: 2, create: false, managerOnly: true,
      placeholder: 'Obligatoire pour autoriser un changement en conflit : pourquoi le conflit est acceptable, ou comment il sera géré.' },
    { key: 'rejectionReason', label: 'Motif de rejet', type: 'textarea', rows: 2, create: false, requiredIn: ['Rejected'],
      when: f => f.status === 'Rejected' || !!f.rejectionReason,
      placeholder: 'Obligatoire pour rejeter : communiqué au demandeur.' },
  ],
  // F15, étape 6 : fiche cible.
  blocks: [
    { title: 'Description', fields: ['title', 'description'] },
    { title: 'Évaluation', fields: ['changeType', 'risk', 'serviceId', 'implementationPlan', 'backoutPlan'] },
    { title: 'Planification', fields: ['ownerId', 'plannedStart', 'plannedEnd'] },
    { title: 'Mise en œuvre', fields: ['actualStart', 'actualEnd', 'outcome', 'pirNotes'] },
    { title: 'Décisions', fields: ['conflictComment', 'rejectionReason'] },
  ],
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => ({ Rejected: 'arrête', Requested: 'recule' }[to]),
  stepLabel: (from, to) => ({
    Requested: 'Renvoyer en demande', Assessed: 'Évaluer', Authorised: 'Autoriser', Rejected: 'Rejeter', Scheduled: 'Planifier',
    'Implemented': 'Marquer mis en œuvre', Closed: 'Clore',
  }[to]),
  columns: [
    { h: 'Type', v: r => r.changeType },
    { h: 'Risque', fold: true, v: r => r.risk },
    { h: 'Début planifié', v: r => <>{dateTimeFr(r.plannedStart)}{r.overrun && <span className="badge t-bad trailing">Dépassement</span>}</>},
  ],
  meta: r => [r.authorizedAt && `Autorisé par ${r.authorizedBy} le ${dateTimeFr(r.authorizedAt)}`,
    r.overrun && `Dépassement : fin planifiée le ${dateTimeFr(r.plannedEnd)}${r.actualEnd ? `, fin réelle le ${dateTimeFr(r.actualEnd)}` : ''}`,
    // CHG-30, CHG-31 : relance en cours.
    r.followUp && `À relancer : ${r.followUp.toLowerCase()}`],
  help: 'Standard : pré-autorisé. Normal et urgent : plans de mise en œuvre et de retour arrière pour l\'évaluation, puis autorisation par un gestionnaire. Planifié : début et fin. Un rejet se motive. Modifier le type, le risque, les plans ou le créneau d\'un changement autorisé redemande une autorisation. Standard : créé depuis un modèle standard, dont il reprend les plans et le risque. Normal à risque élevé : autorisé par le CAB (deux gestionnaires). Planification refusée dans une période de gel, sauf urgent. Normal et urgent : au moins un CI relié (onglet Liens) pour l\'évaluation ; le demandeur n\'autorise pas son propre changement. Implemented : début réel ; Clos : fin réelle et résultat, revue post-implémentation pour un changement urgent ou échoué. Un changement en conflit de calendrier s\'autorise avec un commentaire. Relancé quand sa fin planifiée passe sans mise en œuvre, ou s\'il reste mis en œuvre plus de 2 jours ouvrés sans être clos.',
  linkHint: 'Problème ou demande à l\'origine, CI modifiés…',
}

/** CHG-26 : choix du modèle standard à la création (obligatoire pour un changement Standard). */
export const standardModelField = models => ({
  key: 'standardModelId', label: 'Modèle standard (changement Standard)', type: 'select', numeric: true, onlyCreate: true,
  options: models.map(m => ({ value: m.id, label: `${m.name} (risque ${m.risk.toLowerCase()})` })),
})
