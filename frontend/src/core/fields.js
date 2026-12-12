// Champs communs à tous les processus (socle Record de l'API).
export const titleField = (label = 'Title', placeholder) =>
  ({ key: 'title', label, required: true, full: true, placeholder })

export const descriptionField = (label = 'Description', placeholder, rows = 4) =>
  ({ key: 'description', label, type: 'textarea', placeholder, rows })

/** Responsable AD (assigné, propriétaire, porteur…) : utilisateur ou groupe. */
export const ownerField = (label) =>
  ({ key: 'ownerId', nameKey: 'ownerDisplayName', typeKey: 'ownerType', label, type: 'person' })

// ORG-11, ORG-13, ORG-14 (ADR-0029) : toutes les heures se lisent dans le fuseau de l'organisation,
// pour tous les utilisateurs ; une date du calendrier (échéance, date de revue, jour férié), rangée par
// l'API à minuit UTC de sa date, n'a pas de fuseau : elle n'est jamais convertie.
// Constat 93 : toute date affichée passe par l'une de ces fonctions, jamais par toLocaleDateString en ligne.

/** Fuseau de l'organisation, lu par `GET /api/organisation` au chargement ; null : celui du poste. */
let zone = null

const knownZone = z => {
  try { new Intl.DateTimeFormat('en-GB', { timeZone: z }); return true } catch { return false }
}

/** Retient le fuseau de l'organisation (nom IANA) ; un nom inconnu du navigateur laisse celui du poste. */
export const setOrganisationTimeZone = z => { zone = typeof z === 'string' && z.trim() && knownZone(z.trim()) ? z.trim() : null }
/** Le fuseau de l'organisation, ou celui du poste tant qu'il n'est pas connu. */
export const organisationTimeZone = () => zone ?? new Intl.DateTimeFormat().resolvedOptions().timeZone

const formats = new Map()
/** Format mis en cache (une longue liste de dates n'en crée qu'un), dans le fuseau donné ou celui de l'organisation. */
const formatter = (options, timeZone = zone) => {
  const key = (timeZone ?? '') + JSON.stringify(options)
  let f = formats.get(key)
  if (!f) formats.set(key, f = new Intl.DateTimeFormat('en-GB', timeZone ? { ...options, timeZone } : options))
  return f
}

