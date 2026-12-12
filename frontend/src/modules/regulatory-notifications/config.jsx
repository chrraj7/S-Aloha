import React from 'react'
import { api } from '../../api'
import { titleField, ownerField, dateTimeFr, toZonedInput } from '../../core/fields'

const YES_NO = [{ value: 'true', label: 'Yes' }, { value: 'false', label: 'No' }]

/** Statuts d'envoi (DRG-05) et le champ de leur date. */
export const SENT = { 'Early warning sent': 'earlyWarningSentAt', 'Notification sent': 'notificationSentAt', 'Final report sent': 'finalReportSentAt' }
const EARLY = ['Early warning sent']
const NOTIFIED = ['Notification sent']
const pad = n => String(n).padStart(2, '0')

/** Temps restant ou dépassé, en mots : « 21 h 14 », « 2 j 5 h », « 35 min ». */
export const remaining = ms => {
  const m = Math.floor(Math.abs(ms) / 60000)
  if (m >= 48 * 60) return `${Math.floor(m / 1440)} j ${Math.floor((m % 1440) / 60)} h`
  return m >= 60 ? `${Math.floor(m / 60)} h ${pad(m % 60)}` : `${m} min`
}

/** Contenu figé à l'envoi (DRG-07), tel qu'il partira : aperçu de la boîte « Marquer … envoyée ». */
const FROZEN = [['summary', 'Summary'], ['impact', 'Impact'], ['measuresTaken', 'Measures taken']]
function FrozenPreview({ form }) {
  return (
    <div className="frozen-preview">
      <p className="small"><b>Content that will be frozen at this submission</b>: it will remain viewable as it is, even if changed later.</p>
      <dl className="record-fields">{FROZEN.map(([k, l]) => (
        <div key={k} className="full"><dt>{l}</dt><dd className="is-text">{form[k] || <span className="muted">Not specified</span>}</dd></div>))}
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
// (NIS 2, RGPD). S-Aloha calcule les échéances légales et garde la trace des envois faits
// sur le portail de l'autorité.
export const declarationConfig = {
  title: 'Regulatory notifications',
  sub: 'Notifications of security incidents to the authorities (NIS 2: ANSSI; GDPR: CNIL): legal deadlines, content and submissions.',
  api: api.regulatoryNotifications, basePath: '/regulatory-notifications', linkType: 'notification',
  // Créées par la qualification d'un incident de sécurité (INC-42), depuis sa fiche.
  noCreate: true,
  empty: { title: 'No notification', text: 'A notification comes from the qualification of a security incident: it is created from the incident.' }, ownerLabel: 'That I own',
  statuses: [
    { value: 'To qualify', tone: 'new' }, { value: 'To declare', tone: 'progress', manager: true },
    { value: 'Early warning sent', tone: 'progress', manager: true },
    { value: 'Notification sent', tone: 'progress', manager: true },
    { value: 'Final report sent', tone: 'progress', manager: true },
    { value: 'Closed', tone: 'done', manager: true }, { value: 'Not required', tone: 'closed', manager: true },
  ],
  // Champs fixés à la création, renvoyés tels quels.
  keep: r => ({ incidentId: r.incidentId, regime: r.regime }),
  fields: [
    titleField('Title'),
    ownerField('Notification owner'),
    { key: '_delays', type: 'heading', label: 'Authority and deadlines', hint: 'Legal deadlines in calendar hours, from awareness.' },
    { key: 'authority', label: 'Authority', managerOnly: true },
    { key: 'awareAt', label: 'Awareness', type: 'datetime', managerOnly: true },
    { key: 'awareAtReason', label: 'Reason for changing the awareness time', managerOnly: true, full: true,
      placeholder: 'Required if awareness changes: it moves the deadlines.' },
    { key: '_content', type: 'heading', label: 'Content', hint: 'Filled in by anyone as long as the notification is not closed; frozen at each submission.' },
    { key: 'summary', label: 'Summary', type: 'textarea', rows: 3, requiredIn: NOTIFIED },
    { key: 'impact', label: 'Impact (services, people, duration)', type: 'textarea', rows: 2, requiredIn: NOTIFIED },
    { key: 'measuresTaken', label: 'Measures taken', type: 'textarea', rows: 2, requiredIn: NOTIFIED },
    { key: 'suspectedMalicious', label: 'Suspected malicious cause', type: 'select', boolean: true, options: YES_NO, show: r => r.regime === 'NIS 2', requiredIn: EARLY },
    { key: 'crossBorderImpact', label: 'Cross-border effects', type: 'select', boolean: true, options: YES_NO, show: r => r.regime === 'NIS 2', requiredIn: EARLY },
    // DRG-08 : rubriques du modèle de contenu de chaque régime.
    { key: 'severity', label: 'Severity', type: 'select', options: ['Low', 'Moderate', 'Significant', 'Critical'], show: r => r.regime === 'NIS 2' },
    { key: 'compromiseIndicators', label: 'Indicators of compromise', type: 'textarea', rows: 2, show: r => r.regime === 'NIS 2',
      placeholder: 'Addresses, domains, fingerprints, accounts used…' },
    { key: 'breachNature', label: 'Nature of the breach', type: 'select', options: ['Confidentiality', 'Integrity', 'Availability'], show: r => r.regime === 'GDPR' },
    { key: 'personalDataCategories', label: 'Categories of data', placeholder: 'E.g.: identity, contact details, bank details', show: r => r.regime === 'GDPR', requiredIn: NOTIFIED },
    { key: 'dataSubjectsCount', label: 'Approximate number of people', type: 'number', show: r => r.regime === 'GDPR', requiredIn: NOTIFIED },
    { key: 'likelyConsequences', label: 'Likely consequences for the people', type: 'textarea', rows: 2, show: r => r.regime === 'GDPR' },
    { key: 'lateReason', label: 'Reasons for the delay (beyond 72 h)', type: 'textarea', rows: 2, show: r => r.regime === 'GDPR' },
    { key: '_sent', type: 'heading', label: 'Submissions', hint: 'Actual date of each submission on the authority\'s portal; managers.' },
    { key: 'earlyWarningSentAt', label: 'Early warning sent on', type: 'datetime', managerOnly: true, show: r => r.regime === 'NIS 2', requiredIn: EARLY },
    { key: 'notificationSentAt', label: 'Notification sent on', type: 'datetime', managerOnly: true, requiredIn: NOTIFIED },
    { key: 'finalReportSentAt', label: 'Final report sent on', type: 'datetime', managerOnly: true, show: r => r.regime === 'NIS 2', requiredIn: ['Final report sent'] },
    { key: 'authorityCaseRef', label: 'Case reference at the authority', managerOnly: true },
    { key: 'notRequiredReason', label: 'Reason for not notifying', type: 'textarea', rows: 2, managerOnly: true,
      placeholder: 'Required for “Not required”.', requiredIn: ['Not required'] },
  ],
  columns: [
    { h: 'Regime', fold: true, v: r => r.regime },
    { h: 'Incident', fold: true, v: r => r.incidentReference },
    { h: 'Authority', fold: true, v: r => r.authority },
    { h: 'Next deadline', v: nextDue },
  ],
  meta: r => [`${r.regime} · ${r.authority}`, `Awareness on ${dateTimeFr(r.awareAt)}`],
  // F15, étape 6 : fiche cible (constats 63 à 66).
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => (to === 'Not required' ? 'stop' : undefined),
  stepLabel: (from, to) => ({
    'To declare': 'Confirm: to declare', 'Early warning sent': 'Mark the early warning sent',
    'Notification sent': 'Mark the notification sent', 'Final report sent': 'Mark the final report sent',
    Closed: 'Close', 'Not required': 'Declare not required',
  }[to]),
  // Constat 66 : un envoi ne demande que sa date, proposée à maintenant ; la boîte montre le contenu
  // qui sera figé et ce qui manque encore (rubriques exigées par l'envoi).
  stepFields: to => (SENT[to] ? [SENT[to]] : undefined),
  // ORG-14 : l'heure de l'envoi, à l'heure de l'organisation.
  stepDefaults: to => (SENT[to] ? { [SENT[to]]: toZonedInput(new Date()) } : undefined),
  stepPreview: (to, form) => (SENT[to] ? <FrozenPreview form={form} /> : null),
  help: 'NIS 2: early warning within 24 h, notification within 72 h, final report one month after the notification. GDPR: notification within 72 h, reasons for the delay beyond. Each submission is made on the authority\'s portal; S-Aloha keeps its date and the content sent.',
  linkHint: 'Problem (root cause of the final report), corrective changes, NIS 2 assessment…',
}
