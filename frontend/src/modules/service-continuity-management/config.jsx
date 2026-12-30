import { api } from '../../api'
import { titleField, ownerField, calendarFr } from '../../core/fields'
import { serviceLabel } from '../../core/useServices'
import { toForm, toPayload } from '../../core/components/RecordForm'

export const TYPES = ['Reprise', 'Crise']
/** Formats qui se planifient ; une activation réelle s'ouvre depuis un incident majeur. */
export const FORMATS = ['Sur table', 'Simulation', 'Grandeur réelle']
/** SCM-16 : format d'une Reprise ouverte depuis un incident majeur. */
export const ACTIVATION = 'Activation réelle'
export const SCENARIO_KINDS = [
  'Rançongiciel ou destruction logique', 'Perte d\'un site', 'Panne matérielle majeure',
  'Défaillance d\'un fournisseur ou d\'un opérateur', 'Perte de l\'annuaire ou des moyens d\'administration',
  'Erreur humaine ou corruption de données', 'Autre',
]

/** Reprise à un format mesuré : elle a un plan d'exécution et porte des mesures. */
export const measured = e => e.type === 'Reprise' && e.format !== 'Sur table'
/** Clos ou annulé, un exercice ne change plus. */
export const frozen = e => ['Clos', 'Annulé'].includes(e.status)
/** SCM-12 : démarré, un exercice garde son type, son format et ses services visés (une activation réelle En cours en ajoute, SCM-16). */
export const started = e => ['En cours', 'Réalisé'].includes(e?.status)
const servicesFixed = e => started(e) && !(e.format === ACTIVATION && e.status === 'En cours')

/** L'âge d'un fait en jours, dit comme on le dit : aujourd'hui, hier, il y a 12 jours. */
export const ago = days => (days === 0 ? 'aujourd’hui' : days === 1 ? 'hier' : `il y a ${days} jours`)

/**
 * Gestion de la continuité des services : registre et fiche des exercices de reprise et de crise. `services` : le
 * catalogue, pour choisir les services visés (un service en conception ne se vise pas).
 */
export const exerciseConfig = (services = []) => ({
  // Les étapes qui portent des données ont leur propre action, dans leur onglet : elles ne sont pas des boutons d'en-tête.
  stepIntent: (from, to) => ({ Annulé: 'arrête' }[to]),
  stepLabel: (from, to) => ({ Préparé: 'Déclarer préparé', Annulé: 'Annuler l’exercice' }[to]),
  title: 'Registre des exercices',
  sub: 'Les exercices de reprise et de crise : ce qui est prévu, préparé et réalisé, et ce qu’on en retient.',
  api: api.exercises, basePath: '/continuity/exercises', linkType: 'exercise', managerOnly: true,
  // SCM-08, SCM-09 : clos ou annulé, l'exercice ne se modifie plus, par personne.
  frozen,
  createLabel: '+ Planifier un exercice', createTitle: 'Planifier un exercice',
  empty: 'Aucun exercice au registre.', ownerLabel: 'Que j’organise',
  filter: { key: 'type', title: 'Type', label: 'Tous les types', options: TYPES },
  statuses: [
    { value: 'Planifié', tone: 'new' }, { value: 'Préparé', tone: 'progress' },
    { value: 'En cours', tone: 'progress', ownAction: true }, { value: 'Réalisé', tone: 'done', ownAction: true },
    { value: 'Clos', tone: 'closed', ownAction: true }, { value: 'Annulé', tone: 'closed' },
  ],
  fields: [
    titleField('Titre', 'Ex. : Perte du site principal, reprise de la messagerie'),
    { key: 'type', label: 'Type', type: 'select', required: true, default: 'Reprise', options: TYPES, readOnly: (form, record) => started(record),
      hint: 'Reprise : des services sont remis en marche. Crise : l’organisation est mise en situation.' },
    // SCM-16 : une activation réelle garde son format, qui ne se choisit pas ailleurs.
    { key: 'format', label: 'Format', type: 'select', required: true, default: 'Sur table',
      options: (form, record) => (record?.format === ACTIVATION ? [ACTIVATION] : FORMATS), readOnly: (form, record) => started(record),
      hint: 'Sur table : le plan se discute, rien n’est exécuté. Simulation et grandeur réelle : il s’exécute, et se mesure.' },
    { key: 'scenarioKind', label: 'Nature du scénario', type: 'select', required: true, default: 'Autre', options: SCENARIO_KINDS },
    { key: 'plannedOn', label: 'Date prévue', type: 'date', required: true, when: (form, record) => record?.format !== ACTIVATION },
    ownerField('Organisateur'),
    { key: 'serviceIds', label: 'Services visés', type: 'checklist', numeric: true, read: r => r.services?.map(s => s.id),
      readOnly: (form, record) => servicesFixed(record),
      options: services.filter(s => s.status !== 'En conception').map(s => ({ value: s.id, label: serviceLabel(s) })),
      emptyOptions: 'Aucun service En service au catalogue.', hint: 'Une Reprise vise au moins un service ; une Crise peut n’en viser aucun.' },
    { key: 'scenario', label: 'Scénario', type: 'textarea', rows: 3, requiredIn: ['Préparé'], placeholder: 'La situation simulée.' },
    { key: 'objectives', label: 'Objectifs', type: 'textarea', rows: 3, requiredIn: ['Préparé'], placeholder: 'Ce que l’exercice doit montrer.' },
    { key: 'cancellationReason', label: 'Motif de l’annulation', type: 'textarea', rows: 2, create: false, requiredIn: ['Annulé'],
      when: f => f.status === 'Annulé' },
  ],
  blocks: [
    { title: 'Exercice', fields: ['title', 'type', 'format', 'scenarioKind', 'plannedOn', 'ownerId'] },
    { title: 'Champ', fields: ['serviceIds'] },
    { title: 'Préparation', fields: ['scenario', 'objectives'] },
  ],
  columns: [
    { h: 'Type', v: r => r.type },
    { h: 'Format', fold: true, v: r => r.format },
    { h: 'Date prévue', v: r => calendarFr(r.plannedOn) },
    { h: 'Services visés', fold: true, v: r => r.services?.map(s => s.title).join(', ') || '—' },
    { h: 'Organisateur', fold: true, v: r => r.ownerDisplayName || '—' },
  ],
  help: 'Un exercice se prépare avec son scénario, ses objectifs et au moins un participant ; une Reprise à un format mesuré, avec son plan d’exécution. Il s’annule avec un motif, tant qu’il n’est pas démarré.',
  linkHint: 'Problèmes, changements, améliorations ou incidents liés à l’exercice…',
})

/** La fiche telle que l'API l'attend, pour une écriture qui n'en change qu'une partie (participants). */
export const exercisePayload = (config, record) => ({ ...toPayload(config.fields, toForm(config.fields, record)), status: record.status })
