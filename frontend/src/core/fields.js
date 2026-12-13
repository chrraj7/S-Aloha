// Fields shared by all processes (the API's Record base).
export const titleField = (label = 'Title', placeholder) =>
  ({ key: 'title', label, required: true, full: true, placeholder })

export const descriptionField = (label = 'Description', placeholder, rows = 4) =>
  ({ key: 'description', label, type: 'textarea', placeholder, rows })

/** AD owner (assignee, owner, sponsor…): user or group. */
export const ownerField = (label) =>
  ({ key: 'ownerId', nameKey: 'ownerDisplayName', typeKey: 'ownerType', label, type: 'person' })

// ORG-11, ORG-13, ORG-14 (ADR-0029): all times are read in the organisation's time zone,
// for all users; a calendar date (due date, review date, public holiday), stored by
// the API at midnight UTC of its date, has no time zone: it is never converted.
// Finding 93: every displayed date goes through one of these functions, never through an inline toLocaleDateString.

/** Organisation time zone, read through `GET /api/organisation` on load; null: the workstation's. */
let zone = null

const knownZone = z => {
  try { new Intl.DateTimeFormat('en-GB', { timeZone: z }); return true } catch { return false }
}

/** Keeps the organisation's time zone (IANA name); a name unknown to the browser leaves the workstation's. */
export const setOrganisationTimeZone = z => { zone = typeof z === 'string' && z.trim() && knownZone(z.trim()) ? z.trim() : null }
/** The organisation's time zone, or the workstation's as long as it is not known. */
export const organisationTimeZone = () => zone ?? new Intl.DateTimeFormat().resolvedOptions().timeZone

const formats = new Map()
/** Cached format (a long list of dates creates only one), in the given time zone or the organisation's. */
const formatter = (options, timeZone = zone) => {
  const key = (timeZone ?? '') + JSON.stringify(options)
  let f = formats.get(key)
  if (!f) formats.set(key, f = new Intl.DateTimeFormat('en-GB', timeZone ? { ...options, timeZone } : options))
  return f
}

