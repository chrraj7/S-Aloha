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

const TONE = { On: 't-done', Off: 't-wait', Unavailable: 't-bad' }
// The API says "Off"; the screen says "Switched off", the word of the other settings (model, category).
const STATE_LABEL = { Off: 'Switched off' }
const stateLabel = state => STATE_LABEL[state] ?? state
const StateBadge = ({ state }) => <span className={'badge ' + TONE[state]}>{stateLabel(state)}</span>

const WHAT = {
  'assisted-ticket-triage': 'Suggests the category, the service, the group and the impact of an incident while typing, and flags open incidents that seem related.',
  'assisted-cmdb': 'Proposes renaming, normalising, reclassifying, merging and linking CIs; each proposal is decided by a manager.',
  'mcp-server': 'Opens S-Aloha read-only to users\' assistants, with each person\'s permissions.',
}

/** Prerequisite set on this page: the language model (OPT-03, OPT-20). */
const LANGUAGE_MODEL = 'language-model'

function FeatureCard({ f, onSwitched, open }) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [warnings, setWarnings] = useState([])
  const on = f.state === 'On'
  const c = f.containerState
  // Finding 80: the shared dialog, plus the browser's confirmation.
  const toggle = () => confirmAction({
    title: `${on ? 'Switch off' : 'Switch on'} “${f.name}”?`,
    body: on ? 'Its screens and routes disappear; what it produced is kept.' : undefined,
    confirmLabel: on ? 'Switch off' : 'Switch on',
  }).then(ok => {
    if (!ok) return
    setBusy(true); setError(''); setWarnings([])
    api.admin.switchFeature(f.key, !on)
      .then(r => { setWarnings(r.warnings ?? []); onSwitched(r.feature); refreshFeatures(true) })
      .catch(e => setError(e.message))
      .finally(() => setBusy(false))
  })
  return (
    <div className="card gap-below feature-card" id={f.key}>
      <h2 className="card-title">{f.name} <StateBadge state={f.state} /></h2>
      <p className="muted small">{WHAT[f.key]}</p>
      {error && <div className="error" role="alert">{error}</div>}
      {warnings.map(w => <div key={w} className="notice warn" role="status">{w}</div>)}
      {/* Design audit, A54: the operations detail (container, version, index) collapsed; open when the container
          does not offer the feature, since it is then the one to look at. */}
      <details className="feature-technical" open={!f.available}>
        <summary>Technical details</summary>
        <p className="small"><b>Container “{f.container}”</b>: {c.message}
          {c.reachable && c.tokenAccepted && <> Propose: {c.features.length ? c.features.join(', ') : 'no feature'}.</>}
          <span className="muted"> Checked on {dateTimeFr(c.checkedAt)}.</span>
          {/* Finding 82: the state of the containers can also be read in Health. */}
          {' '}<Link to="/admin/health">See the health</Link></p>
        {/* TRI-06: index of triage's open incidents, held in the container's memory. */}
        {f.key === 'assisted-ticket-triage' && c.status?.[f.key] && <p className="small"><b>Index of open incidents</b>: {c.status[f.key].indexBuilt
          ? `${c.status[f.key].openIncidents} incident(s), rebuilt on ${dateTimeFr(c.status[f.key].rebuiltAt)}`
          : 'not built yet (at the first save of an incident)'}.</p>}
      </details>
      {f.dependencies.length > 0 && (
        <ul className="small">
          {f.dependencies.map(d => (
            <li key={d.key}><b>{d.name}</b> ({d.required ? 'required' : 'optional'}): {d.ok ? 'ready. ' : ''}{d.message}
              {!d.ok && d.key === LANGUAGE_MODEL && <> <a href={'#' + LANGUAGE_MODEL}>Set up the language model</a></>}</li>
          ))}
        </ul>
      )}
      {f.updatedAt && <p className="muted small">{on ? 'On' : 'Switched off'} on {dateTimeFr(f.updatedAt)} by {f.updatedBy}.</p>}
      <button className={on ? 'btn ghost' : 'btn'} onClick={toggle} disabled={busy || (!on && !f.available)}>
        {busy ? 'Checking…' : on ? 'Switch off' : 'Switch on'}
      </button>
      {!on && !f.available && <p className="muted small">Unavailable as long as its container does not offer it (operations).</p>}
      {/* Finding 79: settings and measurement collapsed; open when the address targets the card (NAV-07). Feature enabled only (OPT-04). */}
      {on && <details className="feature-settings" open={open}>
        <summary>{f.key === 'mcp-server' ? 'Tokens of all accounts' : 'Settings and measurement'}</summary>
        {/* TRI-10, TRI-13: triage settings and measurement. */}
        {f.key === 'assisted-ticket-triage' && <TriageSettings />}
        {/* CMA-10, CMA-12: Assisted CMDB settings and measurement. */}
        {f.key === 'assisted-cmdb' && <AssistedCmdbSettings />}
        {f.key === 'assisted-drafting' && <AssistedDraftingSettings />}
        {/* MCP-03, MCP-09: active tokens of all accounts, revocable. */}
        {f.key === 'mcp-server' && <AccessTokens admin />}
      </details>}
    </div>
  )
}

