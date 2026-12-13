// Navigation tree (ADR-0027): what the rail, the panel, the mobile
// drawer and the "Go to" palette show, computed once from the
// registry (modules/registry.js) for a role and enabled features.
import { ASSISTANCE, CREATIONS, MODULES, PILOTAGE, SECTIONS, SPACES, groupOf, visibleFor } from '../modules/registry'


/** Does the open page fall under this URL prefix? "/" covers only the console. */
export const within = (pathname, prefix) =>
  prefix === '/' ? pathname === '/' : pathname === prefix || pathname.startsWith(prefix + '/')

const pure = (href) => !/[?#]/.test(href)

/**
 * Spaces visible for this role and these features (NAV-01), in the order of the rail.
 * Each space carries its blocks (optional title, tone) and each block its entries:
 * { href, label, description, icon, routes?, pages?, counter?, assisted?, group?, end?, soon? }.
 * `role`: manager role on a perimeter (ADR-0014 D4) — "Admin", "Manager" or "User".
 * A space without a visible entry does not appear: without an assisted feature enabled,
 * no Assistance.
 */
export function navTree(role, features) {
  const see = (e) => visibleFor(e, role, features)
  const modules = (group) => MODULES.filter((m) => groupOf(m) === group && see(m)).map((m) => ({
    href: m.href, label: m.label, description: m.description, icon: m.id, routes: m.routes, assisted: m.assisted,
    soon: m.status !== 'active', pages: (m.pages ?? []).filter(see),
  }))
  const blocks = {
    pilotage: [{ id: 'pilotage', entries: PILOTAGE.filter(see) }],
    practices: [{ id: 'practices', entries: modules('practices') }],
    projects: [{ id: 'projects', entries: modules('projects') }],
    compliance: [{ id: 'compliance', entries: modules('compliance') }],
    assistance: ASSISTANCE.filter(see).map((s) => ({ id: s.id, label: s.label, tone: 'assist', entries: s.entries.filter(see) })),
    settings: SECTIONS.filter(see).map((s) => ({
      id: s.id, label: s.label, tone: s.tone ?? (s.id === 'settings' ? 'settings' : undefined), entries: s.entries.filter(see),
    })),
  }
  return SPACES
    .map((s) => ({ ...s, blocks: blocks[s.id].filter((b) => b.entries.length > 0) }))
    .filter((s) => s.blocks.length > 0)
}

/** All the addresses of a space: entries and sub-entries. */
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
 * Active entry and sub-entry of a space for the open address (NAV-02): only one.
 * The full address first ("Known errors" is the filtered register; an anchor
 * designates a card on a page), then the path alone, then the longest prefix
 * (record /problems/12 under the register; asset record /configuration/staging/3 under
 * "Staging area", not under the CI register). An address with a filter or an anchor
 * only counts for itself: "Report an incident" is not active on an incident record.
 * Returns `{ entry, page }` or `null`.
 */
export function activeIn(space, { pathname, search = '', hash = '' }) {
  if (!space) return null
  const all = targets(space)
  const hit = all.find((t) => t.href === pathname + search + hash)
    ?? all.find((t) => t.href === pathname + search && !t.href.includes('#'))
    ?? all.find((t) => t.href === pathname)
  if (hit) return { entry: hit.entry, page: hit.page ?? null }
  // Longest prefix: plain paths and declared prefixes (`routes`) of the modules.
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

/** "Home" space of the open page: never Assistance (NAV-07). */
export function homeSpace(tree, location) {
  const home = tree.find((s) => s.id !== 'assistance' && activeIn(s, location))
  if (home) return home.id
  // Restricted or disabled page (direct link): it is still filed in its place.
  if (['/preferences', '/settings', '/admin'].some((p) => within(location.pathname, p)) && tree.some((s) => s.id === 'settings')) return 'settings'
  return 'pilotage'
}

/** Allowed creations (NAV-05), same conditions as the register's button. */
export const creationsFor = (role, features) => CREATIONS.filter((c) => visibleFor(c, role, features))

/**
 * Entries of the "Go to" palette (NAV-03): each page once, with its path
 * in the navigation ("Practices › Problems"). Assistance only duplicates
 * pages filed elsewhere: it comes last, without duplicates.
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

/** Lower case without accents: "categorie" finds "Catégorie". */
export const fold = (s) => (s ?? '').normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase()

/** Record reference: prefix, year, number ("INC-2026-0007", "ci-2026-0011"). */
export const REFERENCE = /^[a-z]{2,3}-\d{4}-\d{3,6}$/i
