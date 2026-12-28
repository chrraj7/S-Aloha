import React, { useEffect, useId, useRef, useState } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { api } from '../../../api'
import { dateTimeFr } from '../../fields'
import { refreshFeatures } from '../../features'
import TriageSettings from './TriageSettings'
import AssistedCmdbSettings from './AssistedCmdbSettings'
import AssistedDraftingSettings from './AssistedDraftingSettings'
import LanguageModelSettings from './LanguageModelSettings'
import AccessTokens from '../AccessTokens'
import Notice from '../../components/Notice'
import { confirmAction } from '../../components/ConfirmDialog'
import Loading from '../../components/Loading'
import Tabs, { useTabs } from '../../components/Tabs'

// Une fonctionnalité désactivée n'appelle aucune action : badge neutre. Le rouge reste à ce qui est indisponible.
const TONE = { Activée: 't-done', Coupée: 't-closed', Indisponible: 't-bad' }
// L'API dit « Coupée » ; l'écran dit « Désactivée », le mot des autres réglages (modèle, catégorie).
const STATE_LABEL = { Coupée: 'Désactivée' }
const stateLabel = state => STATE_LABEL[state] ?? state
const StateBadge = ({ state }) => <span className={'badge ' + TONE[state]}>{stateLabel(state)}</span>

const WHAT = {
  'assisted-ticket-triage': 'Suggère la catégorie, le service, le groupe et l’impact d’un incident à la saisie, et signale les incidents ouverts qui semblent liés.',
  'assisted-cmdb': 'Propose de renommer, normaliser, reclasser, fusionner et relier des CI, et aide à rapprocher les actifs du sas ; chaque proposition est décidée par un gestionnaire.',
  'mcp-server': 'Ouvre Tafarina en lecture seule aux assistants des utilisateurs, avec les droits et les périmètres de chacun.',
  'assisted-drafting': 'Prépare, à la demande, le brouillon d’un article de connaissance ou d’une revue d’incident majeur ; son demandeur le relit, le corrige et décide.',
}

/** Prérequis réglé sur cette page : le modèle de langage (OPT-03, OPT-20). */
const LANGUAGE_MODEL = 'language-model'
const missing = f => f.dependencies.filter(d => d.required && !d.ok)
const needsModel = f => missing(f).some(d => d.key === LANGUAGE_MODEL)
/** OPT-05 : activée, mais son conteneur ne la propose plus. */
const lost = f => f.state === 'Activée' && !f.available
const plural = (n, word) => `${n} ${word}${n > 1 ? 's' : ''}`

/** Ce qu'il reste à faire pour une fonctionnalité, en une ligne de la liste. */
const nextStep = f => !f.available ? `Conteneur « ${f.container} » : ${f.containerState.message}`
  : f.state === 'Activée' ? 'Rien à faire'
    : missing(f).length ? `Prérequis : ${missing(f).map(d => d.name.toLowerCase()).join(', ')} à régler`
      : 'Prête à activer'

/** L'état du modèle de langage, lu dans la dépendance que les fonctionnalités en ont (OPT-03) ; null si aucune n'en dépend. */
function modelState(list) {
  const dep = list.flatMap(f => f.dependencies).find(d => d.key === LANGUAGE_MODEL)
  if (!dep) return null
  const waiting = list.filter(needsModel).length
  if (dep.ok) return { tone: 't-done', label: 'Activé', next: 'Rien à faire' }
  return { tone: 't-closed', label: /désactivé/i.test(dep.message) ? 'Désactivé' : 'Non réglé',
    next: waiting > 1 ? `${waiting} fonctionnalités l’attendent` : waiting === 1 ? 'Une fonctionnalité l’attend' : 'Aucune fonctionnalité ne l’attend' }
}

/** Sans adresse visée, la page ouvre le premier élément qui demande une action ; à défaut, la première fonctionnalité. */
const firstToDo = list => list.some(needsModel) ? LANGUAGE_MODEL
  : (list.find(f => nextStep(f) !== 'Rien à faire') ?? list[0])?.key ?? LANGUAGE_MODEL

/** Une entrée de la liste : le nom, l'état, ce qu'il reste à faire. L'entrée ouverte est marquée (`aria-current`). */
function NavItem({ target, name, badge, next, current, onPick }) {
  return (
    <li><Link to={'#' + target} aria-current={current ? 'true' : undefined} onClick={onPick}>
      <span className="feature-nav-name">{name}</span>{badge}<span className="feature-next">{next}</span>
    </Link></li>
  )
}

