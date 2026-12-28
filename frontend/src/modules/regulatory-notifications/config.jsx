import React from 'react'
import { api } from '../../api'
import { titleField, ownerField, dateTimeFr, toZonedInput } from '../../core/fields'

const YES_NO = [{ value: 'true', label: 'Oui' }, { value: 'false', label: 'Non' }]

/** Statuts d'envoi (DRG-05) et le champ de leur date. */
export const SENT = { 'Alerte précoce envoyée': 'earlyWarningSentAt', 'Notification envoyée': 'notificationSentAt', 'Rapport final envoyé': 'finalReportSentAt' }
const EARLY = ['Alerte précoce envoyée']
const NOTIFIED = ['Notification envoyée']
const pad = n => String(n).padStart(2, '0')

/** Temps restant ou dépassé, en mots : « 21 h 14 », « 2 j 5 h », « 35 min ». */
export const remaining = ms => {
  const m = Math.floor(Math.abs(ms) / 60000)
  if (m >= 48 * 60) return `${Math.floor(m / 1440)} j ${Math.floor((m % 1440) / 60)} h`
  return m >= 60 ? `${Math.floor(m / 60)} h ${pad(m % 60)}` : `${m} min`
}

/** Contenu figé à l'envoi (DRG-07), tel qu'il partira : aperçu de la boîte « Marquer … envoyée ». */
const FROZEN = [['summary', 'Résumé'], ['impact', 'Impact'], ['measuresTaken', 'Mesures prises']]
function FrozenPreview({ form }) {
  return (
    <div className="frozen-preview">
      <p className="small"><b>Contenu qui sera figé à cet envoi</b> : il restera consultable tel quel, même modifié ensuite.</p>
      <dl className="record-fields">{FROZEN.map(([k, l]) => (
        <div key={k} className="full"><dt>{l}</dt><dd className="is-text">{form[k] || <span className="muted">Non renseigné</span>}</dd></div>))}
      </dl>
    </div>
  )
}

/** Prochaine échéance d'une déclaration : étape et date, en rouge si dépassée (DRG-11). */
export const nextDue = r => {
  if (!r.nextStep) return '—'
  const late = new Date(r.nextDueAt) < new Date()
  return <span className={late ? 'row-date is-late' : undefined}>{r.nextStep} · {dateTimeFr(r.nextDueAt)}</span>
}