/** Administration → Optional features (OPT-01 to OPT-03, OPT-07, ADR-0023). */
export default function OptionalFeatures() {
  const [list, setList] = useState(null)
  const [error, setError] = useState('')
  useEffect(() => { api.admin.features().then(setList).catch(e => setError(e.message)) }, [])
  // NAV-07: "Settings and measurement" in Assistance leads to the feature's card (`#key`).
  const { hash } = useLocation()
  useEffect(() => { if (list && hash) document.getElementById(decodeURIComponent(hash.slice(1)))?.scrollIntoView?.({ block: 'start' }) }, [list, hash])
  if (!list) return error ? <Notice tone="error">{error}</Notice> : <Loading label="Checking the containers…" lines={5} />
  const replace = v => setList(l => l.map(x => (x.key === v.key ? v : x)))
  const target = decodeURIComponent(hash.slice(1))
  const missing = f => f.dependencies.filter(d => d.required && !d.ok)
  return (
    <>
      <h1 className="page-title">Optional features</h1>
      <p className="page-sub">They run outside the API, in a separate container: a failure of one of them never reaches the rest. They propose; a person decides, and the audit log keeps the origin of every change.</p>
      {/* Finding 79: the three states at the top, each leading to its card. The table carries its own frame: no card around it. */}
      <div className="feature-summary"><DataTable caption="State of the optional features" rows={list} rowKey={f => f.key} columns={[
        { h: 'Feature', v: f => <a href={'#' + f.key}>{f.name}</a> },
        { h: 'State', cell: 'status', v: f => <StateBadge state={f.state} /> },
        { h: 'To do', className: 'small', cell: 'wide', v: f => f.state === 'On' ? 'Nothing'
          : !f.available ? `Container “${f.container}”: ${f.containerState.message}`
            : missing(f).length ? <>Prerequisites: {missing(f).map(d => d.key === LANGUAGE_MODEL
              ? <a key={d.key} href={'#' + LANGUAGE_MODEL}>{d.name.toLowerCase()} to set</a> : <span key={d.key}>{d.name}</span>)}</>
              : 'Ready to switch on' },
      ]} /></div>
      {/* Finding 78: the prerequisite before the cards. OPT-20 to OPT-27: set and tried before enabling the Assisted CMDB, which depends on it (OPT-03). */}
      <section id={LANGUAGE_MODEL} className="feature-prerequisite" aria-label="Prerequisites">
        <LanguageModelSettings />
      </section>
      {list.map(f => <FeatureCard key={f.key} f={f} onSwitched={replace} open={target === f.key} />)}
    </>
  )
}
