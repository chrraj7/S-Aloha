// Export de l'onglet actif (REP-08) : CSV à séparateur « ; » et BOM UTF-8,
// ouvert tel quel par Excel en français (accents et décimales conservés).

import { calendarCsv, dateFr, dateTimeCsv, dueDateFr, organisationTimeZone } from '../../fields'

// Un texte qui commence par = + - @, tabulation ou retour chariot serait évalué
// comme une formule par le tableur (OWASP « CSV Injection ») : l'apostrophe le
// garde en texte. Un nombre, même formaté (« -3.5 », « -1,234.5 »), reste un nombre.
const formula = /^[=+\-@\t\r]/
const number = /^[+-]?\d{1,3}(,?\d{3})*(\.\d+)?\s?%?$/

const cell = (v) => {
  if (v == null) return ''
  let s = typeof v === 'number' ? v.toLocaleString('en-GB', { useGrouping: false }) : String(v)
  if (formula.test(s) && !number.test(s)) s = `'${s}`
  // Retour chariot seul compris : le tableur y voit une fin de ligne (comme l'export d'audit).
  return /[";\r\n]/.test(s) ? `"${s.replace(/"/g, '""')}"` : s
}

/** Sections [{ title, header, rows }] → texte CSV, une ligne vide entre deux sections. */
export function toCsv(sections) {
  return sections.map(({ title, header, rows }) =>
    [[title], header, ...rows].map(r => r.map(cell).join(';')).join('\r\n')).join('\r\n\r\n')
}

export function downloadCsv(name, sections) {
  const blob = new Blob(['﻿' + toCsv(sections)], { type: 'text/csv;charset=utf-8' })
  const a = document.createElement('a')
  a.href = URL.createObjectURL(blob)
  a.download = name
  a.click()
  URL.revokeObjectURL(a.href)
}

export const fmt = (v, digits = 1) => v == null ? null : v.toLocaleString('en-GB', { maximumFractionDigits: digits })
/** Date d'un instant (création, validation, jour d'une série), jour de l'organisation (ORG-13). */
export const date = (iso) => iso ? dateFr(iso) : ''
/** Date et heure d'un instant, heure de l'organisation ; l'en-tête de la colonne nomme le fuseau (`zoned`, ORG-13). */
export const dateTime = dateTimeCsv
/** Date du calendrier (échéance, date de revue, fin de support), jamais convertie (ORG-11). */
export const day = calendarCsv
/** Échéance d'une demande : un instant ou un jour saisi (REQ-22). */
export const dueDate = (iso) => iso ? dueDateFr(iso) : ''
/** ORG-13 : en-tête d'une colonne d'heures, qui nomme le fuseau (« Début planifié (Europe/Paris) »). */
export const zoned = (header) => `${header} (${organisationTimeZone()})`
