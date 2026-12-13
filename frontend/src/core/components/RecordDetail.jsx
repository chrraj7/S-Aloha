import React, { useEffect, useState } from 'react'
import { noteVisit } from '../navMemory'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { api } from '../../api'
import StatusBadge from './StatusBadge'
import LinkedItems from './LinkedItems'
import { dateFr } from '../fields'
import useTransitions from '../useTransitions'
import History, { labelsOf } from './History'
import Comments from './Comments'
import Attachments from './Attachments'
import usePerimeters, { perimeterName } from '../usePerimeters'
import Notice from './Notice'
import RecordActions, { nextSteps } from './RecordActions'
import RecordBlocks from './RecordBlocks'
import useManagerOn from '../useManagerOn'
import Tabs, { useTabs } from './Tabs'
import Loading from './Loading'

/** SOC-15: closing statuses of the practices (with those without an outgoing transition). */
/** Name of a tab in the address: "Attachments" → `attachments`. */
export const tabSlug = label => label.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '')

const CLOSED = ['Closed', 'Closed', 'Rejected', 'Rejected', 'Cancelled', 'Completed', 'Abandoned', 'Retired']

/**
 * Record page: header (reference, status, module badges),
 * then the shared tabs, in the order of docs/reference/frontend.md
 * § Target navigation: Information → practice-specific tab → Links.
 *
 * - `urgent(record, reload)`: what is pressing, rendered above the form of the
 *   Information tab (probable outage and triage suggestions, Assisted CMDB proposals,
 *   legal deadlines; F15 work, findings 40, 49, 57, 64);
 * - `children(record, reload)`: complement to the Information tab, below the form
 *   (action tied to the record, e.g. "Open a related problem");
 * - `tab = { label, render(record, reload) }`: the practice's own tab
 *   (relationships and impact of a CI, agreements of a service, conflicts of a change);
 *   a list `[{ label, render }, …]` when the practice has several (NIS 2
 *   assessment: Questionnaire, Summary), in the given order.
 * - `aside(record, reload)`: context column of the Information tab (triage suggestions,
 *   same outage, underlying cause, similar cases; F15, finding 50).
 *
 * Target record (F15, step 6): action header (steps as named buttons, "⋯ More"), what is
 * pressing below the header, information in reading mode by blocks with "Edit" per block
 * (`config.blocks`), context column. `config.defaultTab`: label (or list of labels,
 * by preference) of the own tab opened first
 * (Reading of an article, Questionnaire of an assessment, Board of a project; findings 41, 58,
 * 60, 70).
 */
