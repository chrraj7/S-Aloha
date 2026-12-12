import React from 'react'
import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateFr } from '../../core/fields'

// Gestion des problèmes (ITIL) : réduire la probabilité et l'impact des incidents en
// identifiant leurs causes et en gérant les contournements et les erreurs connues.

/** Codes de clôture (PRB-13) selon le statut d'origine ; une transition forcée les admet tous. */
export const CLOSURE_CODES = ['Fixed', 'Known error accepted', 'Duplicate', 'Not pursued']
const CLOSURE_FROM = { Resolved: ['Fixed'], 'Known error': ['Known error accepted'], New: ['Duplicate', 'Not pursued'] }
const DONE = ['Resolved', 'Closed']

/** Nombre d'actions correctives d'un problème, et combien sont en retard, en toutes lettres. */
export function ActionsCount({ total, overdue }) {
  if (!total) return '—'
  return <>{total}{overdue > 0 && <span className="badge t-bad trailing">dont {overdue} en retard</span>}</>
}

/**
 * F15, constat 53 : la fiche d'un problème rejoint la fiche commune (onglets communs, pièces
 * jointes comprises) et sa forme cible : en-tête d'action, blocs en lecture.
 */
export const problemConfig = {
  title: 'Problèmes', sub: 'Cherchez la cause des incidents qui se répètent ; suivez les erreurs connues et leurs actions correctives.',
  api: api.problems, basePath: '/problems', linkType: 'problem',
  // F15, constat 18 : le registre commun (filtres et page dans l'adresse, lignes en liens).
  createLabel: '+ Déclarer un problème', createTitle: 'Déclarer un problème',
  empty: 'Aucun problème à afficher.', ownerLabel: 'Dont je suis gestionnaire',
  searchPlaceholder: 'Titre ou référence',
  // PER-06 : qualifier le problème revient au gestionnaire de son périmètre.
  managerOnly: true,
  statuses: [
    { value: 'New', tone: 'new' }, { value: 'Under analysis', tone: 'progress' }, { value: 'Known error', tone: 'wait' },
    { value: 'Resolved', tone: 'done' }, { value: 'Closed', tone: 'closed' },
  ],
  fields: [
    titleField('Titre', 'Ex. : Latence récurrente sur l’ERP en fin de mois'),
    descriptionField('Description', 'Symptômes observés, incidents liés, périmètre impacté…'),
    { key: 'impact', label: 'Impact', type: 'select', options: ['Low', 'Medium', 'High'], required: true, default: 'Medium' },
    { key: 'urgency', label: 'Urgence', type: 'select', options: ['Low', 'Medium', 'High'], required: true, default: 'Medium' },
    { key: 'category', label: 'Catégorie', placeholder: 'Réseau, Serveur, Application…' },
    { key: 'source', label: 'Source', type: 'select', required: true, default: 'Reactive',
      options: [{ value: 'Reactive', label: 'Réactif — issu d’incidents' }, { value: 'Proactive', label: 'Proactif — tendance, analyse de risque' }] },
    { key: 'affectedService', label: 'Service affecté' },
    // PRB-21 : le gestionnaire du problème ; vide, l'API désigne le gestionnaire qui enregistre.
    ownerField('Gestionnaire du problème'),
    { key: 'knownErrorWorkaround', create: false, label: 'Contournement (erreur connue)', type: 'textarea', rows: 2, requiredIn: ['Known error'],
      placeholder: 'Solution de contournement documentée si le problème devient une erreur connue.' },
    { key: 'rootCause', create: false, label: 'Cause racine validée', type: 'textarea', rows: 2, requiredIn: ['Resolved'],
      placeholder: 'Renseignée à l’issue de l’analyse. Obligatoire pour résoudre.' },
    // PRB-10 : rouvrir un problème résolu ou clos exige un motif ; il reste affiché jusqu'à la résolution suivante.
    { key: 'reopenReason', create: false, label: 'Motif de réouverture', type: 'textarea', rows: 2, requiredIn: ['Under analysis'],
      when: (f, r) => !!f.reopenReason || (DONE.includes(r?.status) && f.status === 'Under analysis'),
      placeholder: 'Récidive constatée, correctif inefficace…' },
    { key: 'closureCode', create: false, label: 'Code de clôture', type: 'select', requiredIn: ['Closed'], when: f => f.status === 'Closed' || !!f.closureCode,
      options: (f, r) => (!r || r.status === 'Closed' ? CLOSURE_CODES : CLOSURE_FROM[r.status] ?? CLOSURE_CODES) },
  ],
  // Sans lui, l'API efface l'ancien service saisi en texte (avant le catalogue).
  keep: r => ({ affectedService: r.affectedService }),
  columns: [
    { h: 'Priorité', sort: 'priority', v: r => <span className={'badge ' + r.priority}>{r.priority}</span> },
    { h: 'Catégorie', fold: true, v: r => r.category || '—' },
    { h: 'Gestionnaire', fold: true, v: r => r.ownerDisplayName || '—' },
    // Constat 19 : le nombre d'actions dit combien sont en retard.
    { h: 'Actions', v: r => <ActionsCount total={r.actionsCount} overdue={r.overdueActionsCount} /> },
  ],
  badges: r => <span className={'badge ' + r.priority}>{r.priority}</span>,
  meta: r => [r.resolvedAt && `Résolu le ${dateFr(r.resolvedAt)}`, r.closureCode && `Clôture : ${r.closureCode}`,
    r.ownerDisplayName && `Gestionnaire : ${r.ownerDisplayName}`],
  blocks: [
    { title: 'Description', fields: ['title', 'description'] },
    { title: 'Classification', fields: ['impact', 'urgency', 'category', 'source', 'affectedService', 'serviceId'] },
    { title: 'Gestion', fields: ['ownerId'] },
    { title: 'Cause et contournement', fields: ['rootCause', 'knownErrorWorkaround'] },
    { title: 'Clôture', fields: ['reopenReason', 'closureCode'] },
  ],
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => (to === 'Closed' && from === 'New' ? 'arrête' : to === 'Under analysis' && DONE.includes(from) ? 'recule' : undefined),
  stepLabel: (from, to) => (to === 'Under analysis' ? (DONE.includes(from) ? 'Rouvrir' : 'Analyser')
    : { 'Known error': 'Déclarer erreur connue', Resolved: 'Résoudre', Closed: 'Clore' }[to]),
  help: 'Réactif : relié à au moins un incident avant l’analyse. Known error : un contournement documenté. Résolu : la cause racine validée, et les actions correctives terminées ou annulées (une erreur connue, au moins une terminée). Clos : un code de clôture selon l’origine ; un doublon est relié au problème conservé. Rouvrir se motive.',
  linkHint: 'Incidents à l’origine, changement qui corrige, article d’erreur connue…',
}
