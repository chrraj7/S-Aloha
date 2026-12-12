import React from 'react'
import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateTimeFr } from '../../core/fields'
import TriageSuggestions from './TriageSuggestions'

// Gestion des incidents (ITIL) : minimiser l'impact négatif des incidents
// en rétablissant le service normal au plus vite.
/** INC-24 : tonalité de l'état SLA (dépassé, en risque, suspendu En attente…). */
export const SLA_TONE = { 'SLA breached': 't-bad', 'SLA at risk': 't-wait', 'SLA suspended': 't-closed', 'Within SLA': 't-done',
  'SLA met': 't-done', 'SLA missed': 't-bad' }
export const SlaBadge = ({ state }) => (state && state !== 'No SLA' ? <span className={'badge ' + (SLA_TONE[state] ?? '')}>{state}</span> : null)

/** Statuts qui exigent la résolution et son code. */
const RESOLVED = ['Resolved', 'Closed']

/** Mention d'échéance : texte simple tant qu'elle tient, mise en avant une fois dépassée. */
const late = (due, text) => (new Date(due) < new Date() ? { text, tone: 'bad' } : text)

export const incidentConfig = {
  title: 'Incidents',
  sub: 'Déclarez une panne, suivez sa résolution et son SLA.',
  api: api.incidents, basePath: '/incidents', linkType: 'incident',
  createLabel: '+ Déclarer un incident', createTitle: 'Déclarer un incident',
  empty: 'Aucun incident enregistré.', ownerLabel: 'Assignés à moi',
  statuses: [
    { value: 'New', tone: 'new' }, { value: 'In progress', tone: 'progress' },
    { value: 'On hold', tone: 'wait' }, { value: 'Resolved', tone: 'done' }, { value: 'Closed', tone: 'closed' },
  ],
  fields: [
    titleField('Titre', 'Ex. : Messagerie inaccessible depuis le site de Tana'),
    descriptionField('Description', 'Symptômes, utilisateurs touchés, depuis quand…'),
    { key: 'impact', label: 'Impact', type: 'select', options: ['Low', 'Medium', 'High'], required: true, default: 'Medium' },
    { key: 'urgency', label: 'Urgence', type: 'select', options: ['Low', 'Medium', 'High'], required: true, default: 'Medium' },
    { key: 'category', label: 'Catégorie', placeholder: 'Réseau, Workstation, Application…' },
    { key: 'affectedService', label: 'Service affecté', placeholder: 'Ex. : Messagerie' },
    // INC-04, INC-05 : canal de signalement et utilisateur affecté (déclarant métier).
    { key: 'channel', label: 'Canal', type: 'select', options: ['Portal', 'Phone', 'Email', 'Monitoring', 'On site'] },
    { key: 'callerId', nameKey: 'callerDisplayName', label: 'Utilisateur affecté', type: 'person' },
    // INC-06 : la prise en charge (En cours) exige un responsable.
    { ...ownerField('Assigné à'), requiredIn: ['In progress'] },
    // INC-17 : changer de groupe responsable (escalade fonctionnelle) se motive.
    { key: 'escalationReason', label: 'Motif d’escalade', type: 'textarea', rows: 2, create: false,
      placeholder: 'Obligatoire pour confier l’incident à un autre groupe.',
      // F15, constat 47 : seulement quand on change de responsable (ou qu'un motif existe).
      when: (f, r) => !!f.escalationReason || (!!r?.ownerId && f.ownerId !== r.ownerId) },
    { key: 'isMajor', label: 'Gravité', type: 'checkbox', checkboxLabel: 'Incident majeur', managerOnly: true },
    // INC-40 : tout rôle marque un incident de sécurité (cyber), qui peut appeler des déclarations réglementaires.
    { key: 'isSecurity', label: 'Sécurité', type: 'checkbox', checkboxLabel: 'Incident de sécurité (cyber)' },
    { key: 'resolution', label: 'Résolution', type: 'textarea', create: false, rows: 3,
      placeholder: 'Ce qui a rétabli le service.', requiredIn: RESOLVED,
      when: f => RESOLVED.includes(f.status) || !!f.resolution },
    { key: 'resolutionCode', label: 'Code de résolution', type: 'select', create: false, requiredIn: RESOLVED,
      options: ['Fix applied', 'Workaround', 'Resolved without action', 'Not reproducible', 'Duplicate'],
      when: f => RESOLVED.includes(f.status) || !!f.resolutionCode },
    // INC-07 : motif obligatoire pour passer En attente ; l'horloge SLA s'arrête pendant l'attente (INC-22).
    { key: 'onHoldReason', label: 'Motif d\'attente', type: 'select', create: false, requiredIn: ['On hold'],
      options: ['Awaiting user', 'Awaiting supplier', 'Awaiting change'],
      when: f => f.status === 'On hold' || !!f.onHoldReason },
    // INC-11 : rouvrir un incident résolu se motive ; le motif reste affiché ensuite.
    { key: 'reopenReason', label: 'Motif de réouverture', type: 'textarea', create: false, rows: 2,
      placeholder: 'Pourquoi l’incident n’est pas résolu.', requiredIn: ['In progress'],
      when: (f, r) => !!f.reopenReason || (RESOLVED.includes(r?.status) && !RESOLVED.includes(f.status)) },
  ],
  // F15, étape 6 : fiche cible — en-tête d'action, informations en lecture par blocs.
  blocks: [
    { title: 'Description', fields: ['title', 'description'] },
    { title: 'Classification', fields: ['impact', 'urgency', 'category', 'affectedService', 'serviceId', 'channel'] },
    { title: 'Personnes', fields: ['callerId', 'ownerId', 'escalationReason'] },
    { title: 'Gravité et sécurité', fields: ['isMajor', 'isSecurity'] },
    { title: 'Résolution', fields: ['resolution', 'resolutionCode', 'onHoldReason', 'reopenReason'] },
  ],
  // Constat 38 : une étape porte le nom de ce qu'elle fait, selon d'où l'on part.
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => (to === 'On hold' ? 'arrête' : to === 'New' || (to === 'In progress' && RESOLVED.includes(from)) ? 'recule' : undefined),
  stepLabel: (from, to) => (to === 'In progress' ? (from === 'On hold' ? 'Reprendre' : RESOLVED.includes(from) ? 'Rouvrir' : 'Prendre en charge')
    : { 'On hold': 'Mettre en attente', Resolved: 'Résoudre', Closed: 'Clore', New: 'Remettre à Nouveau' }[to]),
  // INC-17 : confier l'incident à un autre groupe, motif compris, sans changer de statut.
  actions: [{ label: 'Escalader…', fields: ['ownerId', 'escalationReason'], when: r => !RESOLVED.includes(r.status),
    intro: 'Confier l’incident à un autre groupe ou à une autre personne ; le motif est tracé.' }],
  // INC-27 : début constaté, saisi par l'API (supervision) et absent du formulaire ; renvoyé
  // tel quel, sans quoi l'enregistrement de la fiche l'efface et l'incident sort du MTTD.
  keep: r => ({ occurredAt: r.occurredAt }),
  columns: [
    { h: 'Priorité', sort: 'priority', v: r => <span className={'badge ' + r.priority}>{r.priority}</span> },
    { h: 'Service', fold: true, v: r => r.affectedService || '—' },
    { h: 'SLA', v: r => <SlaBadge state={r.slaState} /> },
    { h: 'Assigné à', fold: true, v: r => r.ownerDisplayName || '—' },
  ],
  badges: r => <>
    <span className={'badge ' + r.priority}>{r.priority}</span>{' '}
    {r.isMajor && <span className="badge t-bad">Majeur</span>}{' '}
    {r.isSecurity && <span className="badge t-bad">Sécurité</span>}{' '}
    <SlaBadge state={r.slaState} />
  </>,
  // SLM-13, INC-21 : échéances tirées du SLA en vigueur du service.
  // Une échéance dépassée sort du gris de l'en-tête (ton `bad`).
  meta: r => [!r.firstResponseAt && r.responseDueAt && late(r.responseDueAt, `Prise en charge attendue avant le ${dateTimeFr(r.responseDueAt)}`),
    r.firstResponseAt && `Pris en charge le ${dateTimeFr(r.firstResponseAt)}`,
    !r.resolvedAt && r.resolutionDueAt && late(r.resolutionDueAt, `Résolution attendue avant le ${dateTimeFr(r.resolutionDueAt)}`),
    r.resolvedAt && `Résolu le ${dateTimeFr(r.resolvedAt)}`,
    r.reopenCount > 0 && `Rouvert ${r.reopenCount} fois`,
    r.status === 'On hold' && r.onHoldSince && `En attente depuis le ${dateTimeFr(r.onHoldSince)} (horloge SLA suspendue)`,
    r.holdFollowUp && 'Attente de plus de 5 jours ouvrés : relancer',
    r.heldMinutes > 0 && `Attente cumulée : ${Math.round(r.heldMinutes / 6) / 10} h de service`],
  help: 'Prise en charge (En cours) : un responsable. Attente : un motif ; l\'horloge SLA s\'arrête et reprend au retour En cours. Résolution : description et code ; un doublon est relié à l\'incident conservé (onglet Liens). Réouverture : un motif, dans les 10 jours ouvrés. Même panne : rattacher l\'incident à un parent ; résoudre le parent résout ses enfants. Une attente de plus de 5 jours ouvrés remonte au responsable. Incident majeur : déclaré par un gestionnaire ; il se résout relié à un problème. Confier l\'incident à un autre groupe se motive.',
  suggestOnTyping: true,
  // TRI-02 : suggestions du tri assisté à la saisie, s'il est activé.
  createExtras: ({ form, merge }) => <TriageSuggestions form={form} merge={merge} />,
  // F15, constat 51 : « c'est la même panne » choisi à la saisie : l'incident créé est rattaché au parent (INC-16).
  afterCreate: (r, form) => (form._parent ? api.incidents.setParent(r.id, form._parent) : null),
  // TRI-09 : les suggestions appliquées à la saisie partent avec la création, pour l'origine et la mesure.
  createOptions: form => (form._triage?.length
    ? { headers: { 'X-S-Aloha-Suggestions': encodeURIComponent(JSON.stringify(form._triage)) } } : undefined),
  linkHint: 'Problème sous-jacent, CI touchés, article de connaissance appliqué…',
}