const PARTS = { year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', second: '2-digit', hourCycle: 'h23' }
/** Year, month, day, hour, minute and second of an instant in the organisation's time zone. */
const partsOf = d => {
  const o = {}
  for (const p of formatter(PARTS).formatToParts(d)) if (p.type !== 'literal') o[p.type] = Number(p.value)
  return o
}
const pad = n => String(n).padStart(2, '0')

/** Offset of the organisation's time zone from UTC at this instant, in minutes (+60 for Paris in winter). */
const offsetOf = d => {
  const p = partsOf(d)
  return Math.round((Date.UTC(p.year, p.month - 1, p.day, p.hour, p.minute, p.second) - Math.floor(d.getTime() / 1000) * 1000) / 60000)
}
/** « UTC+1 », « UTC−10 », « UTC+5:30 », « UTC ». */
const offsetLabel = m => (m === 0 ? 'UTC'
  : `UTC${m > 0 ? '+' : '−'}${Math.floor(Math.abs(m) / 60)}${Math.abs(m) % 60 ? ':' + pad(Math.abs(m) % 60) : ''}`)
/** ORG-13: when the workstation is not on the organisation's time, the offset follows the time ("09:12 UTC+1"). */
const suffix = d => {
  if (!zone) return ''
  const m = offsetOf(d)
  return m === -d.getTimezoneOffset() ? '' : ' ' + offsetLabel(m)
}

const instant = d => (d instanceof Date ? d : new Date(d))
/** Instant displayed in the organisation's time zone (date only: without offset). */
const at = options => d => (d ? formatter(options).format(instant(d)) : '—')

/** "07/12/2026": the date of an instant (creation, resolution…), organisation's day. */
export const dateFr = at({})
/** "07/12/2026 09:12", followed by the offset when the workstation is elsewhere (ORG-13). */
// en-GB separates the date and the time with a comma; the interface keeps "dd/mm/yyyy hh:mm", like the API.
const dateTime = d => formatter({ dateStyle: 'short', timeStyle: 'short' }).format(instant(d)).replace(', ', ' ')
export const dateTimeFr = d => (d ? dateTime(d) + suffix(instant(d)) : '—')
/** "09:12", followed by the offset when the workstation is elsewhere (ORG-13). */
export const timeFr = d => (d ? formatter({ hour: '2-digit', minute: '2-digit' }).format(instant(d)) + suffix(instant(d)) : '—')
/** "07/12/2026 09:12", without offset: cell of a CSV export, whose header names the time zone (ORG-13). */
export const dateTimeCsv = d => (d ? dateTime(d) : '')
/** "05/12", for chart axes. */
export const dayMonthFr = at({ day: '2-digit', month: '2-digit' })
/** "5 Dec", for the short lists of the console. */
export const shortDateFr = at({ day: 'numeric', month: 'short' })
/** "5 December 2026". */
export const longDateFr = at({ day: 'numeric', month: 'long', year: 'numeric' })
/** "Friday 5 December". */
export const weekdayFr = at({ weekday: 'long', day: 'numeric', month: 'long' })
/** "December 2026" from a `YYYY-MM` month, in UTC. */
export const monthYearFr = p => (p ? new Date(p + '-01T00:00:00Z').toLocaleDateString('en-GB', { month: 'long', year: 'numeric', timeZone: 'UTC' }) : '—')

/** The calendar date `YYYY-MM-DD` of an API value ("2026-12-07T00:00:00Z") or of a field, otherwise null. */
const dayPart = s => (typeof s === 'string' && /^\d{4}-\d{2}-\d{2}/.test(s) ? s.slice(0, 10) : null)
/** ORG-11: a calendar date, read as entered, in UTC, never converted. */
const cal = options => d => {
  const day = dayPart(d)
  return day ? formatter(options, 'UTC').format(new Date(day + 'T00:00:00Z')) : '—'
}
/** "07/12/2026": calendar date (due date, review date, public holiday, validity dates). */
export const calendarFr = cal({})
/** "7 Dec": calendar date, for the short lists of the console. */
export const calendarShortFr = cal({ day: 'numeric', month: 'short' })
/** "07/12": calendar date, for chart axes. */
export const calendarDayMonthFr = cal({ day: '2-digit', month: '2-digit' })
/** "7 December 2026": calendar date. */
export const calendarLongFr = cal({ day: 'numeric', month: 'long', year: 'numeric' })
/** "07/12/2026" from a calendar date, '' without a date: cell of a CSV export. */
export const calendarCsv = d => (dayPart(d) ? calendarFr(d) : '')
/**
 * Due date of a request (REQ-22): an instant, computed from the template's target time, or a day entered in the
 * form, which the API stores at midnight UTC like a calendar date (ORG-11).
 */
export const dueDateFr = d => (dayPart(d) && /T00:00:00(\.0+)?Z?$/.test(d) ? calendarFr(d) : dateFr(d))

/** ORG-12: the calendar date of an instant, organisation's day, `YYYY-MM-DD`. */
export const dayOf = d => {
  const p = partsOf(instant(d))
  return `${p.year}-${pad(p.month)}-${pad(p.day)}`
}
/** ORG-12: today's date for the organisation, `YYYY-MM-DD`, comparable to a calendar date. */
export const todayIso = () => dayOf(new Date())
/** A calendar date shifted by `n` days. */
export const shiftDay = (day, n) => {
  const [y, m, d] = day.slice(0, 10).split('-').map(Number)
  return new Date(Date.UTC(y, m - 1, d + n)).toISOString().slice(0, 10)
}
/** Day of the week of a calendar date: 0 Sunday … 6 Saturday. */
export const weekdayOf = day => new Date(day.slice(0, 10) + 'T00:00:00Z').getUTCDay()

/** ORG-14: an instant → value of a "date and time" field (`YYYY-MM-DDTHH:mm`), organisation's time. */
export const toZonedInput = iso => {
  if (!iso) return ''
  const p = partsOf(instant(iso))
  return `${p.year}-${pad(p.month)}-${pad(p.day)}T${pad(p.hour)}:${pad(p.minute)}`
}
/**
 * ORG-14: value of a "date and time" field read in the organisation's time, whatever the workstation → ISO
 * instant (UTC). An hour skipped by the switch to summer time gives the next one that exists, like the API.
 */
export const fromZonedInput = v => {
  const m = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})/.exec(v ?? '')
  if (!m) return null
  const wall = Date.UTC(+m[1], m[2] - 1, +m[3], +m[4], +m[5])
  let t = wall - offsetOf(new Date(wall)) * 60000
  t = wall - offsetOf(new Date(t)) * 60000
  return new Date(t).toISOString()
}
/** Instant at which a day of the organisation's calendar starts. */
export const startOfDay = day => new Date(fromZonedInput(day.slice(0, 10) + 'T00:00'))

/** ORG-14: "time in Paris", "time in Antananarivo", stated next to a "date and time" field. */
export const zoneLabel = () => {
  const z = organisationTimeZone()
  if (!z || z === 'UTC' || z.startsWith('Etc/')) return 'UTC time'
  const city = z.split('/').pop().replace(/_/g, ' ')
  return 'time in ' + city
}

/**
 * Number in the English style: comma for thousands, decimal point ("250,000", "99.8", "29.0"). `digits` sets the
 * number of decimals; without it, those of the number, three at most. A value that is not a number comes back as it is.
 */
export const numberFr = (v, digits) => {
  const n = typeof v === 'number' ? v : Number(String(v).replace(',', '.'))
  if (v === null || v === undefined || v === '' || Number.isNaN(n)) return v ?? ''
  return n.toLocaleString('en-GB', digits === undefined ? { maximumFractionDigits: 3 } : { minimumFractionDigits: digits, maximumFractionDigits: digits })
}
