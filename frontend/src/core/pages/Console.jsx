import React, { useEffect, useRef, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import usePerimeters from '../usePerimeters'
import { api, getUser } from '../../api'
import { refreshFeatures, useFeatures } from '../features'
import { ITEM_TYPES, hrefOf } from '../itemTypes'
import Loading from '../components/Loading'
import { shortDateFr, weekdayFr, calendarShortFr } from '../fields'
import StatusBadge from '../components/StatusBadge'
import DataTable from '../components/DataTable'

// F15, finding 2: rows requested per list; the total comes separately (`totals`).
const LIMIT = 5

const ROLE = {
  User: { label: 'User', intro: 'Your actions and the cases you own, from most to least urgent.' },
  Manager: { label: 'Manager', intro: 'What is urgent, what awaits your decision, then what to follow up.' },
  Admin: { label: 'Administrator', intro: 'What is urgent, what awaits your decision, then what to follow up.' },
}

const Chevron = () => (
  <svg className="row-chevron" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor"
    strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden><path d="M9 6l6 6-6 6" /></svg>
)
const Check = () => (
  <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2"
    strokeLinecap="round" strokeLinejoin="round" aria-hidden><path d="M5 12.5l4.5 4.5L19 7.5" /></svg>
)

/**
 * A dashboard list: title, help, compact clickable rows. Hidden if empty — the
 * console shows only what requires something. F15, finding 2: the console requests five
 * rows per list; `total` is the real number, and "See the N" loads the whole lists.
 */
function List({ title, hint, tone, rows, render, onRow, total, onMore, pill }) {
  const n = total ?? rows.length
  if (n === 0) return null
  return (
    <section className={'c-list tone-' + tone}>
      <header>
        <h3>{title} <span className="c-count">{n}</span>{pill}</h3>
        {hint && <p>{hint}</p>}
      </header>
      <ul>
        {rows.map(r => (
          <li key={(r.type ?? '') + r.id}>
            <button type="button" onClick={() => onRow(r)}>
              {render(r)}
              <Chevron />
            </button>
          </li>
        ))}
      </ul>
      {n > rows.length && onMore && (
        <button type="button" className="c-more" onClick={onMore}>See the {n} →</button>)}
    </section>
  )
}

/** Badge of a block fed by an assisted feature. */
const Assisted = () => <span className="c-pill" title="Assisted feature">Assisted</span>

/** Content of a row: reference, title, then metadata aligned to the right. */
const Row = ({ reference, title, meta }) => (
  <>
    <span className="row-ref">{reference}</span>
    <span className="row-title" title={typeof title === 'string' ? title : undefined}>{title}</span>
    <span className="row-meta">{meta}</span>
  </>
)

const Roles = ({ roles }) => roles.map(x => <span key={x} className={'badge ' + x}>{x}</span>)

/** Console group (Urgent, Decisions…): appears only if it has content. */
function Group({ id, title, total, children }) {
  if (total === 0) return null
  return (
    <section className="c-group" id={id} aria-labelledby={id + '-t'}>
      <h2 id={id + '-t'}>{title}</h2>
      {children}
    </section>
  )
}

/** Action-oriented console: what requires an intervention first, the follow-up next. */
export default function Console() {
  const [c, setC] = useState(null)
  const [error, setError] = useState('')
  const [perimeter, setPerimeter] = useState('')
  // F15, finding 2: five rows per list; "See the N" loads the whole lists.
  const [whole, setWhole] = useState(false)
  // Follow-ups: the motif whose list is expanded below the table.
  const [motif, setMotif] = useState(null)
  const perimeters = usePerimeters()
  const features = useFeatures()
  const nav = useNavigate()
  // Finding C3: the chosen tile is written into the address (#decisions); coming back from a record,
  // the console reopens on that group, once the lists have arrived (only once per visit).
  const { hash } = useLocation()
  const restored = useRef(false)
  useEffect(() => {
    if (!c || restored.current) return
    restored.current = true
    if (hash) document.getElementById(decodeURIComponent(hash.slice(1)))?.scrollIntoView?.()
  }, [c, hash])
  // PER-09: the console covers my perimeters; with several, one can look at just one.
  useEffect(() => { api.console.get(perimeter, whole ? undefined : LIMIT).then(setC).catch(e => setError(e.message)) }, [perimeter, whole])
  // OPT-04: opening the console reads the enabled features again.
  useEffect(() => { refreshFeatures(true) }, [])
  if (error) return <div className="error" role="alert">{error}</div>
  if (!c) return <Loading />

  // Finding 6: the date is computed at display (a tab opened the day before shows today).
  const today = weekdayFr(new Date())
  const goP = r => nav('/problems/' + (r.problem ? r.problem.id : r.id))
  const goItem = r => nav(hrefOf(r.type, r.id))
  const m = c.management
  const role = ROLE[c.role] ?? ROLE.User
  const firstName = (getUser()?.displayName || '').split(' ')[0]
  const more = () => setWhole(true)
  // Real total of a list (`totals` when the console is capped), otherwise its length.
  const T = (k, rows) => c.totals?.[k] ?? rows?.length ?? 0
  const L = k => T(k, m?.[k])
  const P = k => T(k, c[k])

  const myOverdue = c.myActions.filter(a => a.overdue)
  const myTodo = c.myActions.filter(a => !a.overdue)
  const overdueN = c.totals?.myActionsOverdue ?? myOverdue.length
  const todoN = c.totals?.myActionsOpen ?? myTodo.length
  // CFG-40: discovered assets awaiting a decision, grouped by staging area view.
  const st = m?.staging
  const staging = !st ? [] : [
    st.conflicts > 0 && { id: 'conflict', reference: 'Staging area', title: `${st.conflicts} asset(s) in conflict to settle`, href: '/configuration/staging?view=conflict' },
    st.toReconcile > 0 && { id: 'open', reference: 'Staging area', title: `${st.toReconcile} discovered asset(s) to reconcile`,
      meta: st.unknown > 0 ? `of which ${st.unknown} unknown` : null, href: '/configuration/staging' },
  ].filter(Boolean)
  // Finding C12: the staging area counts its assets (one decision per asset), like the menu counter
  // (NAV-04), and not its views.
  const stagingN = st ? st.toReconcile + st.conflicts : 0
  // CMA-03: Assisted CMDB proposals, by task (the feature enabled).
  const cmdb = m?.assistedCmdb
  const cmdbRows = cmdb ? [{ id: 'cmdb', reference: 'Assisted CMDB', title: cmdb.tasks.map(t => `${t.label} ${t.count}`).join(' · ') }] : []

  // The four phases of the console, in the order in which they must be handled.
  const urgent = overdueN + L('probableOutages') + L('hostKeyChanges') + L('majorIncidents') + P('mySlaIncidents') + L('slaIncidents') + L('regulatory')
  const decide = L('decisions') + L('toQualify') + stagingN + (cmdb?.total ?? 0)
  // NIS-23: NIS 2 referential requirements without text (Admin).
  const referential = m?.referentialWithoutText > 0
    ? [{ id: 'nis2', reference: 'NIS 2 framework', title: `${m.referentialWithoutText} requirement(s) still without text: import the ANSSI text`, href: '/settings/nis2' }] : []
  const work = todoN + P('myAssignments') + P('myProjectAlerts') + P('myChangeFollowUps') + P('myIncidentFollowUps') + P('myUnhelpfulArticles') + P('myFollowUpChecks') + P('myCisToVerify') + P('myRestorationTestsDue')
  const follow = P('myProblems') + L('inAnalysisNoRootCause')

  const itemRow = r => <Row reference={r.reference}
    title={r.title}
    meta={<><span className="row-kind">{ITEM_TYPES[r.type]?.label ?? r.type}</span><span className="row-status">{r.status}</span></>} />

  // Finding 3: the team's follow-ups fit in one table, one row per motif; a row
  // expands its list below. A motif without items has no row.
  const motifs = !m ? [] : [
    { k: 'overdueActions', title: 'Overdue actions, all teams', hint: 'To chase with the owners (R).', onRow: goP,
      ref: r => r.problem.reference,
      render: r => <Row reference={r.problem.reference} title={r.title}
        meta={<><span className="row-who">{r.responsibles.join(', ') || '—'}</span><span className="row-date is-late">{calendarShortFr(r.dueDate)}</span></>} /> },
    { k: 'knownErrorsNoAction', title: 'Known errors without corrective action', hint: 'A known error must carry at least one planned action.', onRow: goP,
      render: r => <Row reference={r.reference} title={r.title} meta={<span className={'badge ' + r.priority}>{r.priority}</span>} /> },
    { k: 'reviewsDue', title: 'Overdue reviews', hint: 'Published articles and active SLAs whose review date has passed, assessments to renew.' },
    // SLM-24
    { k: 'expiringAgreements', title: 'Expiring SLAs', hint: 'Active SLAs whose end of validity falls within 30 days: renew or let expire.' },
    // REQ-30
    { k: 'overdueRequests', title: 'Overdue requests', hint: 'Deadline passed: chase the owner.' },
    // PRJ-34
    { k: 'projectAlerts', title: 'Projects to follow up', hint: 'Out of tolerance (schedule, cost, forecast end) or overdue milestones.' },
    // NIS-23
    { k: 'referential', rows: referential, title: 'Incomplete NIS 2 framework', hint: 'Assessments concern requirements whose text has not been imported.',
      onRow: r => nav(r.href), render: r => <Row reference={r.reference} title={r.title} /> },
    // CHG-30, CHG-31
    { k: 'changeFollowUps', title: 'Changes to follow up', hint: 'Planned end passed without implementation, or implemented for more than 2 working days without closure.' },
    // KB-13
    { k: 'unhelpfulArticles', title: 'Articles rated not very useful', hint: 'Three “not useful” more than “useful”: have the article reviewed by its owner.' },
    // PRB-32
    { k: 'idleProblems', title: 'Problems without activity', hint: 'No analysis, action or change for 30 days: chase the problem manager, or close it.' },
    // INC-26
    { k: 'incidentFollowUps', title: 'Incidents on hold for long', hint: 'On hold for more than 5 working days: chase the user, the supplier or the awaited change.' },
    // CFG-62
    { k: 'agentsToFollow', title: 'Inventory agents to follow up', hint: 'Silent for more than 30 days, or older than the S-Aloha version: check the workstation, or revoke the agent.',
      render: r => <Row reference={r.reference} title={r.title} meta={r.status && <span className="row-status">{r.status}</span>} /> },
    // CFG-15
    { k: 'cisToVerify', title: 'CIs to verify', hint: 'CIs in service whose record has not been verified for 12 months: chase the owner, or verify it.' },
    // CAR-17
    { k: 'restorationTestsDue', title: 'Restoration tests to redo', hint: 'CIs a service depends on, without a successful restoration test for 12 months: chase the owner.' },
  ].map(x => ({ onRow: goItem, render: itemRow, ref: r => r.reference, ...x, rows: x.rows ?? m[x.k] ?? [] }))
    .map(x => ({ ...x, n: x.k === 'referential' ? x.rows.length : L(x.k) }))
    .filter(x => x.n > 0)
  const chase = motifs.reduce((sum, x) => sum + x.n, 0)
  const open = motifs.find(x => x.k === motif)

  const tiles = [
    // Finding C13: the User sees neither outages nor major incidents, only their delays and their SLA at risk.
    { id: 'urgent', label: 'Urgent', caption: m ? 'Delays, outages and major incidents' : 'My delays and SLA at risk', n: urgent, tone: 'red' },
    m && { id: 'decisions', label: 'Decisions', caption: 'To authorise, approve, qualify, reconcile, decide', n: decide, tone: 'blue' },
    m && { id: 'follow-ups', label: 'Follow-ups', caption: motifs.length > 1 ? `${motifs.length} motifs` : 'Team delays, overdue reviews', n: chase, tone: 'amber' },
    { id: 'travail', label: 'My work', caption: 'Actions and cases in progress', n: work, tone: 'emerald' },
  ].filter(Boolean)

  const triage = features.has('assisted-ticket-triage')
  const mcp = features.has('mcp-server')

  return (
    <>
      <header className="c-head">
        <p className="c-eyebrow">{today} · Console {role.label.toLowerCase()}</p>
        <h1 className="page-title" data-title="My console">{firstName ? `Hello, ${firstName}` : 'My console'}</h1>
        <p className="page-sub">{role.intro}</p>
        {perimeters.length > 1 && (
          <label className="c-perimeter">Perimeter{' '}
            <select value={perimeter} onChange={e => setPerimeter(e.target.value)}>
              <option value="">All my perimeters</option>
              {perimeters.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>
          </label>)}
      </header>

      <nav className="c-tiles" aria-label="Summary">
        {tiles.map(t => {
          const body = <><span className="c-tile-n">{t.n}</span><span className="c-tile-l">{t.label}</span><span className="c-tile-c">{t.caption}</span></>
          // Finding C4: at zero, the page has no group to lead to; the tile stays a readable summary,
          // not an inert, disabled link in the tab order.
          if (t.n === 0) return <div key={t.id} className={'c-tile tone-' + t.tone + ' is-zero'}>{body}</div>
          return (
            <a key={t.id} href={'#' + t.id} className={'c-tile tone-' + t.tone}
              onClick={e => {
                e.preventDefault()
                nav({ hash: '#' + t.id }, { replace: true })
                document.getElementById(t.id)?.scrollIntoView?.({ behavior: 'smooth' })
              }}>
              {body}
            </a>)
        })}
      </nav>
      {/* Design audit, A31: the "To follow up" group is at the bottom of the page, without a tile; this link leads to it. */}
      {follow > 0 && (
        <p className="c-also">
          <a href="#suivi" onClick={e => {
            e.preventDefault()
            nav({ hash: '#suivi' }, { replace: true })
            document.getElementById('suivi')?.scrollIntoView?.({ behavior: 'smooth' })
          }}>To follow up ({follow})</a>
        </p>)}

      {/* Finding 5: an empty console offers the first steps. */}
      {urgent + decide + chase + work === 0 && (
        <div className="c-clear">
          <div className="c-clear-row">
            <span className="c-clear-icon"><Check /></span>
            <div>
              <b>All up to date</b>
              <p>Nothing is asked of you for now. To get started:</p>
            </div>
          </div>
          <div className="c-start">
            <Link className="c-start-card" to="/incidents?new=1"><b>Report an incident {triage && <Assisted />}</b>
              <span>{triage ? 'Category, service and group suggested from resolved incidents.' : 'An outage, a degraded service, a workstation that no longer responds.'}</span></Link>
            <Link className="c-start-card" to="/requests/catalog"><b>Make a request</b><span>From the catalogue: access, hardware, software.</span></Link>
            <Link className="c-start-card" to="/knowledge"><b>Find a solution</b><span>Articles, known errors, resolved incidents.</span></Link>
            {mcp && <Link className="c-start-card" to="/preferences/tokens"><b>Query from your assistant <Assisted /></b>
              <span>Create an access token for the MCP server, read-only.</span></Link>}
          </div>
        </div>
      )}

      <Group id="urgent" title="Urgent" total={urgent}>
        <List title="My overdue actions" tone="red" rows={myOverdue} total={overdueN} onMore={more} onRow={goP}
          hint="Deadline passed: to handle or reschedule."
          render={r => <Row reference={r.problem.reference} title={r.title}
            meta={<><Roles roles={r.myRoles} /><span className="row-date is-late">{calendarShortFr(r.dueDate)}</span></>} />} />
        {/* TRI-07, finding 1: probable outages from assisted triage; a row leads to the proposed parent. */}
        {m && <List title="Probable outages" tone="red" rows={m.probableOutages ?? []} total={L('probableOutages')} onMore={more} onRow={goItem}
          pill={<Assisted />} hint="Several open incidents seem related: attach the children to the parent, declare the major incident if needed."
          render={r => <Row reference={r.reference} title={r.title} meta={<span className="row-status">{r.status}</span>} />} />}
        {/* INC-24: SLA at risk (less than 25 % of the time left) or breached. */}
        <List title="My incidents: SLA at risk or breached" tone="red" rows={c.mySlaIncidents ?? []} total={P('mySlaIncidents')} onMore={more} onRow={goItem}
          hint="Resolution due date near or passed: to handle first." render={itemRow} />
        {m && <List title="Incidents: SLA at risk or breached" tone="red" rows={m.slaIncidents ?? []} total={L('slaIncidents')} onMore={more} onRow={goItem}
          hint="Perimeters you manage: chase the owner, escalate." render={itemRow} />}
        {m && <List title="Major incidents in progress" tone="red" rows={m.majorIncidents} total={L('majorIncidents')} onMore={more} onRow={goItem}
          hint="Coordinate recovery and communication." render={itemRow} />}
        {/* CFG-53, finding 75: a security signal, not a setting; the Admin checks the fingerprint then accepts. */}
        {m && <List title="Changed host keys and certificates" tone="red" rows={m.hostKeyChanges ?? []} total={L('hostKeyChanges')} onMore={more} onRow={goItem}
          hint="Discovery refuses the connection: possible interception. Check the fingerprint on the device before accepting it."
          render={r => <Row reference={r.reference} title={r.title} meta={<span className="row-status">{r.status}</span>} />} />}
        {/* INC-41, DRG-11: security incidents to qualify, legal deadlines close or passed. */}
        {m && <List title="Regulatory notifications" tone="red" rows={m.regulatory ?? []} total={L('regulatory')} onMore={more} onRow={goItem}
          hint="Qualify security incidents; send the early warning or the notification before the legal deadline." render={itemRow} />}
      </Group>

      {m && <Group id="decisions" title="Decisions" total={decide}>
        <List title="Awaiting your decision" tone="blue" rows={m.decisions} total={L('decisions')} onMore={more} onRow={goItem}
          hint="Changes to authorise, requests to approve, improvements to validate." render={itemRow} />
        {/* CMA-03, finding 1: Assisted CMDB proposals, by task. */}
        <List title="Assisted CMDB: proposals to decide" tone="blue" rows={cmdbRows} total={cmdb?.total ?? 0} onRow={() => nav('/configuration/assisted')}
          pill={<Assisted />} hint="Nothing is applied without you: apply, correct or reject."
          render={r => <Row reference={r.reference} title={r.title} />} />
        <List title="Discovery: assets to handle" tone="blue" rows={staging} total={stagingN} onRow={r => nav(r.href)}
          hint="Reconcile with a CI, create the CI or ignore: nothing enters the CMDB without your decision."
          render={r => <Row reference={r.reference} title={r.title} meta={r.meta && <span className="row-status">{r.meta}</span>} />} />
        <List title="Problems to qualify" tone="blue" rows={m.toQualify} total={L('toQualify')} onMore={more} onRow={goP}
          hint="New problems: impact, urgency and category to confirm."
          render={r => <Row reference={r.reference} title={r.title}
            meta={<><span className={'badge ' + r.priority}>{r.priority}</span><span className="row-who">{r.createdByDisplayName}</span><span className="row-date">{shortDateFr(r.createdAt)}</span></>} />} />
      </Group>}

      {m && <Group id="follow-ups" title="Follow-ups" total={chase}>
        <DataTable wrap="c-table" caption="Follow-ups, one line per reason" rows={motifs} rowKey={x => x.k}
          rowClass={x => (motif === x.k ? 'is-open' : undefined)} columns={[
            { h: 'Reason', rowHeader: true, cell: 'title', v: x => x.title },
            { h: 'Count', className: 'c-num', v: x => x.n },
            { h: 'Oldest', className: 'row-ref', cell: 'wide', v: x => x.rows.slice(0, 3).map(x.ref).join(' · ') },
            { h: 'Details', hidden: true, cell: 'actions', v: x => (
              <button type="button" className="btn ghost small" aria-expanded={motif === x.k}
                onClick={() => { if (x.n > x.rows.length) more(); setMotif(motif === x.k ? null : x.k) }}>
                {motif === x.k ? 'Collapse' : `See the ${x.n}`}</button>) },
          ]} />
        {open && <List title={open.title} tone="amber" rows={open.rows} total={open.n} onMore={more} onRow={open.onRow}
          hint={open.hint} render={open.render} />}
      </Group>}

      <Group id="travail" title="My work" total={work}>
        <List title="My actions in progress" tone="emerald" rows={myTodo} total={todoN} onMore={more} onRow={goP}
          render={r => <Row reference={r.problem.reference} title={r.title}
            meta={<><Roles roles={r.myRoles} /><span className="row-status">{r.status}</span>{r.dueDate && <span className="row-date">{calendarShortFr(r.dueDate)}</span>}</>} />} />
        <List title="My open cases" tone="emerald" rows={c.myAssignments} total={P('myAssignments')} onMore={more} onRow={goItem}
          hint="Incidents, requests, changes, improvements and projects you own." render={itemRow} />
        {/* Finding 3: personal follow-ups, under a subheading, in the group's tone. */}
        {P('myProjectAlerts') + P('myChangeFollowUps') + P('myIncidentFollowUps') + P('myUnhelpfulArticles') + P('myFollowUpChecks') + P('myCisToVerify') + P('myRestorationTestsDue') > 0 &&
          <h3 className="c-subhead">To follow up myself</h3>}
        {/* PRJ-34: follow-ups for the project manager. */}
        <List title="My projects to follow up" tone="emerald" rows={c.myProjectAlerts ?? []} total={P('myProjectAlerts')} onMore={more} onRow={goItem}
          hint="Your projects out of tolerance or with overdue milestones." render={itemRow} />
        {/* CHG-30, CHG-31: follow-ups for the owner of a change. */}
        <List title="My changes to follow up" tone="emerald" rows={c.myChangeFollowUps ?? []} total={P('myChangeFollowUps')} onMore={more} onRow={goItem}
          hint="Implement or reschedule; fill in the outcome and close." render={itemRow} />
        {/* INC-26 */}
        <List title="My incidents on hold for long" tone="emerald" rows={c.myIncidentFollowUps ?? []} total={P('myIncidentFollowUps')} onMore={more} onRow={goItem}
          hint="On hold for more than 5 working days: chase, or take the incident back." render={itemRow} />
        {/* KB-13 */}
        <List title="My articles rated not very useful" tone="emerald" rows={c.myUnhelpfulArticles ?? []} total={P('myUnhelpfulArticles')} onMore={more} onRow={goItem}
          hint="Readers cannot find their way: review the content." render={itemRow} />
        {/* CSI-15 */}
        <List title="Sustainability checks" tone="emerald" rows={c.myFollowUpChecks ?? []} total={P('myFollowUpChecks')} onMore={more} onRow={goItem}
          hint="Does the improvement's outcome hold? Confirm, or open a new improvement." render={itemRow} />
        {/* CFG-15 */}
        <List title="My CIs to verify" tone="emerald" rows={c.myCisToVerify ?? []} total={P('myCisToVerify')} onMore={more} onRow={goItem}
          hint="Record not verified for 12 months: reread it, correct it if needed, then attest that it is accurate." render={itemRow} />
        {/* CAR-17 */}
        <List title="My restoration tests to redo" tone="emerald" rows={c.myRestorationTestsDue ?? []} total={P('myRestorationTestsDue')} onMore={more} onRow={goItem}
          hint="A service depends on these CIs: restore to check, then record the test (Rebuild tab)." render={itemRow} />
      </Group>

      <Group id="suivi" title="To follow up" total={follow}>
        <div className="c-follow">
          <List title="My reported problems" tone="neutral" rows={c.myProblems} total={P('myProblems')} onMore={more} onRow={goP}
            render={r => <Row reference={r.reference} title={r.title}
              meta={<StatusBadge status={r.status} />} />} />
          {m && <List title="Analyses without a root cause" tone="neutral" rows={m.inAnalysisNoRootCause} total={L('inAnalysisNoRootCause')} onMore={more} onRow={goP}
            render={r => <Row reference={r.reference} title={r.title}
              meta={<span className="row-who">{r.analysesCount} analyse{r.analysesCount > 1 ? 's' : ''}</span>} />} />}
        </div>
      </Group>

      <p className="c-foot">Indicators and volumes: <Link to="/reports">Reporting</Link></p>
    </>
  )
}