// Déclarations réglementaires (DRG) : obligations de déclaration des incidents de sécurité
// (NIS 2, RGPD). Tafarina calcule les échéances légales et garde la trace des envois faits
// sur le portail de l'autorité.
export const declarationConfig = {
  title: 'Déclarations réglementaires',
  sub: 'Déclarations des incidents de sécurité aux autorités (NIS 2 : ANSSI ; RGPD : CNIL) : échéances légales, contenu et envois.',
  api: api.regulatoryNotifications, basePath: '/regulatory-notifications', linkType: 'notification',
  // Créées par la qualification d'un incident de sécurité (INC-42), depuis sa fiche.
  noCreate: true,
  empty: { title: 'Aucune déclaration', text: 'Une déclaration naît de la qualification d’un incident de sécurité : elle se crée depuis l’incident.' }, ownerLabel: 'Dont je suis responsable',
  statuses: [
    { value: 'À qualifier', tone: 'new' }, { value: 'À déclarer', tone: 'progress', manager: true },
    { value: 'Alerte précoce envoyée', tone: 'progress', manager: true },
    { value: 'Notification envoyée', tone: 'progress', manager: true },
    { value: 'Rapport final envoyé', tone: 'progress', manager: true },
    { value: 'Close', tone: 'done', manager: true }, { value: 'Non requise', tone: 'closed', manager: true },
  ],
  // Champs fixés à la création, renvoyés tels quels.
  keep: r => ({ incidentId: r.incidentId, regime: r.regime }),
  fields: [
    titleField('Titre'),
    ownerField('Responsable de la déclaration'),
    { key: '_delays', type: 'heading', label: 'Autorité et délais', hint: 'Délais légaux en heures calendaires, depuis la prise de connaissance.' },
    { key: 'authority', label: 'Autorité', managerOnly: true },
    { key: 'awareAt', label: 'Prise de connaissance', type: 'datetime', managerOnly: true },
    { key: 'awareAtReason', label: 'Motif du changement de la prise de connaissance', managerOnly: true, full: true,
      placeholder: 'Obligatoire si la prise de connaissance change : elle déplace les échéances.' },
    { key: '_content', type: 'heading', label: 'Contenu', hint: 'Complété par tous tant que la déclaration n’est pas close ; figé à chaque envoi.' },
    { key: 'summary', label: 'Résumé', type: 'textarea', rows: 3, requiredIn: NOTIFIED },
    { key: 'impact', label: 'Impact (services, personnes, durée)', type: 'textarea', rows: 2, requiredIn: NOTIFIED },
    { key: 'measuresTaken', label: 'Mesures prises', type: 'textarea', rows: 2, requiredIn: NOTIFIED },
    { key: 'suspectedMalicious', label: 'Cause supposée malveillante', type: 'select', boolean: true, options: YES_NO, show: r => r.regime === 'NIS 2', requiredIn: EARLY },
    { key: 'crossBorderImpact', label: 'Effets transfrontières', type: 'select', boolean: true, options: YES_NO, show: r => r.regime === 'NIS 2', requiredIn: EARLY },
    // DRG-08 : rubriques du modèle de contenu de chaque régime.
    { key: 'severity', label: 'Gravité', type: 'select', options: ['Faible', 'Modérée', 'Importante', 'Critique'], show: r => r.regime === 'NIS 2' },
    { key: 'compromiseIndicators', label: 'Indicateurs de compromission', type: 'textarea', rows: 2, show: r => r.regime === 'NIS 2',
      placeholder: 'Adresses, domaines, empreintes, comptes utilisés…' },
    { key: 'breachNature', label: 'Nature de la violation', type: 'select', options: ['Confidentialité', 'Intégrité', 'Disponibilité'], show: r => r.regime === 'RGPD' },
    { key: 'personalDataCategories', label: 'Catégories de données', placeholder: 'Ex. : identité, coordonnées, données bancaires', show: r => r.regime === 'RGPD', requiredIn: NOTIFIED },
    { key: 'dataSubjectsCount', label: 'Nombre approximatif de personnes', type: 'number', show: r => r.regime === 'RGPD', requiredIn: NOTIFIED },
    { key: 'likelyConsequences', label: 'Conséquences probables pour les personnes', type: 'textarea', rows: 2, show: r => r.regime === 'RGPD' },
    { key: 'lateReason', label: 'Motifs du retard (au-delà de 72 h)', type: 'textarea', rows: 2, show: r => r.regime === 'RGPD' },
    { key: '_sent', type: 'heading', label: 'Envois', hint: 'Date réelle de chaque envoi sur le portail de l’autorité ; gestionnaires.' },
    { key: 'earlyWarningSentAt', label: 'Alerte précoce envoyée le', type: 'datetime', managerOnly: true, show: r => r.regime === 'NIS 2', requiredIn: EARLY },
    { key: 'notificationSentAt', label: 'Notification envoyée le', type: 'datetime', managerOnly: true, requiredIn: NOTIFIED },
    { key: 'finalReportSentAt', label: 'Rapport final envoyé le', type: 'datetime', managerOnly: true, show: r => r.regime === 'NIS 2', requiredIn: ['Rapport final envoyé'] },
    { key: 'authorityCaseRef', label: 'Référence du dossier chez l’autorité', managerOnly: true },
    { key: 'notRequiredReason', label: 'Motif de non-déclaration', type: 'textarea', rows: 2, managerOnly: true,
      placeholder: 'Obligatoire pour « Non requise ».', requiredIn: ['Non requise'] },
  ],
  columns: [
    { h: 'Régime', fold: true, v: r => r.regime },
    { h: 'Incident', fold: true, v: r => r.incidentReference },
    { h: 'Autorité', fold: true, v: r => r.authority },
    { h: 'Prochaine échéance', v: nextDue },
  ],
  meta: r => [`${r.regime} · ${r.authority}`, `Prise de connaissance le ${dateTimeFr(r.awareAt)}`],
  // F15, étape 6 : fiche cible (constats 63 à 66).
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => (to === 'Non requise' ? 'arrête' : undefined),
  stepLabel: (from, to) => ({
    'À déclarer': 'Confirmer : à déclarer', 'Alerte précoce envoyée': 'Marquer l’alerte précoce envoyée',
    'Notification envoyée': 'Marquer la notification envoyée', 'Rapport final envoyé': 'Marquer le rapport final envoyé',
    Close: 'Clore', 'Non requise': 'Déclarer non requise',
  }[to]),
  // Constat 66 : un envoi ne demande que sa date, proposée à maintenant ; la boîte montre le contenu
  // qui sera figé et ce qui manque encore (rubriques exigées par l'envoi).
  stepFields: to => (SENT[to] ? [SENT[to]] : undefined),
  // ORG-14 : l'heure de l'envoi, à l'heure de l'organisation.
  stepDefaults: to => (SENT[to] ? { [SENT[to]]: toZonedInput(new Date()) } : undefined),
  stepPreview: (to, form) => (SENT[to] ? <FrozenPreview form={form} /> : null),
  help: 'NIS 2 : alerte précoce sous 24 h, notification sous 72 h, rapport final un mois après la notification. RGPD : notification sous 72 h, motifs du retard au-delà. Chaque envoi se fait sur le portail de l’autorité ; Tafarina en garde la date et le contenu envoyé.',
  linkHint: 'Problème (cause racine du rapport final), changements correctifs, évaluation NIS 2…',
}
