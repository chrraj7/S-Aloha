import React, { useEffect, useMemo, useRef, useState } from 'react'
import { Link, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { api, clearSession, getUser } from '../../api'
import { useFeatures } from '../features'
import ThemeToggle from './ThemeToggle'
import NotificationBell from './NotificationBell'
import ErrorBoundary from './ErrorBoundary'
import CommandPalette from './CommandPalette'
import useManagesPerimeter from '../useManagesPerimeter'
import useNavCounters from '../useNavCounters'
import { activeIn, creationsFor, homeSpace, navTree } from '../navigation'
import { togglePin, useNavMemory } from '../navMemory'
import { confirmLeave } from '../unsavedGuard'
import { SOURCE_URL, LICENSE_LABEL } from '../about'
import { setPageTitle, useOrganisation } from '../organisation'
import useFocusTrap from '../useFocusTrap'
import { OrganisationLogo, PanelBrand } from './OrganisationBrand'
import {
  IconClock, IconClose, IconCode, IconCollapse, IconConsole, IconLogout, IconMenu, IconPin, IconPlus,
  IconPreferences, IconSearch, NAV_ICONS, SPACE_ICONS,
} from './icons'

// Navigation en espaces (ADR-0027, règles NAV-01 à NAV-09 de docs/reference/frontend.md) :
// un rail d'espaces toujours visible et un panneau qui montre l'arbre de l'espace choisi.

const ROLE_LABEL = { Admin: 'Administrateur', Manager: 'Gestionnaire', User: 'Utilisateur' }
const SUBTITLE = 'Gestion des services IT'
const RAIL_KEY = 's-aloha-nav-rail'

/** Panneau replié (rail seul), mémorisé dans ce navigateur (confort, pas une donnée). */
function useRailOnly() {
  const [rail, setRail] = useState(() => {
    try { return localStorage.getItem(RAIL_KEY) === '1' } catch { return false }
  })
  const set = (next) => setRail(() => {
    try { localStorage.setItem(RAIL_KEY, next ? '1' : '0') } catch { /* stockage indisponible : l'état reste en mémoire */ }
    return next
  })
  return [rail, set]
}

/**
 * Position d'un menu volant à droite du rail, à la hauteur de l'élément ; dans le bas de
 * l'écran, il s'ouvre vers le haut.
 */
const beside = (el) => {
  const r = el.getBoundingClientRect()
  const left = el.closest('.space-rail')?.getBoundingClientRect().right ?? r.right
  return r.top > window.innerHeight * 0.6
    ? { left, bottom: window.innerHeight - r.bottom }
    : { left, top: r.top }
}

/** Ferme un menu ouvert par Échap ou par un clic ailleurs. */
function useDismiss(open, ref, close) {
  useEffect(() => {
    if (!open) return undefined
    const outside = (e) => { if (!ref.current?.contains(e.target)) close() }
    const escape = (e) => { if (e.key === 'Escape') close() }
    document.addEventListener('mousedown', outside)
    document.addEventListener('keydown', escape)
    return () => { document.removeEventListener('mousedown', outside); document.removeEventListener('keydown', escape) }
  }, [open])
}

const iconOf = (key) => NAV_ICONS[key] ?? IconConsole

function SectionLabel({ children, tone }) {
  return <p className={'nav-section' + (tone ? ' ' + tone : '')}><span className="dot" /><span className="nav-section-label">{children}</span></p>
}

/** NAV-04 : compteur d'une file de travail ; rien à zéro. */
function Count({ n }) {
  if (!(n > 0)) return null
  return <span className="nav-count">{n > 99 ? '99+' : n}<span className="sr-only"> à traiter</span></span>
}

/** Pastille d'une entrée qu'une fonctionnalité assistée activée alimente. */
function Assisted({ feature, features }) {
  if (!feature || !features.has(feature)) return null
  return <span className="nav-pill" title="Fonctionnalité assistée activée">Assisté</span>
}

/**
 * Une entrée du panneau et ses sous-entrées, toujours visibles (NAV-02). Une sous-entrée
 * au libellé court (« Registre ») garde son libellé complet comme nom accessible.
 */
function Entry({ entry, active, counters, features, onNavigate }) {
  const Icon = iconOf(entry.icon)
  if (entry.soon) {
    return (
      <div className="nav-link soon" aria-disabled="true" title={entry.label + ' — processus en préparation'}>
        <span className="nav-icon"><Icon size={18} /></span><span className="nav-label">{entry.label}</span>
        <span className="soon-badge">Bientôt</span>
      </div>
    )
  }
  const open = active?.entry === entry
  const pages = entry.pages ?? []
  return (
    <>
      <Link to={entry.href} onClick={onNavigate} title={entry.description}
        aria-current={open && !active.page ? 'page' : undefined} className={'nav-link' + (open ? ' active' : '')}>
        <span className="nav-icon"><Icon size={18} /></span>
        <span className="nav-label">{entry.label}</span>
        <Assisted feature={entry.assisted} features={features} />
        <Count n={counters[entry.counter]} />
      </Link>
      {pages.length > 0 && (
        <ul className="nav-chips">
          {pages.map((p) => {
            const on = open && active.page === p
            return (
              <li key={p.href}>
                <Link to={p.href} onClick={onNavigate} aria-label={p.short ? p.label : undefined} aria-current={on ? 'page' : undefined}
                  className={'nav-chip' + (on ? ' active' : '')}>
                  {p.short ?? p.label}<Count n={counters[p.counter]} />
                </Link>
              </li>
            )
          })}
        </ul>
      )}
    </>
  )
}

/** NAV-06 : épinglés et récents de l'espace Pilotage. */
function Memory({ location, currentLabel, onNavigate }) {
  const { pinned, recent } = useNavMemory()
  const record = recent.find((r) => r.href === location.pathname)
  const target = record ?? (currentLabel ? { href: location.pathname + location.search, label: currentLabel } : null)
  const here = target && pinned.some((p) => p.href === target.href)
  const row = (e, Icon, unpin) => (
    <div className="nav-memo-row" key={e.href}>
      <Link to={e.href} onClick={onNavigate} title={e.reference ? `${e.reference} — ${e.label}` : e.label}
        className={'nav-memo' + (e.href === location.pathname + location.search ? ' active' : '')}>
        <Icon size={14} />{e.reference && <span className="ref">{e.reference}</span>}<span className="nav-memo-label">{e.label}</span>
      </Link>
      {unpin && <button type="button" className="nav-unpin" onClick={() => togglePin(e)} aria-label={'Retirer « ' + e.label + ' » des épinglés'}
        title="Retirer des épinglés"><IconClose size={12} /></button>}
    </div>
  )
  return (
    <>
      <SectionLabel>Épinglés</SectionLabel>
      {pinned.length === 0 && <p className="nav-empty">Épinglez une page ou une fiche pour la retrouver ici.</p>}
      {pinned.map((e) => row(e, IconPin, true))}
      {target && (
        <button type="button" className="nav-pin" aria-pressed={here} onClick={() => togglePin(target)}>
          <IconPin size={14} />{here ? 'Retirer la page ouverte des épinglés' : 'Épingler la page ouverte'}
        </button>
      )}
      <SectionLabel>Récents</SectionLabel>
      {recent.length === 0 && <p className="nav-empty">Les dernières fiches ouvertes s’afficheront ici.</p>}
      {recent.map((e) => row(e, IconClock, false))}
    </>
  )
}

/** Contenu d'un espace : ses blocs, sous-titres d'Administration compris. */
function SpaceContent({ space, location, counters, features, currentLabel, onNavigate }) {
  const active = activeIn(space, location)
  return (
    <>
      {space.blocks.map((b) => {
        let group = null
        return (
          <div key={b.id} className="nav-block">
            {b.label && <SectionLabel tone={b.tone}>{b.label}</SectionLabel>}
            {b.entries.map((e) => {
              const head = e.group && e.group !== group ? <p className="nav-subhead">{e.group}</p> : null
              group = e.group ?? group
              return <React.Fragment key={e.href}>{head}<Entry entry={e} active={active} counters={counters} features={features} onNavigate={onNavigate} /></React.Fragment>
            })}
          </div>
        )
      })}
      {space.id === 'pilotage' && <Memory location={location} currentLabel={currentLabel} onNavigate={onNavigate} />}
    </>
  )
}

/** Rail seul : au survol ou au focus d'un espace, ses entrées dans un menu volant (position fixe, jamais rogné). */
function Flyout({ space, location, onNavigate, children }) {
  const [place, setPlace] = useState(null)
  const show = (e) => setPlace(beside(e.currentTarget))
  // relatedTarget n'est pas toujours un nœud (sortie de la fenêtre : window, ou null).
  const hide = (e) => { if (!(e.relatedTarget instanceof Node && e.currentTarget.contains(e.relatedTarget))) setPlace(null) }
  const active = activeIn(space, location)
  return (
    <div className="rail-item" onMouseEnter={show} onMouseLeave={hide} onFocus={show} onBlur={hide}>
      {children}
      {place && (
        <div className="rail-flyout" style={place}>
          <div className="rail-flyout-panel">
            <p className="rail-flyout-title">{space.label}</p>
            {space.description && <p className="rail-flyout-desc">{space.description}</p>}
            {space.blocks.flatMap((b) => b.entries).filter((e) => !e.soon).map((e) => (
              <Link key={e.href} to={e.href} onClick={onNavigate} aria-current={active?.entry === e ? 'page' : undefined}
                className={'nav-sublink' + (active?.entry === e ? ' active' : '')}>{e.label}</Link>
            ))}
          </div>
        </div>
      )}
    </div>
  )
}

/** « + Nouveau » (NAV-05) : les créations permises, vers le formulaire du registre. */
function NewMenu({ creations, features }) {
  const [place, setPlace] = useState(null)
  const ref = useRef(null)
  useDismiss(!!place, ref, () => setPlace(null))
  if (creations.length === 0) return null
  return (
    <div className="rail-pop" ref={ref}>
      <button type="button" className="rail-btn" aria-expanded={!!place} aria-controls="new-menu" aria-label="Nouveau" title="Nouveau…"
        onClick={(e) => setPlace(place ? null : beside(e.currentTarget))}><IconPlus size={20} /></button>
      {place && (
        <div id="new-menu" className="popover" style={place}>
          <p className="popover-title">Nouveau</p>
          {creations.map((c) => {
            const Icon = iconOf(c.icon)
            return (
              <Link key={c.href} to={c.href} className="menu-item" onClick={() => setPlace(null)}>
                <Icon size={16} /><span>{c.label}</span><Assisted feature={c.assisted} features={features} />
              </Link>
            )
          })}
        </div>
      )}
    </div>
  )
}

/** NAV-08 : menu du compte — préférences, thème, déconnexion, code source. */
function AccountMenu({ user, role, onLogout }) {
  const [place, setPlace] = useState(null)
  const ref = useRef(null)
  useDismiss(!!place, ref, () => setPlace(null))
  const name = user?.displayName ?? ''
  const roleLabel = ROLE_LABEL[role] ?? role ?? ''
  return (
    <div className="rail-pop" ref={ref}>
      <button type="button" className="rail-avatar" aria-expanded={!!place} aria-controls="account-menu"
        aria-label={`Votre compte : ${name}, ${roleLabel}`} title={`${name} · ${roleLabel}`}
        onClick={(e) => setPlace(place ? null : beside(e.currentTarget))}>{(name || '?').charAt(0).toUpperCase()}</button>
      {place && (
        <div id="account-menu" className="popover" style={place}>
          <p className="popover-title">{name}</p>
          <p className="popover-sub">{roleLabel}</p>
          <Link to="/preferences" className="menu-item" onClick={() => setPlace(null)}><IconPreferences size={16} /><span>Mes préférences</span></Link>
          <ThemeToggle labelled />
          <button type="button" className="menu-item" onClick={onLogout}><IconLogout size={16} /><span>Se déconnecter</span></button>
          <a className="menu-item" href={SOURCE_URL} target="_blank" rel="noreferrer"><IconCode size={16} /><span>Code source · {LICENSE_LABEL}</span></a>
        </div>
      )}
    </div>
  )
}

function SourceLink() {
  return (
    <a className="source-link" href={SOURCE_URL} target="_blank" rel="noreferrer" title={'Code source · ' + LICENSE_LABEL}>
      <IconCode /><span>Code source · {LICENSE_LABEL}</span>
    </a>
  )
}

export default function Layout() {
  const user = getUser()
  const nav = useNavigate()
  const location = useLocation()
  const role = user?.role
  // ORG-02 à ORG-05 : co-marquage ; sans réglage, l'en-tête de S-Aloha.
  const org = useOrganisation()
  // OPT-04 : les entrées d'une fonctionnalité optionnelle n'apparaissent qu'activée.
  const features = useFeatures()
  // ADR-0014 D4, PER-13 : files de travail, Paramétrage et créations réservées suivent le rôle de
  // gestionnaire d'un périmètre, comme l'API qui les sert (#439) ; l'Administration reste à l'Admin.
  const manages = useManagesPerimeter()
  const managerRole = role === 'Admin' ? role : (manages ? 'Manager' : 'User')
  const tree = useMemo(() => navTree(managerRole, features), [managerRole, features])
  const creations = useMemo(() => creationsFor(managerRole, features), [managerRole, features])
  const counters = useNavCounters(managerRole !== 'User', location.pathname)

  const [railOnly, setRailOnly] = useRailOnly()
  const [drawer, setDrawer] = useState(false)
  const [palette, setPalette] = useState(false)
  const opener = useRef(null)
  // L'onglet du navigateur porte le titre de la page ouverte (son `h1`), qui arrive parfois après un chargement.
  const inner = useRef(null)
  useEffect(() => {
    const el = inner.current
    if (!el) return undefined
    // `data-title` : le nom de la page quand son titre est une salutation (console).
    const name = () => { const h = el.querySelector('h1'); setPageTitle(h?.dataset.title ?? h?.textContent ?? '') }
    name()
    const observer = new MutationObserver(name)
    observer.observe(el, { childList: true, subtree: true, characterData: true })
    return () => { observer.disconnect(); setPageTitle('') }
  }, [])
  const drawerBox = useRef(null)
  useFocusTrap(drawerBox)
  // NAV-02 : l'espace affiché est celui de la page ouverte, ou celui choisi dans le rail
  // tant qu'il contient la page ouverte.
  const [chosen, setChosen] = useState(null)
  const home = homeSpace(tree, location)
  useEffect(() => {
    setChosen((c) => (c && activeIn(tree.find((s) => s.id === c), location) ? c : null))
  }, [location.pathname, location.search, location.hash])
  const shown = tree.find((s) => s.id === chosen) ?? tree.find((s) => s.id === home) ?? tree[0]
  const homeActive = activeIn(tree.find((s) => s.id === home), location)
  const currentLabel = homeActive ? (homeActive.page?.label ?? homeActive.entry.label) : null

  const openPalette = () => { opener.current = document.activeElement; setDrawer(false); setPalette(true) }
  const closePalette = () => { setPalette(false); opener.current?.focus?.() }
  // NAV-03 : Ctrl K (⌘ K) ouvre la palette depuis n'importe quelle page.
  useEffect(() => {
    const key = (e) => {
      if ((e.ctrlKey || e.metaKey) && !e.altKey && (e.key === 'k' || e.key === 'K')) { e.preventDefault(); openPalette() }
    }
    document.addEventListener('keydown', key)
    return () => document.removeEventListener('keydown', key)
  }, [])

  // S5 : l'API efface le cookie de session ; l'utilisateur affiché est oublié.
  const logout = () => confirmLeave() && api.logout().catch(() => {}).finally(() => { clearSession(); nav('/login') })

  // Un espace du rail : un clic affiche son panneau ; sur l'espace déjà affiché, il replie le panneau.
  const pick = (id) => {
    if (railOnly) { setChosen(id); setRailOnly(false) }
    else if (shown?.id === id) setRailOnly(true)
    else setChosen(id)
  }
  const spaceButton = (s) => {
    const Icon = SPACE_ICONS[s.id] ?? IconConsole
    const button = (
      <button key={s.id} type="button" onClick={() => pick(s.id)}
        className={'rail-btn' + (home === s.id ? ' current' : '') + (s.id === 'assistance' ? ' assist' : '')}
        aria-pressed={!railOnly && shown?.id === s.id} aria-current={home === s.id ? 'true' : undefined}
        aria-label={s.label} title={railOnly ? undefined : s.label}>
        <Icon size={20} />
      </button>
    )
    return railOnly ? <Flyout key={s.id} space={s} location={location}>{button}</Flyout> : button
  }

  return (
    <div className={'shell' + (railOnly ? ' rail' : '')}>
      <aside className="sidebar" aria-label="Navigation principale">
        <div className="sidebar-inner">
          <div className="sidebar-glow" aria-hidden />
          <div className="space-rail">
            {/* ORG-05 : le logo de l'organisation à la place de l'emblème, s'il est réglé. */}
            <Link to="/" className="rail-brand" aria-label={(org.name || 'S-Aloha') + ', ma console'}
              title={org.name ? org.name + ' · S-Aloha' : 'S-Aloha · ' + SUBTITLE}><OrganisationLogo org={org} background="sombre" size={30} /></Link>
            <button type="button" className="rail-btn" onClick={openPalette} aria-label="Aller à (Ctrl K)" title="Aller à… (Ctrl K)">
              <IconSearch size={20} />
            </button>
            <NewMenu creations={creations} features={features} />
            <span className="rail-sep" aria-hidden />
            {tree.filter((s) => !s.bottom).map(spaceButton)}
            <span className="rail-push" />
            {tree.filter((s) => s.bottom).map(spaceButton)}
            <NotificationBell placement="side" />
            <AccountMenu user={user} role={role} onLogout={logout} />
          </div>
          {!railOnly && shown && (
            <div className="space-panel" id="nav-panel">
              <PanelBrand org={org} subtitle={SUBTITLE} />
              <div className="panel-head">
                <p className={'panel-title' + (shown.tone ? ' ' + shown.tone : '')}>{shown.label}</p>
                <button type="button" className="panel-fold" onClick={() => setRailOnly(true)} aria-label="Replier le panneau" title="Replier le panneau">
                  <IconCollapse />
                </button>
              </div>
              <nav className="nav" aria-label={shown.label}>
                <SpaceContent space={shown} location={location} counters={counters} features={features} currentLabel={currentLabel} />
              </nav>
              <div className="panel-foot"><SourceLink /></div>
            </div>
          )}
        </div>
      </aside>

      {drawer && (
        <div className="drawer" role="dialog" aria-modal="true" aria-label="Navigation" ref={drawerBox}>
          <div className="drawer-backdrop" onClick={() => setDrawer(false)} />
          <div className="drawer-panel">
            <div className="drawer-inner">
              <button className="drawer-close" onClick={() => setDrawer(false)} aria-label="Fermer la navigation"><IconClose /></button>
              <div className="brand drawer-brand">
                <div className="brand-mark"><OrganisationLogo org={org} background="sombre" /></div>
                <div className="brand-text"><p className="brand-name">{org.name || 'S-Aloha'}</p><p className="brand-sub">{org.name ? 'S-Aloha' : SUBTITLE}</p></div>
              </div>
              {/* NAV-09 : les espaces en rangée de boutons, le panneau dessous. */}
              <div className="drawer-spaces" role="group" aria-label="Espaces">
                {tree.map((s) => {
                  const Icon = SPACE_ICONS[s.id] ?? IconConsole
                  return (
                    <button key={s.id} type="button" aria-pressed={shown?.id === s.id} onClick={() => setChosen(s.id)}
                      className={'drawer-space' + (home === s.id ? ' current' : '') + (s.id === 'assistance' ? ' assist' : '')}>
                      <Icon size={18} /><span>{s.label}</span>
                    </button>
                  )
                })}
              </div>
              <nav className="nav" aria-label={shown?.label}>
                {shown && <SpaceContent space={shown} location={location} counters={counters} features={features} currentLabel={currentLabel}
                  onNavigate={() => setDrawer(false)} />}
              </nav>
              <div className="drawer-foot">
                <p className="drawer-me"><b>{user?.displayName}</b> · {ROLE_LABEL[role] ?? role}</p>
                <ThemeToggle labelled />
                <button type="button" className="menu-item" onClick={logout}><IconLogout size={16} /><span>Se déconnecter</span></button>
                <SourceLink />
              </div>
            </div>
          </div>
        </div>
      )}

      {palette && <CommandPalette tree={tree} creations={creations} features={features} onClose={closePalette} />}

      <div className="content">
        <header className="topbar">
          <button className="topbar-btn" onClick={() => setDrawer(true)} aria-label="Ouvrir la navigation"><IconMenu /></button>
          <div className="brand-mark small"><OrganisationLogo org={org} background="sombre" size={24} /></div>
          <span className="brand-name">{org.shortName || 'S-Aloha'}</span>
          <button className="topbar-btn push" onClick={openPalette} aria-label="Aller à" title="Aller à…"><IconSearch /></button>
          <NotificationBell placement="top" />
          <button className="topbar-btn" onClick={logout} aria-label="Se déconnecter" title="Se déconnecter"><IconLogout /></button>
        </header>
        <main className="main bg-canvas">
          {/* Une page qui échoue n'emporte pas la navigation ; changer de page réarme la garde. */}
          <div className="main-inner" ref={inner}><ErrorBoundary key={location.pathname}><Outlet /></ErrorBoundary></div>
        </main>
      </div>
    </div>
  )
}