/** Audit de design, A54 : le détail d'exploitation (conteneur, version, index du tri). Constat 82 : il renvoie à la Santé. */
function Technical({ f }) {
  const c = f.containerState
  const index = f.key === 'assisted-ticket-triage' ? c.status?.[f.key] : null
  return (
    <dl className="record-fields feature-technical">
      <div className="full"><dt>Conteneur « {f.container} »</dt><dd>{c.message}</dd></div>
      {c.reachable && c.tokenAccepted && <div className="full"><dt>Fonctionnalités proposées</dt><dd>{c.features.length ? c.features.join(', ') : 'aucune'}</dd></div>}
      {/* TRI-06 : index des incidents ouverts du tri, tenu dans la mémoire du conteneur. */}
      {index && <div className="full"><dt>Index des incidents ouverts</dt><dd>{index.indexBuilt
        ? `${plural(index.openIncidents, 'incident')}, reconstruit le ${dateTimeFr(index.rebuiltAt)}`
        : 'pas encore construit (au premier enregistrement d’un incident)'}</dd></div>}
      <div className="full"><dt>Dernier contrôle</dt><dd>{dateTimeFr(c.checkedAt)} · <Link to="/admin/health">Voir la santé</Link></dd></div>
    </dl>
  )
}

/** Vue d'ensemble : ce que fait la fonctionnalité, ses dépendances, son dernier changement. */
function Overview({ f }) {
  return (
    <>
      <p className="feature-what">{WHAT[f.key]}</p>
      {f.dependencies.length > 0 && (
        <ul className="feature-deps" aria-label="Dépendances">
          {f.dependencies.map(d => (
            <li key={d.key} className={d.ok ? 'ok' : d.required ? 'bad' : 'off'}><b>{d.name}</b> <span className="muted">({d.required ? 'obligatoire' : 'facultatif'})</span> : {d.message}
              {!d.ok && d.key === LANGUAGE_MODEL && <> <Link to={'#' + LANGUAGE_MODEL}>Régler le modèle de langage</Link></>}</li>
          ))}
        </ul>
      )}
      {f.updatedAt && <p className="muted small feature-changed">{f.state === 'Activée' ? 'Activée' : 'Désactivée'} le {dateTimeFr(f.updatedAt)} par {f.updatedBy}.</p>}
    </>
  )
}

/**
 * Le panneau d'une fonctionnalité : titre, état et action ; activée, quatre onglets (Vue d'ensemble, Réglages, Mesure,
 * Détail technique ; le serveur MCP : Jetons à la place de Réglages et Mesure). `aimed` : l'adresse vise la
 * fonctionnalité (NAV-07, « Réglages et mesure » de l'Assistance), le panneau s'ouvre sur ses réglages.
 */
function FeaturePanel({ f, onSwitched, aimed }) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [warnings, setWarnings] = useState([])
  const [tab, setTab] = useState(aimed ? 'settings' : 'overview')
  const ids = useTabs()
  const uid = useId()
  const on = f.state === 'Activée'
  const blocked = !on && !f.available
  const mcp = f.key === 'mcp-server'
  // Constat 80 : la boîte commune, plus la confirmation du navigateur.
  const toggle = () => !blocked && confirmAction({
    title: `${on ? 'Désactiver' : 'Activer'} « ${f.name} » ?`,
    body: on ? 'Ses écrans et ses routes disparaissent ; ce qu’elle a produit est gardé.' : undefined,
    confirmLabel: on ? 'Désactiver' : 'Activer',
  }).then(ok => {
    if (!ok) return
    setBusy(true); setError(''); setWarnings([])
    api.admin.switchFeature(f.key, !on)
      .then(r => { setWarnings(r.warnings ?? []); onSwitched(r.feature); refreshFeatures(true) })
      .catch(e => setError(e.message))
      .finally(() => setBusy(false))
  })
  const tabs = [{ id: 'overview', label: 'Vue d’ensemble' },
    ...(mcp ? [{ id: 'settings', label: 'Jetons' }] : [{ id: 'settings', label: 'Réglages' }, { id: 'measure', label: 'Mesure' }]),
    { id: 'technical', label: 'Détail technique' }]
  const panels = { settings: ids.panel('settings'), measure: ids.panel('measure') }
  return (
    <section className={'card feature-card feature-panel ' + TONE[f.state]} id={f.key} aria-labelledby={uid + '-title'}>
      <div className="card-head">
        <h2 className="card-title" id={uid + '-title'} tabIndex={-1}>{f.name} <StateBadge state={f.state} /></h2>
        {/* Indisponible : le bouton reste atteignable au clavier et dit pourquoi il n'agit pas (`aria-describedby`). */}
        <button className={on ? 'btn ghost' : 'btn'} onClick={toggle} disabled={busy} aria-disabled={blocked || undefined}
          aria-describedby={blocked ? uid + '-why' : undefined}>
          {busy ? 'Vérification…' : on ? 'Désactiver' : 'Activer'}
        </button>
      </div>
      {error && <Notice tone="error">{error}</Notice>}
      {warnings.map(w => <Notice key={w} tone="warn">{w}</Notice>)}
      {/* OPT-05 : le conteneur perdu se dit sur le panneau, pas seulement dans Santé. */}
      {lost(f) && <Notice tone="warn">Son conteneur ne la propose plus : elle reste activée, et ce qu’elle a déjà produit reste visible.</Notice>}
      {on ? <>
        <Tabs ids={ids} tabs={tabs} current={tab} onSelect={setTab} label={f.name} />
        <div {...ids.panel('overview')} hidden={tab !== 'overview'}><Overview f={f} /></div>
        {/* Constat 79, OPT-04 : réglages et mesure, la fonctionnalité activée seulement. TRI-10, TRI-13 ; CMA-10, CMA-12 ; RED-11, RED-13. */}
        {f.key === 'assisted-ticket-triage' && <TriageSettings panels={panels} show={tab} />}
        {f.key === 'assisted-cmdb' && <AssistedCmdbSettings panels={panels} show={tab} />}
        {f.key === 'assisted-drafting' && <AssistedDraftingSettings panels={panels} show={tab} />}
        {/* MCP-03, MCP-09 : jetons actifs de tous les comptes, révocables. */}
        {mcp && <div {...panels.settings} hidden={tab !== 'settings'}><AccessTokens admin /></div>}
        <div {...ids.panel('technical')} hidden={tab !== 'technical'}><Technical f={f} /></div>
      </> : <>
        <Overview f={f} />
        {blocked && <div className="notice warn" role="status" id={uid + '-why'}>Ne peut pas être activée tant que son conteneur ne la propose pas :
          c’est à l’exploitation de le démarrer ou de le configurer.</div>}
        {!blocked && <p className="muted small feature-changed">Réglages et mesure apparaissent ici une fois la fonctionnalité activée.</p>}
        <h3 className="feature-group">Détail technique</h3>
        <Technical f={f} />
      </>}
    </section>
  )
}

