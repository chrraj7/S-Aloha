import { useSyncExternalStore } from 'react'
import { api } from '../api'
import { setOrganisationTimeZone } from './fields'

/**
 * L'organisation qui emploie Tafarina (ADR-0029), lue sans connexion (`GET /api/organisation`, ORG-07) avant le
 * premier affichage, puis relue après un réglage de l'Admin : son identité (ORG-01 à ORG-07) et son fuseau
 * (ORG-13). Sans réglage, rien ne change à l'écran (ORG-02).
 */
const EMPTY = {
  timeZone: null, name: '', shortName: '', loginMessage: '',
  support: { email: '', phone: '', url: '' }, logos: { clair: null, sombre: null },
}

let current = EMPTY
const listeners = new Set()

const text = v => (typeof v === 'string' ? v : '')
const normalise = o => ({
  timeZone: text(o?.timeZone) || null,
  name: text(o?.name), shortName: text(o?.shortName) || text(o?.name), loginMessage: text(o?.loginMessage),
  support: { email: text(o?.support?.email), phone: text(o?.support?.phone), url: text(o?.support?.url) },
  logos: { clair: text(o?.logos?.clair) || null, sombre: text(o?.logos?.sombre) || null },
})

/** ORG-03 : « <nom court> · Tafarina » dans l'onglet ; sans nom, « Tafarina ». */
export const documentTitle = o => (o.shortName ? `${o.shortName} · Tafarina` : 'Tafarina')

// Titre de la page ouverte, placé devant : « INC-2026-0038 — VPN injoignable · Papeete · Tafarina ».
let page = ''
const write = () => { if (typeof document !== 'undefined') document.title = (page ? `${page} · ` : '') + documentTitle(current) }
/** Nomme la page ouverte dans l'onglet du navigateur (l'historique, les favoris, l'annonce d'un lecteur d'écran) ; vide : l'organisation seule. */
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
/** L'organisation, rendue de nouveau quand l'Admin la règle. */
export const useOrganisation = () => useSyncExternalStore(subscribe, getOrganisation)

/**
 * ORG-05 : adresse du logo pour un fond clair ou sombre ; le sombre, facultatif, se replie sur le clair. La
 * version (empreinte) dans l'adresse laisse le navigateur le garder en cache tant qu'il ne change pas.
 */
export function logoUrl(o, background = 'clair') {
  const theme = background === 'sombre' && o.logos.sombre ? 'sombre' : o.logos.clair ? 'clair' : o.logos.sombre ? 'sombre' : null
  return theme ? `/api/organisation/logo?theme=${theme}&v=${o.logos[theme]}` : null
}

/** ORG-06 : le contact du support, ses seuls éléments renseignés. */
export const supportOf = o => [o.support.email, o.support.phone, o.support.url].some(Boolean) ? o.support : null

/** ORG-07, ORG-13 : lecture avant le premier affichage ; sans réponse dans le délai, l'heure du poste et l'identité de Tafarina. */
export function loadOrganisation({ timeout = 3000 } = {}) {
  const late = new Promise(resolve => setTimeout(resolve, timeout))
  const read = Promise.resolve().then(() => api.organisation.get()).then(o => o && setOrganisation(o)).catch(() => {})
  return Promise.race([read, late])
}