export default function RecordDetail({ config, children, tab, urgent, aside }) {
  const { id } = useParams()
  const [r, setR] = useState(null)
  const [error, setError] = useState('')
  const [version, setVersion] = useState(0)
  // The open tab lives in the address (`?tab=history`, like reporting and resilience): a link leads to it, coming back from a linked record finds it again.
  const [params, setParams] = useSearchParams()
  const asked = params.get('tab')
  const tabIds = useTabs()
  const [notice, setNotice] = useState(null)
  const [dialog, setDialog] = useState(null)
  const [focus, setFocus] = useState(null)
  const graph = useTransitions(config.api.transitions)
  const isManager = useManagerOn(r?.perimeterId)
  const perimeters = usePerimeters()
  const load = () => config.api.get(id).then(x => { setR(x); setVersion(v => v + 1) }).catch(e => setError(e.message))
  // F15, finding 43: the shared tabs say what they contain; a missing count shows nothing.
  const [counts, setCounts] = useState({})
  useEffect(() => {
    if (!r || !config.linkType) return undefined
    let live = true
    const count = (fn, of) => Promise.resolve().then(fn).then(of).catch(() => undefined)
    Promise.all([
      count(() => api.links.list(config.linkType, r.id), d => d.length),
      count(() => api.comments.list(config.linkType, r.id), d => d.comments.length),
      count(() => api.attachments.list(config.linkType, r.id), d => (d.enabled ? d.items.length : undefined)),
    ]).then(([links, comments, attachments]) => { if (live) setCounts({ links, comments, attachments }) })
    return () => { live = false }
  }, [r?.id, version, asked])
  // Another record (link followed from the Links tab) opens on its default tab.
  useEffect(() => { setNotice(null); setDialog(null); load() }, [id])
  // NAV-06: the open record moves to the top of the Steering space's recent items.
  useEffect(() => { if (r) noteVisit({ href: `${config.basePath}/${r.id}`, reference: r.reference, title: r.title }) }, [r?.id])
  if (error) return <Notice tone="error">{error}</Notice>
  if (!r) return <Loading page />

  // A header mention is a text, or `{ text, tone }` when it is pressing (deadline passed: `bad`).
  const meta = [perimeters.length > 1 && `Perimeter: ${perimeterName(perimeters, r.perimeterId)}`,
    ...(config.meta?.(r) ?? [])].filter(Boolean).map(m => (typeof m === 'string' ? { text: m } : m))
  // `tab`: object, list, or function of the record (tabs of a project according to its components).
  const practice = tab ? [].concat(typeof tab === 'function' ? tab(r) : tab) : []
  const tabs = [['infos', 'Information'], ...practice.map((t, i) => ['practice-' + i, t.label]),
    config.linkType && ['links', 'Links'], config.linkType && ['comments', 'Comments'], config.linkType && ['attachments', 'Attachments'],
    config.linkType && ['history', 'History']].filter(Boolean)
  // A practice tab gives its count with the same badge as the shared tabs (`count`).
  const tabCounts = { ...counts, ...Object.fromEntries(practice.map((t, i) => ['practice-' + i, t.count])) }
  // The first of the preferred tabs that the record has (a project without a board opens on its backlog).
  const defaultTab = [].concat(config.defaultTab ?? []).map(l => practice.findIndex(t => t.label === l)).find(i => i >= 0)
  const first = defaultTab !== undefined ? 'practice-' + defaultTab : 'infos'
  const current = tabs.find(([, l]) => tabSlug(l) === asked)?.[0] ?? first
  // The default tab is not written into the address; the others replace the current history entry.
  const setCurrent = (key) => setParams(prev => {
    const next = new URLSearchParams(prev)
    if (key === first) next.delete('tab'); else next.set('tab', tabSlug(tabs.find(([k]) => k === key)[1]))
    return next
  }, { replace: true })
  // SOC-15: a finished record is edited by a manager; a User can only reopen it.
  const finished = !!graph && (CLOSED.includes(r.status) || (graph[r.status] ?? []).length === 0)
  const editable = !(config.managerOnly && !isManager) && !(finished && !isManager)
  const changed = (saved, text, failed) => { setNotice({ ok: !failed, text }); if (!failed) load() }
  // For the panels of the target record: open a step (timeline of a notification), go to a field
  // (missing section, finding 63).
  const allowed = nextSteps(config, graph, r, isManager)
  const ui = {
    can: s => allowed.includes(s),
    step: s => setDialog({ kind: 'step', target: s }),
    edit: key => { setCurrent('infos'); setFocus({ key, at: Date.now() }) },
  }
  const context = aside?.(r, load, ui)
  return (
    <>
      <p className="page-back"><Link to={config.basePath}>← {config.title}</Link></p>
      <h1 className="page-title">{r.reference} — {r.title}</h1>
      {/* The header items follow one another across the full width, separated by a space and not by a "·" which
          was left alone at the end of a line; what is pressing (`tone`) leaves the grey as a badge. */}
      <p className="page-sub record-sub">
        <StatusBadge statuses={config.statuses} status={r.status} />
        {config.badges?.(r)}
        {/* F15, finding 59: each header item stays in one piece (never broken inside a date). */}
        <span className="meta-item">Created by {r.createdByDisplayName} on {dateFr(r.createdAt)}</span>
        {meta.map(m => (m.tone
          ? <span key={m.text} className={'badge t-' + m.tone}>{m.text}</span>
          : <span key={m.text} className="meta-item">{m.text}</span>))}
      </p>
      {config.headline?.(r)}
      <RecordActions config={config} record={r} graph={graph} onChanged={changed} dialog={dialog} setDialog={setDialog} />
      <Notice msg={notice} />
      {/* F15, finding 42: the practice's rules, collapsed; they are opened when needed. */}
      {config.help && <details className="record-help"><summary>Practice rules</summary><p>{config.help}</p></details>}
      {/* Target record: what is pressing below the header, before the tabs (findings 40, 49, 64). */}
      {urgent?.(r, load, ui)}
      {!editable && finished && <p className="muted small record-note">Record {r.status.toLowerCase()}: only a manager changes it.</p>}

      {/* Finding 90: ARIA "Tabs" pattern (linked panels, arrow keys). */}
      <Tabs ids={tabIds} label="Record tabs" current={current} onSelect={setCurrent}
        tabs={tabs.map(([k, l]) => ({ id: k, label: l,
          // The space separates the label from the count in the read name: "Links 6", not "Links6".
          content: <>{l}{tabCounts[k] > 0 && <>{' '}<span className="tab-badge">{tabCounts[k]}</span></>}</> }))} />

      {/* Kept mounted on the other tabs: a block being edited is not lost when switching tabs. */}
      <div {...tabIds.panel('infos')} hidden={current !== 'infos'} className={context ? 'record-layout has-aside' : 'record-layout'}>
        <div className="record-main">
          <RecordBlocks key={r.id} config={config} record={r} editable={editable} isManager={isManager} onSaved={load} focus={focus} />
          {children?.(r, load, ui)}
        </div>
        {context && <aside className="record-aside" aria-label="Context">{context}</aside>}
      </div>
      {practice.map((t, i) => current === 'practice-' + i && <div key={i} {...tabIds.panel(current)}>{t.render(r, load)}</div>)}
      {current === 'links' && <div {...tabIds.panel(current)}><LinkedItems type={config.linkType} id={r.id} hint={config.linkHint} refreshKey={version} /></div>}
      {current === 'comments' && <div {...tabIds.panel(current)}><Comments type={config.linkType} id={r.id} /></div>}
      {current === 'attachments' && <div {...tabIds.panel(current)}><Attachments type={config.linkType} id={r.id} perimeterId={r.perimeterId} /></div>}
      {current === 'history' && <div {...tabIds.panel(current)}><History type={config.linkType} id={r.id} labels={labelsOf(config.fields)} refreshKey={version} /></div>}
    </>
  )
}
