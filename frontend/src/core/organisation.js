import { useSyncExternalStore } from 'react'
import { api } from '../api'
import { setOrganisationTimeZone } from './fields'

/**
 * The organisation that uses S-Aloha (ADR-0029), read without sign-in (`GET /api/organisation`, ORG-07) before the
 * first display, then read again after a setting by the Admin: its identity (ORG-01 to ORG-07) and its time zone
 * (ORG-13). Without settings, nothing changes on screen (ORG-02).
 */
const EMPTY = {
  timeZone: null, name: '', shortName: '', loginMessage: '',
  support: { email: '', phone: '', url: '' }, logos: { light: null, dark: null },
}

let current = EMPTY
const listeners = new Set()

const text = v => (typeof v === 'string' ? v : '')
const normalise = o => ({
  timeZone: text(o?.timeZone) || null,
  name: text(o?.name), shortName: text(o?.shortName) || text(o?.name), loginMessage: text(o?.loginMessage),
  support: { email: text(o?.support?.email), phone: text(o?.support?.phone), url: text(o?.support?.url) },
  logos: { light: text(o?.logos?.light) || null, dark: text(o?.logos?.dark) || null },
})

/** ORG-03: "<short name> · S-Aloha" in the tab; without a name, "S-Aloha". */
export const documentTitle = o => (o.shortName ? `${o.shortName} · S-Aloha` : 'S-Aloha')

// Title of the open page, placed in front: "INC-2026-0038 — VPN unreachable · Papeete · S-Aloha".
let page = ''
const write = () => { if (typeof document !== 'undefined') document.title = (page ? `${page} · ` : '') + documentTitle(current) }
/** Names the open page in the browser tab (history, bookmarks, screen reader announcement); empty: the organisation alone. */
export function setPageTitle(title) {
  page = typeof title === 'string' ? title.replace(/\s+/g, ' ').trim().slice(0, 120) : ''
  write()
}

export const getOrganisation = () => current
export function setOrganisation(o) {
  current = normalise(o)
  setOrganisationTimeZone(current.timeZone)
  write()
  listeners.forEach(l => l())
}
const subscribe = l => { listeners.add(l); return () => listeners.delete(l) }
/** The organisation, rendered again when the Admin sets it. */
export const useOrganisation = () => useSyncExternalStore(subscribe, getOrganisation)

/**
 * ORG-05: logo address for a light or dark background; the dark one, optional, falls back on the light one. The
 * version (fingerprint) in the address lets the browser keep it in cache as long as it does not change.
 */
export function logoUrl(o, background = 'light') {
  const theme = background === 'dark' && o.logos.dark ? 'dark' : o.logos.light ? 'light' : o.logos.dark ? 'dark' : null
  return theme ? `/api/organisation/logo?theme=${theme}&v=${o.logos[theme]}` : null
}

/** ORG-06: the support contact, only its filled-in items. */
export const supportOf = o => [o.support.email, o.support.phone, o.support.url].some(Boolean) ? o.support : null

/** ORG-07, ORG-13: read before the first display; without an answer in time, the workstation's time and the S-Aloha identity. */
export function loadOrganisation({ timeout = 3000 } = {}) {
  const late = new Promise(resolve => setTimeout(resolve, timeout))
  const read = Promise.resolve().then(() => api.organisation.get()).then(o => o && setOrganisation(o)).catch(() => {})
  return Promise.race([read, late])
}