/**
 * Administration → Fonctionnalités optionnelles (OPT-01 à OPT-03, OPT-07, ADR-0023), en maître-détail : à gauche la
 * liste (le prérequis, puis les fonctionnalités, chacune avec son état et ce qu'il reste à faire), à droite le panneau
 * de l'élément ouvert. L'adresse porte l'élément ouvert (`#clé`, NAV-07 ; `#language-model`).
 */
export default function OptionalFeatures() {
  const [list, setList] = useState(null)
  const [error, setError] = useState('')
  const load = () => api.admin.features().then(setList).catch(e => setError(e.message))
  useEffect(() => { load() }, [])
  const { hash } = useLocation()
  const detail = useRef(null)
  // Un choix dans la liste ouvre la vue d'ensemble ; une adresse venue d'ailleurs (Assistance) ouvre les réglages.
  const picked = useRef(false)
  const loaded = list !== null
  useEffect(() => {
    picked.current = false
    if (!loaded || !hash) return
    // Le panneau ouvert reçoit le focus, et vient à l'écran s'il n'y est pas (liste au-dessus du panneau, écran étroit).
    const panel = detail.current
    if (!panel) return
    const top = panel.getBoundingClientRect().top
    if (top < 0 || top > window.innerHeight * 0.6) panel.scrollIntoView?.({ block: 'start' })
    panel.querySelector('h2')?.focus({ preventScroll: true })
  }, [loaded, hash])
  if (!list) return error ? <Notice tone="error">{error}</Notice> : <Loading label="Vérification des conteneurs…" lines={5} />
  const replace = v => setList(l => l.map(x => (x.key === v.key ? v : x)))
  const target = decodeURIComponent(hash.slice(1))
  const aimed = target === LANGUAGE_MODEL || list.some(f => f.key === target)
  const selected = aimed ? target : firstToDo(list)
  const model = modelState(list)
  const feature = list.find(f => f.key === selected)
  const pick = () => { picked.current = true }
  return (
    <>
      <h1 className="page-title">Fonctionnalités optionnelles</h1>
      <p className="page-sub">Elles tournent hors de l’API, dans un conteneur à part : une panne de l’une d’elles n’atteint jamais le reste.
        Elles proposent ; une personne décide, et le journal d’audit garde l’origine de chaque modification.</p>
      <div className="feature-page"><div className="feature-split">
        {/* Constats 78, 79 : les états en tête et le prérequis avant les fonctionnalités — ici, la liste. */}
        <nav className="card feature-nav" aria-label="Prérequis et fonctionnalités">
          <h2 className="feature-group">Prérequis</h2>
          <ul>
            <NavItem target={LANGUAGE_MODEL} name="Modèle de langage" current={selected === LANGUAGE_MODEL} onPick={pick}
              badge={model && <span className={'badge ' + model.tone}>{model.label}</span>} next={model?.next} />
          </ul>
          <h2 className="feature-group">Fonctionnalités</h2>
          <ul>
            {list.map(f => <NavItem key={f.key} target={f.key} name={f.name} current={selected === f.key} onPick={pick}
              badge={<StateBadge state={f.state} />} next={nextStep(f)} />)}
          </ul>
        </nav>
        <div className="feature-detail" ref={detail}>
          {/* OPT-20 à OPT-27 : réglé et essayé avant d’activer la CMDB ou la rédaction assistée, qui en dépendent (OPT-03).
              Un réglage enregistré relit les états. */}
          {feature
            ? <FeaturePanel key={feature.key} f={feature} onSwitched={replace} aimed={aimed && !picked.current} />
            : <section id={LANGUAGE_MODEL} className="feature-prerequisite" aria-label="Prérequis"><LanguageModelSettings onSaved={load} /></section>}
        </div>
      </div></div>
    </>
  )
}
