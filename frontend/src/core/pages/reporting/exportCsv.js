// Export of the active tab (REP-08): CSV with a ";" separator and a UTF-8 BOM,
// opened as is by Excel (accents and decimals kept).

import { calendarCsv, dateFr, dateTimeCsv, dueDateFr, organisationTimeZone } from '../../fields'

// A text that starts with = + - @, tab or carriage return would be evaluated
// as a formula by the spreadsheet (OWASP "CSV Injection"): the apostrophe
// keeps it as text. A number, even formatted ("-3.5", "-1,234.5"), stays a number.
const formula = /^[=+\-@\t\r]/
const number = /^[+-]?\d{1,3}(,?\d{3})*(\.\d+)?\s?%?$/

const cell = (v) => {
  if (v == null) return ''
  let s = typeof v === 'number' ? v.toLocaleString('en-GB', { useGrouping: false }) : String(v)
  if (formula.test(s) && !number.test(s)) s = `'${s}`
  // A lone carriage return included: the spreadsheet sees a line end there (like the audit export).
  return /[";\r\n]/.test(s) ? `"${s.replace(/"/g, '""')}"` : s
}

/** Sections [{ title, header, rows }] → CSV text, an empty line between two sections. */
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
/** Date of an instant (creation, validation, day of a series), organisation's day (ORG-13). */
export const date = (iso) => iso ? dateFr(iso) : ''
/** Date and time of an instant, organisation time; the column header names the time zone (`zoned`, ORG-13). */
export const dateTime = dateTimeCsv
/** Calendar date (due date, review date, end of support), never converted (ORG-11). */
export const day = calendarCsv
/** Due date of a request: an instant or an entered day (REQ-22). */
export const dueDate = (iso) => iso ? dueDateFr(iso) : ''
/** ORG-13: header of a time column, which names the time zone ("Planned start (Europe/Paris)"). */
export const zoned = (header) => `${header} (${organisationTimeZone()})`
