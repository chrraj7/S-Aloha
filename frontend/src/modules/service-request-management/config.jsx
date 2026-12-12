import { api } from '../../api'
import { IconIncident } from '../../core/components/icons'
import { titleField, descriptionField, ownerField, dateTimeFr, dueDateFr } from '../../core/fields'

// Gestion des demandes de service (ITIL) : traiter les demandes prédéfinies
// initiées par les utilisateurs, de façon efficace et conviviale.
export const requestConfig = {
  title: 'Demandes',
  sub: 'Demandez un accès, du matériel ou une information, et suivez le traitement de votre demande.',
  api: api.requests, basePath: '/requests', linkType: 'request',
  createLabel: '+ Nouvelle demande', createTitle: 'Nouvelle demande de service',
  empty: 'Aucune demande enregistrée.', ownerLabel: 'Traitées par moi',
  statuses: [
    { value: 'Submitted', tone: 'new' }, { value: 'Approved', tone: 'progress', manager: true },
    { value: 'Rejected', tone: 'bad', manager: true }, { value: 'Cancelled', tone: 'closed' },
    { value: 'In progress', tone: 'progress' }, { value: 'Fulfilled', tone: 'done' }, { value: 'Closed', tone: 'closed' },
  ],
  fields: [
    titleField('Titre', 'Ex. : Accès VPN pour un nouvel arrivant'),
    { key: 'requestedItem', label: 'Objet demandé', placeholder: 'Repris du modèle s\'il est vide ; sinon : accès VPN, poste portable…' },
    { key: 'requestedFor', nameKey: 'requestedForDisplayName', label: 'Bénéficiaire', type: 'person' },
    // REQ-22 : calculée depuis le modèle à l'approbation ; ensuite, un gestionnaire seulement la modifie.
    // Un instant ou un jour saisi : lu par `dueDateFr` (ORG-11).
    { key: 'dueDate', label: 'Échéance', type: 'date', format: dueDateFr },
    // REQ-06 : la prise en charge exige un responsable.
    { ...ownerField('Traitée par'), requiredIn: ['In progress'] },
    descriptionField('Précisions'),
    { key: 'rejectionReason', label: 'Motif de rejet', type: 'textarea', rows: 2, create: false, requiredIn: ['Rejected'],
      when: f => f.status === 'Rejected' || !!f.rejectionReason,
      placeholder: 'Obligatoire pour rejeter : communiqué au demandeur.' },
    // REQ-10 : contestation d'une demande satisfaite (demandeur, bénéficiaire, gestionnaire).
    { key: 'contestReason', label: 'Motif de contestation', type: 'textarea', rows: 2, create: false, requiredIn: ['In progress'],
      when: (f, r) => !!f.contestReason || (r?.status === 'Fulfilled' && f.status === 'In progress'),
      placeholder: 'Obligatoire pour renvoyer une demande satisfaite En cours : ce qui n’est pas conforme.' },
  ],
  columns: [
    { h: 'Objet demandé', fold: true, v: r => r.requestedItem },
    { h: 'Bénéficiaire', fold: true, v: r => r.requestedForDisplayName || '—' },
    // REQ-30 : en retard le lendemain de l'échéance.
    { h: 'Échéance', sort: 'dueDate', v: r => <span style={r.overdue ? { color: 'var(--accent-red)', fontWeight: 700 } : {}}>{dueDateFr(r.dueDate)}{r.overdue && <> <IconIncident size={13} className="inline-icon" /><span className="sr-only"> (dépassée)</span></>}</span> },
  ],
  meta: r => [r.approvedAt && `Approuvée par ${r.approvedBy} le ${dateTimeFr(r.approvedAt)}`,
    r.overdue && { text: `En retard : échéance du ${dueDateFr(r.dueDate)} dépassée`, tone: 'bad' },
    r.contestReason && `Contestée : ${r.contestReason}`, r.cancelReason && `Annulée — ${r.cancelReason}`,
    r.autoClosed && 'Close automatiquement, sans contestation dans les 5 jours ouvrés',
    r.satisfactionScore && `Satisfaction : ${r.satisfactionScore}/5${r.satisfactionComment ? ` — ${r.satisfactionComment}` : ''}`],
  help: 'Une demande se crée depuis un modèle du catalogue, qui en donne l\'objet, le service, le délai et le groupe qui la traite. Elle est approuvée (ou rejetée) par un gestionnaire avant d\'être traitée, sauf modèle pré-approuvé. Le bénéficiaire est par défaut le demandeur. Satisfaite, elle se conteste dans les 5 jours ouvrés, avec un motif. Un besoin non standard se requalifie en changement ou en incident. Les tâches du modèle sont créées à l\'approbation ; la demande n\'est satisfaite que ses tâches terminées ou annulées. Le demandeur confirme la clôture, sinon elle est automatique 5 jours ouvrés après la satisfaction.',
  suggestOnTyping: true,
  linkHint: 'Service du catalogue concerné, changement standard déclenché…',
  // F15, étape 6 : fiche cible.
  blocks: [
    { title: 'Demande', fields: ['title', 'requestedItem', 'serviceId', 'requestedFor', 'description'] },
    { title: 'Traitement', fields: ['ownerId', 'dueDate'] },
    { title: 'Décisions', fields: ['rejectionReason', 'contestReason'] },
  ],
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => (['Rejected', 'Cancelled'].includes(to) ? 'arrête' : to === 'In progress' && from === 'Fulfilled' ? 'recule' : undefined),
  stepLabel: (from, to) => (to === 'In progress' ? (from === 'Fulfilled' ? 'Contester' : 'Prendre en charge') : {
    Approved: 'Approuver', Rejected: 'Rejeter', Cancelled: 'Annuler la demande', Fulfilled: 'Marquer satisfaite', Closed: 'Confirmer la clôture',
  }[to]),
}

/** REQ-20 : choix du modèle à la création (modèles actifs du catalogue). */
export const catalogField = items => ({
  key: 'catalogItemId', label: 'Modèle du catalogue', type: 'select', numeric: true, onlyCreate: true,
  options: items.map(i => ({ value: i.id, label: i.requiresApproval ? i.name : `${i.name} (pré-approuvé)` })),
})
