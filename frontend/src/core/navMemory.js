import { useEffect, useState } from 'react'
import { onSessionEnd } from './sessionEnd'

// Épinglés et récents de l'espace Pilotage (NAV-06), gardés dans ce navigateur
// (localStorage), par compte : un confort, pas une donnée. Ils ne suivent pas
// l'utilisateur d'un poste à l'autre, et tout échec du stockage (navigation privée)
// les laisse en mémoire pour la session. Sur un poste partagé, le compte suivant ne
// lit rien de ceux d'un autre : le compte entre dans la clé, et la mémoire du module
// se relit quand il change.
const BASE = { pinned: 'tafarina-nav-pinned', recent: 'tafarina-nav-recent' }
const LIMITS = { pinned: 8, recent: 5 }

// Le compte connecté, lu là où api.js le garde (sessionStorage) : ce module est monté par
// des composants dont les tests simulent api.js.
function account() {
  try {
    const name = JSON.parse(sessionStorage.getItem('user') || 'null')?.username
    return typeof name === 'string' && name ? name.toLowerCase() : null
  } catch {
    return null
  }
}
const keyOf = (kind, who) => `${BASE[kind]}:${who}`

// Seules des adresses internes : une valeur du stockage n'est jamais une URL externe.
const valid = (e) => e && typeof e.href === 'string' && e.href.startsWith('/') && !e.href.startsWith('//')
  && typeof e.label === 'string' && (e.reference == null || typeof e.reference === 'string')
const clean = (e) => ({ href: e.href, label: e.label.slice(0, 200), ...(e.reference ? { reference: e.reference.slice(0, 40) } : {}) })

function read(key) {
  if (key == null) return []
  try {
    const list = JSON.parse(localStorage.getItem(key) || '[]')
    return Array.isArray(list) ? list.filter(valid).map(clean) : []
  } catch {
    return []
  }
}

// Les listes d'avant la clé par compte, communes à tous les comptes du navigateur : effacées.
function forgetShared() {
  try { Object.values(BASE).forEach((key) => localStorage.removeItem(key)) } catch { /* stockage indisponible */ }
}

let state = null
const listeners = new Set()
function current() {
  const who = account()
  if (state?.account !== who) {
    forgetShared()
    // Sans compte connecté, rien ne se lit ni ne s'écrit.
    state = who ? { account: who, pinned: read(keyOf('pinned', who)), recent: read(keyOf('recent', who)) } : { account: null, pinned: [], recent: [] }
  }
  return state
}

function update(kind, list) {
  state = { ...current(), [kind]: list.slice(0, LIMITS[kind]) }
  if (state.account) {
    try { localStorage.setItem(keyOf(kind, state.account), JSON.stringify(state[kind])) } catch { /* stockage indisponible : la liste reste en mémoire */ }
  }
  listeners.forEach((l) => l(state))
}

/** Une fiche vient d'être ouverte : elle passe en tête des récents (`label` = son titre). */
export function noteVisit({ href, reference, title }) {
  const entry = { href, label: title ?? reference ?? href, reference }
  if (!valid(entry)) return
  update('recent', [clean(entry), ...current().recent.filter((e) => e.href !== href)])
}

export const isPinned = (href) => current().pinned.some((e) => e.href === href)

/** Épingle la page (`{ href, label, reference? }`), ou la retire si elle l'était. */
export function togglePin(entry) {
  if (!valid(entry)) return
  const list = current().pinned
  update('pinned', isPinned(entry.href) ? list.filter((e) => e.href !== entry.href) : [...list, clean(entry)])
}

/** Épinglés et récents, à jour au rendu. */
export function useNavMemory() {
  const [s, setS] = useState(current)
  useEffect(() => {
    listeners.add(setS)
    setS(current())
    return () => { listeners.delete(setS) }
  }, [])
  return s
}

/** Pour les tests : relit le stockage. */
export const resetNavMemory = () => { state = null }
// Déconnexion ou session expirée : la connexion suivante relit les listes de son compte.
onSessionEnd(resetNavMemory)
