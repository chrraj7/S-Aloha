import React from 'react'
import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateFr } from '../../core/fields'

// Gestion des problèmes (ITIL) : réduire la probabilité et l'impact des incidents en
// identifiant leurs causes et en gérant les contournements et les erreurs connues.

/** Codes de clôture (PRB-13) selon le statut d'origine ; une transition forcée les admet tous. */
export const CLOSURE_CODES = ['Corrigé', 'Erreur connue acceptée', 'Doublon', 'Non retenu']
const CLOSURE_FROM = { Résolu: ['Corrigé'], 'Erreur connue': ['Erreur connue acceptée'], Nouveau: ['Doublon', 'Non retenu'] }
const DONE = ['Résolu', 'Clos']

/**
 * F15, constat 53 : la fiche d'un problème rejoint la fiche commune (onglets communs, pièces
 * jointes comprises) et sa forme cible : en-tête d'action, blocs en lecture.
 */
export const problemConfig = {
  title: 'Problèmes', api: api.problems, basePath: '/problems', linkType: 'problem',
  // PER-06 : qualifier le problème revient au gestionnaire de son périmètre.
  managerOnly: true,
  statuses: [
    { value: 'Nouveau', tone: 'new' }, { value: 'En analyse', tone: 'progress' }, { value: 'Erreur connue', tone: 'wait' },
    { value: 'Résolu', tone: 'done' }, { value: 'Clos', tone: 'closed' },
  ],
  fields: [
    titleField('Titre'),
    descriptionField('Description'),
    { key: 'impact', label: 'Impact', type: 'select', options: ['Faible', 'Moyen', 'Élevé'], required: true },
    { key: 'urgency', label: 'Urgence', type: 'select', options: ['Faible', 'Moyenne', 'Élevée'], required: true },
    { key: 'category', label: 'Catégorie' },
    { key: 'source', label: 'Source', type: 'select', required: true, default: 'Réactif',
      options: [{ value: 'Réactif', label: 'Réactif — issu d’incidents' }, { value: 'Proactif', label: 'Proactif — tendance, analyse de risque' }] },
    { key: 'affectedService', label: 'Service affecté' },
    // PRB-21 : le gestionnaire du problème ; vide, l'API désigne le gestionnaire qui enregistre.
    ownerField('Gestionnaire du problème'),
    { key: 'knownErrorWorkaround', label: 'Contournement (erreur connue)', type: 'textarea', rows: 2, requiredIn: ['Erreur connue'],
      placeholder: 'Solution de contournement documentée si le problème devient une erreur connue.' },
    { key: 'rootCause', label: 'Cause racine validée', type: 'textarea', rows: 2, requiredIn: ['Résolu'],
      placeholder: 'Renseignée à l’issue de l’analyse. Obligatoire pour résoudre.' },
    // PRB-10 : rouvrir un problème résolu ou clos exige un motif ; il reste affiché jusqu'à la résolution suivante.
    { key: 'reopenReason', label: 'Motif de réouverture', type: 'textarea', rows: 2, requiredIn: ['En analyse'],
      when: (f, r) => !!f.reopenReason || (DONE.includes(r?.status) && f.status === 'En analyse'),
      placeholder: 'Récidive constatée, correctif inefficace…' },
    { key: 'closureCode', label: 'Code de clôture', type: 'select', requiredIn: ['Clos'], when: f => f.status === 'Clos' || !!f.closureCode,
      options: (f, r) => (!r || r.status === 'Clos' ? CLOSURE_CODES : CLOSURE_FROM[r.status] ?? CLOSURE_CODES) },
  ],
  // Sans lui, l'API efface l'ancien service saisi en texte (avant le catalogue).
  keep: r => ({ affectedService: r.affectedService }),
  badges: r => <span className={'badge ' + r.priority}>{r.priority}</span>,
  meta: r => [r.resolvedAt && `Résolu le ${dateFr(r.resolvedAt)}`, r.closureCode && `Clôture : ${r.closureCode}`,
    r.ownerDisplayName && `Gestionnaire : ${r.ownerDisplayName}`],
  readView: true,
  blocks: [
    { title: 'Description', fields: ['title', 'description'] },
    { title: 'Classification', fields: ['impact', 'urgency', 'category', 'source', 'affectedService', 'serviceId'] },
    { title: 'Gestion', fields: ['ownerId'] },
    { title: 'Cause et contournement', fields: ['rootCause', 'knownErrorWorkaround'] },
    { title: 'Clôture', fields: ['reopenReason', 'closureCode'] },
  ],
  stepLabel: (from, to) => (to === 'En analyse' ? (DONE.includes(from) ? 'Rouvrir' : 'Analyser')
    : { 'Erreur connue': 'Déclarer erreur connue', Résolu: 'Résoudre', Clos: 'Clore' }[to]),
  help: 'Réactif : relié à au moins un incident avant l’analyse. Erreur connue : un contournement documenté. Résolu : la cause racine validée, et les actions correctives terminées ou annulées (une erreur connue, au moins une terminée). Clos : un code de clôture selon l’origine ; un doublon est relié au problème conservé. Rouvrir se motive.',
  linkHint: 'Incidents à l’origine, changement qui corrige, article d’erreur connue…',
}