const PARTS = { year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', second: '2-digit', hourCycle: 'h23' }
/** Année, mois, jour, heure, minute et seconde d'un instant dans le fuseau de l'organisation. */
const partsOf = d => {
  const o = {}
  for (const p of formatter(PARTS).formatToParts(d)) if (p.type !== 'literal') o[p.type] = Number(p.value)
  return o
}
const pad = n => String(n).padStart(2, '0')

/** Décalage du fuseau de l'organisation sur UTC à cet instant, en minutes (+60 pour Paris en hiver). */
const offsetOf = d => {
  const p = partsOf(d)
  return Math.round((Date.UTC(p.year, p.month - 1, p.day, p.hour, p.minute, p.second) - Math.floor(d.getTime() / 1000) * 1000) / 60000)
}
/** « UTC+1 », « UTC−10 », « UTC+5:30 », « UTC ». */
const offsetLabel = m => (m === 0 ? 'UTC'
  : `UTC${m > 0 ? '+' : '−'}${Math.floor(Math.abs(m) / 60)}${Math.abs(m) % 60 ? ':' + pad(Math.abs(m) % 60) : ''}`)
/** ORG-13 : quand le poste n'est pas à l'heure de l'organisation, le décalage suit l'heure (« 09:12 UTC+1 »). */
const suffix = d => {
  if (!zone) return ''
  const m = offsetOf(d)
  return m === -d.getTimezoneOffset() ? '' : ' ' + offsetLabel(m)
}

const instant = d => (d instanceof Date ? d : new Date(d))
/** Instant affiché dans le fuseau de l'organisation (date seule : sans décalage). */
const at = options => d => (d ? formatter(options).format(instant(d)) : '—')

/** « 07/12/2026 » : la date d'un instant (création, résolution…), jour de l'organisation. */
export const dateFr = at({})
/** « 07/12/2026 09:12 », suivi du décalage quand le poste est ailleurs (ORG-13). */
// en-GB sépare la date et l'heure par une virgule ; l'interface garde « jj/mm/aaaa hh:mm », comme l'API.
const dateTime = d => formatter({ dateStyle: 'short', timeStyle: 'short' }).format(instant(d)).replace(', ', ' ')
export const dateTimeFr = d => (d ? dateTime(d) + suffix(instant(d)) : '—')
/** « 09:12 », suivi du décalage quand le poste est ailleurs (ORG-13). */
export const timeFr = d => (d ? formatter({ hour: '2-digit', minute: '2-digit' }).format(instant(d)) + suffix(instant(d)) : '—')
/** « 07/12/2026 09:12 », sans décalage : cellule d'un export CSV, dont l'en-tête nomme le fuseau (ORG-13). */
export const dateTimeCsv = d => (d ? dateTime(d) : '')
/** « 05/12 », pour les axes des graphiques. */
export const dayMonthFr = at({ day: '2-digit', month: '2-digit' })
/** « 5 déc. », pour les listes courtes de la console. */
export const shortDateFr = at({ day: 'numeric', month: 'short' })
/** « 5 décembre 2026 ». */
export const longDateFr = at({ day: 'numeric', month: 'long', year: 'numeric' })
/** « vendredi 5 décembre ». */
export const weekdayFr = at({ weekday: 'long', day: 'numeric', month: 'long' })
/** « décembre 2026 » d'un mois `AAAA-MM`, en UTC. */
export const monthYearFr = p => (p ? new Date(p + '-01T00:00:00Z').toLocaleDateString('en-GB', { month: 'long', year: 'numeric', timeZone: 'UTC' }) : '—')

/** La date du calendrier `AAAA-MM-JJ` d'une valeur de l'API (« 2026-12-07T00:00:00Z ») ou d'un champ, sinon null. */
const dayPart = s => (typeof s === 'string' && /^\d{4}-\d{2}-\d{2}/.test(s) ? s.slice(0, 10) : null)
/** ORG-11 : une date du calendrier, lue telle que saisie, en UTC, jamais convertie. */
const cal = options => d => {
  const day = dayPart(d)
  return day ? formatter(options, 'UTC').format(new Date(day + 'T00:00:00Z')) : '—'
}
/** « 07/12/2026 » : date du calendrier (échéance, date de revue, jour férié, dates de validité). */
export const calendarFr = cal({})
/** « 7 déc. » : date du calendrier, pour les listes courtes de la console. */
export const calendarShortFr = cal({ day: 'numeric', month: 'short' })
/** « 07/12 » : date du calendrier, pour les axes des graphiques. */
export const calendarDayMonthFr = cal({ day: '2-digit', month: '2-digit' })
/** « 7 décembre 2026 » : date du calendrier. */
export const calendarLongFr = cal({ day: 'numeric', month: 'long', year: 'numeric' })
/** « 07/12/2026 » d'une date du calendrier, '' sans date : cellule d'un export CSV. */
export const calendarCsv = d => (dayPart(d) ? calendarFr(d) : '')
/**
 * Échéance d'une demande (REQ-22) : un instant, calculé par le délai cible du modèle, ou un jour saisi au
 * formulaire, que l'API range à minuit UTC comme une date du calendrier (ORG-11).
 */
export const dueDateFr = d => (dayPart(d) && /T00:00:00(\.0+)?Z?$/.test(d) ? calendarFr(d) : dateFr(d))

/** ORG-12 : la date du calendrier d'un instant, jour de l'organisation, `AAAA-MM-JJ`. */
export const dayOf = d => {
  const p = partsOf(instant(d))
  return `${p.year}-${pad(p.month)}-${pad(p.day)}`
}
/** ORG-12 : la date du jour de l'organisation, `AAAA-MM-JJ`, comparable à une date du calendrier. */
export const todayIso = () => dayOf(new Date())
/** Une date du calendrier décalée de `n` jours. */
export const shiftDay = (day, n) => {
  const [y, m, d] = day.slice(0, 10).split('-').map(Number)
  return new Date(Date.UTC(y, m - 1, d + n)).toISOString().slice(0, 10)
}
/** Jour de la semaine d'une date du calendrier : 0 dimanche … 6 samedi. */
export const weekdayOf = day => new Date(day.slice(0, 10) + 'T00:00:00Z').getUTCDay()

/** ORG-14 : un instant → valeur d'un champ « date et heure » (`AAAA-MM-JJTHH:mm`), heure de l'organisation. */
export const toZonedInput = iso => {
  if (!iso) return ''
  const p = partsOf(instant(iso))
  return `${p.year}-${pad(p.month)}-${pad(p.day)}T${pad(p.hour)}:${pad(p.minute)}`
}
/**
 * ORG-14 : valeur d'un champ « date et heure » lue à l'heure de l'organisation, quel que soit le poste → instant
 * ISO (UTC). Une heure sautée par le passage à l'heure d'été donne la suivante qui existe, comme l'API.
 */
export const fromZonedInput = v => {
  const m = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})/.exec(v ?? '')
  if (!m) return null
  const wall = Date.UTC(+m[1], m[2] - 1, +m[3], +m[4], +m[5])
  let t = wall - offsetOf(new Date(wall)) * 60000
  t = wall - offsetOf(new Date(t)) * 60000
  return new Date(t).toISOString()
}
/** Instant où commence un jour du calendrier de l'organisation. */
export const startOfDay = day => new Date(fromZonedInput(day.slice(0, 10) + 'T00:00'))

/** ORG-14 : « time in Paris », « time in Antananarivo », dit à côté d'un champ « date et heure ». */
export const zoneLabel = () => {
  const z = organisationTimeZone()
  if (!z || z === 'UTC' || z.startsWith('Etc/')) return 'UTC time'
  const city = z.split('/').pop().replace(/_/g, ' ')
  return 'time in ' + city
}

/**
 * Nombre à la française : espace des milliers, virgule décimale (« 250 000 », « 99,8 », « 29,0 »). `digits` fixe le
 * nombre de décimales ; sans lui, celles du nombre, trois au plus. Une valeur qui n'est pas un nombre revient telle quelle.
 */
export const numberFr = (v, digits) => {
  const n = typeof v === 'number' ? v : Number(String(v).replace(',', '.'))
  if (v === null || v === undefined || v === '' || Number.isNaN(n)) return v ?? ''
  return n.toLocaleString('en-GB', digits === undefined ? { maximumFractionDigits: 3 } : { minimumFractionDigits: digits, maximumFractionDigits: digits })
}
