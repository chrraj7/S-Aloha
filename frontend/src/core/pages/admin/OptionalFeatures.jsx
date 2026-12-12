import React, { useEffect, useState } from 'react'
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
import DataTable from '../../components/DataTable'
import Loading from '../../components/Loading'

const TONE = { Activée: 't-done', Coupée: 't-wait', Indisponible: 't-bad' }
// L'API dit « Coupée » ; l'écran dit « Désactivée », le mot des autres réglages (modèle, catégorie).
const STATE_LABEL = { Coupée: 'Désactivée' }
const stateLabel = state => STATE_LABEL[state] ?? state
const StateBadge = ({ state }) => <span className={'badge ' + TONE[state]}>{stateLabel(state)}</span>

const WHAT = {
  'assisted-ticket-triage': 'Suggère la catégorie, le service, le groupe et l’impact d’un incident à la saisie, et signale les incidents ouverts qui semblent liés.',
  'assisted-cmdb': 'Propose de renommer, normaliser, reclasser, fusionner et relier des CI ; chaque proposition est décidée par un gestionnaire.',
  'mcp-server': 'Ouvre S-Aloha en lecture aux assistants des utilisateurs, avec les droits de chacun.',
}

/** Prérequis réglé sur cette page : le modèle de langage (OPT-03, OPT-20). */
const LANGUAGE_MODEL = 'language-model'

