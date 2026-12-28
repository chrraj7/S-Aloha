// Arbre de la navigation (ADR-0027) : ce que le rail, le panneau, le tiroir
// mobile et la palette « Aller à » montrent, calculé une fois depuis le
// registre (modules/registry.js) pour un rôle et des fonctionnalités activées.
import { ASSISTANCE, CREATIONS, MODULES, PILOTAGE, SECTIONS, SPACES, groupOf, visibleFor } from '../modules/registry'


/** La page ouverte relève-t-elle de ce préfixe d'URL ? « / » ne couvre que la console. */
export const within = (pathname, prefix) =>
  prefix === '/' ? pathname === '/' : pathname === prefix || pathname.startsWith(prefix + '/')

const pure = (href) => !/[?#]/.test(href)

/**
 * Espaces visibles pour ce rôle et ces fonctionnalités (NAV-01), dans l'ordre du rail.
 * Chaque espace porte ses blocs (titre facultatif, ton) et chaque bloc ses entrées :
 * { href, label, description, icon, routes?, pages?, counter?, assisted?, group?, end?, soon? }.
 * `role` : rôle de gestionnaire d'un périmètre (ADR-0014 D4) — « Admin », « Manager » ou « User ».
 * Un espace sans entrée visible n'apparaît pas : sans fonctionnalité assistée activée,
 * pas d'Assistance.
 */
export function navTree(role, features) {
  const see = (e) => visibleFor(e, role, features)
  const modules = (group) => MODULES.filter((m) => groupOf(m) === group && see(m)).map((m) => ({
    href: m.href, label: m.label, description: m.description, icon: m.id, routes: m.routes, assisted: m.assisted,
    soon: m.status !== 'active', pages: (m.pages ?? []).filter(see),
  }))
  // Espaces à plat : les pages des modules du groupe, sans le nom de la pratique au-dessus.
  const pages = (group) => MODULES.filter((m) => groupOf(m) === group && see(m) && m.status === 'active').flatMap((m) => (m.pages ?? []).filter(see).map((p) => ({
    href: p.href, label: p.label, description: p.description, icon: p.icon ?? m.id, counter: p.counter, assisted: p.assisted,
  })))
  const blocks = {
    pilotage: [{ id: 'pilotage', entries: PILOTAGE.filter(see) }],
    reconstruction: [{ id: 'reconstruction', entries: pages('reconstruction') }],
    cartography: [{ id: 'cartography', entries: pages('cartography') }],
    compliance: [{ id: 'compliance', entries: modules('compliance') }],
    practices: [{ id: 'practices', entries: modules('practices') }],
    projects: [{ id: 'projects', entries: modules('projects') }],
    assistance: ASSISTANCE.filter(see).map((s) => ({ id: s.id, label: s.label, tone: 'assist', entries: s.entries.filter(see) })),
    settings: SECTIONS.filter(see).map((s) => ({
      id: s.id, label: s.label, tone: s.tone ?? (s.id === 'settings' ? 'settings' : undefined), entries: s.entries.filter(see),
    })),
  }
  return SPACES
    .map((s) => ({ ...s, blocks: blocks[s.id].filter((b) => b.entries.length > 0) }))
    .filter((s) => s.blocks.length > 0)
}

/** Toutes les adresses d'un espace : entrées et sous-entrées. */
function targets(space) {
  const out = []
  for (const block of space.blocks) {
    for (const entry of block.entries) {
      if (entry.soon) continue
      for (const page of entry.pages ?? []) out.push({ entry, page, href: page.href })
      out.push({ entry, href: entry.href, routes: entry.routes, end: entry.end })
    }
  }
  return out
}

/**
 * Entrée et sous-entrée actives d'un espace pour l'adresse ouverte (NAV-02) : une seule.
 * L'adresse complète d'abord (« Erreurs connues » est le registre filtré ; une ancre
 * désigne une carte d'une page), puis le chemin seul, puis le préfixe le plus long
 * (fiche /problems/12 sous le registre ; fiche d'actif /configuration/staging/3 sous
 * « Sas de staging », pas sous le registre des CI). Une adresse à filtre ou à ancre ne
 * vaut que pour elle-même : « Déclarer un incident » n'est pas actif sur une fiche d'incident.
 * Retourne `{ entry, page }` ou `null`.
 */
export function activeIn(space, { pathname, search = '', hash = '' }) {
  if (!space) return null
  const all = targets(space)
  const hit = all.find((t) => t.href === pathname + search + hash)
    ?? all.find((t) => t.href === pathname + search && !t.href.includes('#'))
    ?? all.find((t) => t.href === pathname)
  if (hit) return { entry: hit.entry, page: hit.page ?? null }
  // Préfixe le plus long : chemins purs et préfixes déclarés (`routes`) des modules.
  let best = null
  for (const t of all) {
    const prefixes = t.page ? (pure(t.href) ? [t.href] : []) : t.end ? [] : (t.routes ?? (pure(t.href) ? [t.href] : []))
    for (const p of prefixes) {
      if (within(pathname, p) && (!best || p.length > best.length || (p.length === best.length && t.page && !best.page))) {
        best = { length: p.length, entry: t.entry, page: t.page ?? null }
      }
    }
  }
  return best && { entry: best.entry, page: best.page }
}

/** Espace « de rattachement » de la page ouverte : jamais Assistance (NAV-07). */
export function homeSpace(tree, location) {
  const home = tree.find((s) => s.id !== 'assistance' && activeIn(s, location))
  if (home) return home.id
  // Page réservée ou désactivée (lien direct) : on la range quand même à sa place.
  if (['/preferences', '/settings', '/admin'].some((p) => within(location.pathname, p)) && tree.some((s) => s.id === 'settings')) return 'settings'
  return 'pilotage'
}

/** Créations permises (NAV-05), mêmes conditions que le bouton du registre. */
export const creationsFor = (role, features) => CREATIONS.filter((c) => visibleFor(c, role, features))

/**
 * Entrées de la palette « Aller à » (NAV-03) : chaque page une fois, avec son chemin
 * dans la navigation (« Pratiques › Problèmes »). L'Assistance ne fait que doubler des
 * pages rangées ailleurs : elle vient en dernier, sans doublon.
 */
export function destinations(tree) {
  const seen = new Set()
  const out = []
  const add = (href, label, path, icon, extra = {}) => {
    if (seen.has(href)) return
    seen.add(href)
    out.push({ href, label, path, icon, ...extra })
  }
  const ordered = [...tree.filter((s) => s.id !== 'assistance'), ...tree.filter((s) => s.id === 'assistance')]
  for (const space of ordered) {
    for (const block of space.blocks) {
      const where = block.label ? `${space.label} › ${block.label}` : space.label
      for (const entry of block.entries) {
        if (entry.soon) continue
        if (entry.pages?.length) entry.pages.forEach((p) => add(p.href, p.label, `${where} › ${entry.label}`, entry.icon, { assisted: p.assisted }))
        else add(entry.href, entry.label, where, entry.icon, { assisted: entry.assisted })
      }
    }
  }
  return out
}

/** Minuscules sans accents : « reglages » trouve « Réglages ». */
export const fold = (s) => (s ?? '').normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase()

/** Référence d'enregistrement : préfixe, année, numéro (« INC-2026-0007 », « ci-2026-0011 »). */
export const REFERENCE = /^[a-z]{2,3}-\d{4}-\d{3,6}$/i