function FeatureCard({ f, onSwitched, open }) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [warnings, setWarnings] = useState([])
  const on = f.state === 'Activée'
  const c = f.containerState
  // Constat 80 : la boîte commune, plus la confirmation du navigateur.
  const toggle = () => confirmAction({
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
  return (
    <div className="card" id={f.key} style={{ marginBottom: 16, scrollMarginTop: 16 }}>
      <h2 className="card-title">{f.name} <StateBadge state={f.state} /></h2>
      <p className="muted small">{WHAT[f.key]}</p>
      {error && <div className="error" role="alert">{error}</div>}
      {warnings.map(w => <div key={w} className="notice warn" role="status">{w}</div>)}
      {/* Audit de design, A54 : le détail d'exploitation (conteneur, version, index) replié ; ouvert quand le conteneur
          ne propose pas la fonctionnalité, puisque c'est alors lui qu'il faut regarder. */}
      <details className="feature-technical" open={!f.available}>
        <summary>Détail technique</summary>
        <p className="small"><b>Conteneur « {f.container} »</b> : {c.message}
          {c.reachable && c.tokenAccepted && <> Propose : {c.features.length ? c.features.join(', ') : 'aucune fonctionnalité'}.</>}
          <span className="muted"> Contrôlé le {dateTimeFr(c.checkedAt)}.</span>
          {/* Constat 82 : l'état des conteneurs se lit aussi dans Santé. */}
          {' '}<Link to="/admin/health">Voir la santé</Link></p>
        {/* TRI-06 : index des incidents ouverts du tri, tenu dans la mémoire du conteneur. */}
        {f.key === 'assisted-ticket-triage' && c.status?.[f.key] && <p className="small"><b>Index des incidents ouverts</b> : {c.status[f.key].indexBuilt
          ? `${c.status[f.key].openIncidents} incident(s), reconstruit le ${dateTimeFr(c.status[f.key].rebuiltAt)}`
          : 'pas encore construit (au premier enregistrement d’un incident)'}.</p>}
      </details>
      {f.dependencies.length > 0 && (
        <ul className="small">
          {f.dependencies.map(d => (
            <li key={d.key}><b>{d.name}</b> ({d.required ? 'obligatoire' : 'facultatif'}) : {d.ok ? 'prêt. ' : ''}{d.message}
              {!d.ok && d.key === LANGUAGE_MODEL && <> <a href={'#' + LANGUAGE_MODEL}>Régler le modèle de langage</a></>}</li>
          ))}
        </ul>
      )}
      {f.updatedAt && <p className="muted small">{on ? 'Activée' : 'Désactivée'} le {dateTimeFr(f.updatedAt)} par {f.updatedBy}.</p>}
      <button className={on ? 'btn ghost' : 'btn'} onClick={toggle} disabled={busy || (!on && !f.available)}>
        {busy ? 'Vérification…' : on ? 'Désactiver' : 'Activer'}
      </button>
      {!on && !f.available && <p className="muted small">Indisponible tant que son conteneur ne la propose pas (exploitation).</p>}
      {/* Constat 79 : réglages et mesure repliés ; ouverts quand l'adresse vise la carte (NAV-07). La fonctionnalité activée seulement (OPT-04). */}
      {on && <details className="feature-settings" open={open}>
        <summary>{f.key === 'mcp-server' ? 'Jetons de tous les comptes' : 'Réglages et mesure'}</summary>
        {/* TRI-10, TRI-13 : réglages et mesure du tri. */}
        {f.key === 'assisted-ticket-triage' && <TriageSettings />}
        {/* CMA-10, CMA-12 : réglages et mesure de la CMDB assistée. */}
        {f.key === 'assisted-cmdb' && <AssistedCmdbSettings />}
        {f.key === 'assisted-drafting' && <AssistedDraftingSettings />}
        {/* MCP-03, MCP-09 : jetons actifs de tous les comptes, révocables. */}
        {f.key === 'mcp-server' && <AccessTokens admin />}
      </details>}
    </div>
  )
}

/** Administration → Fonctionnalités optionnelles (OPT-01 à OPT-03, OPT-07, ADR-0023). */
export default function OptionalFeatures() {
  const [list, setList] = useState(null)
  const [error, setError] = useState('')
  useEffect(() => { api.admin.features().then(setList).catch(e => setError(e.message)) }, [])
  // NAV-07 : « Réglages et mesure » de l'Assistance mène à la carte de la fonctionnalité (`#clé`).
  const { hash } = useLocation()
  useEffect(() => { if (list && hash) document.getElementById(decodeURIComponent(hash.slice(1)))?.scrollIntoView?.({ block: 'start' }) }, [list, hash])
  if (!list) return error ? <Notice tone="error">{error}</Notice> : <Loading label="Vérification des conteneurs…" lines={5} />
  const replace = v => setList(l => l.map(x => (x.key === v.key ? v : x)))
  const target = decodeURIComponent(hash.slice(1))
  const missing = f => f.dependencies.filter(d => d.required && !d.ok)
  return (
    <>
      <h1 className="page-title">Fonctionnalités optionnelles</h1>
      <p className="page-sub">Elles tournent hors de l’API, dans un conteneur à part : une panne de l’une d’elles n’atteint jamais le reste.
        Elles proposent ; une personne décide, et le journal d’audit garde l’origine de chaque modification.</p>
      {/* Constat 79 : les trois états en tête, chacun menant à sa carte. Le tableau porte son cadre : pas de carte autour. */}
      <div className="feature-summary"><DataTable caption="État des fonctionnalités optionnelles" rows={list} rowKey={f => f.key} columns={[
        { h: 'Fonctionnalité', v: f => <a href={'#' + f.key}>{f.name}</a> },
        { h: 'État', cell: 'status', v: f => <StateBadge state={f.state} /> },
        { h: 'À faire', className: 'small', cell: 'wide', v: f => f.state === 'Activée' ? 'Rien'
          : !f.available ? `Conteneur « ${f.container} » : ${f.containerState.message}`
            : missing(f).length ? <>Prérequis : {missing(f).map(d => d.key === LANGUAGE_MODEL
              ? <a key={d.key} href={'#' + LANGUAGE_MODEL}>{d.name.toLowerCase()} à régler</a> : <span key={d.key}>{d.name}</span>)}</>
              : 'Prête à activer' },
      ]} /></div>
      {/* Constat 78 : le prérequis avant les cartes. OPT-20 à OPT-27 : réglé et essayé avant d’activer la CMDB assistée, qui en dépend (OPT-03). */}
      <section id={LANGUAGE_MODEL} className="feature-prerequisite" aria-label="Prérequis">
        <LanguageModelSettings />
      </section>
      {list.map(f => <FeatureCard key={f.key} f={f} onSwitched={replace} open={target === f.key} />)}
    </>
  )
}
