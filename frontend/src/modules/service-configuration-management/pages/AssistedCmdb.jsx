import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, getUser } from '../../../api'
import { dateTimeFr } from '../../../core/fields'
import usePerimeters from '../../../core/usePerimeters'
import { toForm, toPayload } from '../../../core/components/RecordForm'
import { ciConfig } from '../config'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import DataTable from '../../../core/components/DataTable'

/** CMA-02: the tasks of an analysis, all run by the container. */
export const TASKS = { rename: 'Rename', normalize: 'Normalise', reclassify: 'Reclassify', merge: 'Merge', relate: 'Link', criticality: 'Criticality' }
const OFFERED = ['rename', 'normalize', 'reclassify', 'criticality', 'relate', 'merge']
const FIELD = { title: 'Name', ciType: 'Type', operatingSystem: 'Operating system', vendor: 'Vendor', model: 'Model', criticality: 'Criticality', merge: 'Merge', relation: 'Relation' }
const TONE = { 'Queued': 't-wait', 'In progress': 't-wait', Done: 't-done', 'Failed': 't-bad' }

/** CMA-01: run an analysis on a managed perimeter, with the tasks the Admin offers (CMA-12). */
function Launch({ onLaunched, settings }) {
  const managed = usePerimeters().filter(p => ['Admin', 'Manager'].includes(p.role))
  const offered = OFFERED.filter(t => settings.tasks.includes(t))
  const [perimeter, setPerimeter] = useState('')
  const [tasks, setTasks] = useState(offered)
  const [error, setError] = useState('')
  const toggle = t => setTasks(ts => (ts.includes(t) ? ts.filter(x => x !== t) : [...ts, t]))
  const launch = () => {
    setError('')
    api.assistedCmdb.launch({ perimeterId: perimeter ? Number(perimeter) : undefined, tasks })
      .then(onLaunched).catch(e => setError(e.message))
  }
  return (
    <div className="card gap-below">
      <h2 className="card-title">Start an analysis</h2>
      <p className="muted small">The whole perimeter, except retired CIs ({settings.maxItems} CIs at most). One analysis at a time per perimeter; each proposal is then decided, here or on the CI record.</p>
      {error && <div className="error" role="alert">{error}</div>}
      {offered.length === 0 && <p className="muted small">No task is proposed: the administrator has removed them all.</p>}
      {managed.length > 1 && (
        <div className="field"><label htmlFor="cma-perimeter">Perimeter</label>
          <select id="cma-perimeter" value={perimeter} onChange={e => setPerimeter(e.target.value)}>
            <option value="">—</option>
            {managed.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
          </select></div>
      )}
      <div className="toolbar">
        {offered.map(t => (
          <label key={t} className="inline-check">
            <input type="checkbox" checked={tasks.includes(t)} onChange={() => toggle(t)} /> {TASKS[t]}</label>
        ))}
      </div>
      <button className="btn" onClick={launch} disabled={tasks.length === 0 || (managed.length > 1 && !perimeter)}>Start the analysis</button>
    </div>
  )
}

/** CMA-01: the analyses of the managed perimeters. */
function Analyses({ list }) {
  if (list.length === 0) return <p className="muted small">No analysis yet.</p>
  return (
    <DataTable compact wrap={false} rows={list} columns={[
      { h: 'N°', cell: 'ref', v: a => a.id },
      { h: 'Perimeter', cell: 'title', v: a => a.perimeterName },
      { h: 'Tasks', cell: 'wide', v: a => a.tasks.map(t => TASKS[t] ?? t).join(', ') },
      { h: 'CI', v: a => a.wholePerimeter ? `${a.itemCount} (whole perimeter)` : a.itemCount },
      { h: 'Status', cell: 'status', v: a => <><span className={'badge ' + (TONE[a.status] ?? '')}>{a.status}</span>{a.reason && <div className="small">{a.reason}</div>}</> },
      { h: 'Proposals', v: a => a.proposalCount },
      { h: 'Discarded', v: a => a.rejectedCount },
      { h: 'Started', cell: 'wide', v: a => <>{dateTimeFr(a.requestedAt)} by {a.requestedBy}</> },
    ]} />
  )
}

/**
 * CMA-03: accepting goes through the CI update, all its rules included (OPT-15): the CI is read again, the proposed
 * value replaces its own, and the proposal header goes with it.
 */
export async function applyProposal(p) {
  const ci = await api.configurationItems.get(p.ciId)
  const form = { ...toForm(ciConfig.fields, ci), status: ci.status, [p.field]: p.after }
  return api.configurationItems.applyProposal(p.ciId, p.id, { ...(ciConfig.keep?.(ci) ?? {}), ...toPayload(ciConfig.fields, form), status: ci.status })
}

/**
 * CMA-05: a merge is decided through its route, keeping one of the two CIs; without a choice, the one the proposal suggests.
 * The other CI, invisible, is not merged: the proposal can only be rejected.
 */
const decideOne = (p, how, keep) => {
  if (how === 'reject') return api.configurationItems.rejectProposal(p.ciId, p.id)
  if (p.field === 'merge') return api.assistedCmdb.merge(p.id, keep ?? p.other.id)
  if (p.field === 'relation') return api.assistedCmdb.relate(p.id)
  return applyProposal(p)
}

/** A merge or a relationship involves two CIs: without the other one visible, it can only be rejected. */
const PAIRS = ['merge', 'relation']
const relationType = p => p.after.split('|').slice(1).join('|')

/**
 * CMA-03: proposal queue; decision one by one or by selection. F15, step 4a: filters by task
 * (counted chips), perimeter and CI; "select all"; a batch decision locks the
 * buttons and shows its progress.
 */
function Queue({ version, onDecided }) {
  const managed = usePerimeters().filter(p => ['Admin', 'Manager'].includes(p.role))
  const [task, setTask] = useState('')
  const [perimeter, setPerimeter] = useState('')
  const [ci, setCi] = useState('')
  const [list, setList] = useState(null)
  const [selected, setSelected] = useState([])
  const [errors, setErrors] = useState([])
  const [progress, setProgress] = useState(null)   // { label, done, total } during a batch decision
  const load = () => Promise.resolve().then(() => api.assistedCmdb.proposals(perimeter ? { perimeter } : {}))
    .then(l => { setList(l); setSelected([]) }).catch(e => setErrors([e.message]))
  useEffect(() => { load() }, [perimeter, version])
  const busy = progress !== null
  const decide = async (items, how, keep) => {
    if (busy) return
    const failed = []
    setProgress({ label: how === 'reject' ? 'Rejection' : 'Application', done: 0, total: items.length })
    for (const [i, p] of items.entries()) {
      try {
        await decideOne(p, how, keep)
      } catch (e) {
        failed.push(`${p.ciReference} — ${FIELD[p.field] ?? p.field}: ${e.message}`)
      }
      setProgress(pr => pr && { ...pr, done: i + 1 })
    }
    setErrors(failed)
    setProgress(null)
    // The queue is read again by `version`, which `onDecided` moves forward (with the analyses).
    onDecided()
  }
  if (!list) return <Loading />
  const key = ci.trim().toLowerCase()
  const byCi = list.filter(p => !key || `${p.ciReference} ${p.ciTitle}`.toLowerCase().includes(key))
  const shown = byCi.filter(p => !task || p.task === task)
  const counts = Object.fromEntries(OFFERED.map(t => [t, byCi.filter(p => p.task === t).length]))
  const open = shown.filter(p => !p.stale && (!PAIRS.includes(p.field) || p.other))
  const chosen = open.filter(p => selected.includes(p.id))
  const all = open.length > 0 && chosen.length === open.length
  return (
    <div className="card">
      <h2 className="card-title">Proposals to decide <span className="tab-badge">{list.length}</span></h2>
      <div className="chips" role="group" aria-label="Filter by task">
        <button type="button" className={'chip-filter' + (task === '' ? ' on' : '')} aria-pressed={task === ''} onClick={() => setTask('')}>
          All <span className="tab-badge">{byCi.length}</span></button>
        {OFFERED.filter(t => counts[t] > 0).map(t => (
          <button key={t} type="button" className={'chip-filter' + (task === t ? ' on' : '')} aria-pressed={task === t} onClick={() => setTask(t)}>
            {TASKS[t]} <span className="tab-badge">{counts[t]}</span></button>))}
      </div>
      <div className="registry-toolbar">
        {managed.length > 1 && (
          <div className="field"><label htmlFor="cma-q-perimeter">Perimeter</label>
            <select id="cma-q-perimeter" value={perimeter} onChange={e => setPerimeter(e.target.value)}>
              <option value="">All my perimeters</option>
              {managed.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select></div>)}
        <div className="field"><label htmlFor="cma-q-ci">CI</label>
          <input id="cma-q-ci" type="search" value={ci} onChange={e => setCi(e.target.value)} placeholder="Reference or name" /></div>
      </div>
      {errors.map(e => <div key={e} className="error" role="alert">{e}</div>)}
      {shown.length === 0 ? <p className="muted small">No open proposal.</p> : (
        <DataTable compact rows={shown} rowClass={p => (selected.includes(p.id) ? 'is-selected' : undefined)} columns={[
          { h: 'Choose', cell: 'ref', head: (
            <input type="checkbox" className="auto-width" aria-label="Select all (filtered list)" disabled={busy || open.length === 0}
              checked={all} ref={el => { if (el) el.indeterminate = chosen.length > 0 && !all }}
              onChange={() => setSelected(all ? [] : open.map(p => p.id))} />),
            v: p => (
              <input type="checkbox" className="auto-width" aria-label={`Choose ${p.ciReference} ${FIELD[p.field] ?? p.field}`}
                disabled={busy || p.stale || (PAIRS.includes(p.field) && !p.other)}
                checked={selected.includes(p.id)} onChange={() => setSelected(s => (s.includes(p.id) ? s.filter(x => x !== p.id) : [...s, p.id]))} />) },
          { h: 'CI', cell: 'title', v: p => <><Link to={`/configuration/${p.ciId}`}>{p.ciReference}</Link> {p.ciTitle}</> },
          { h: 'Task', cell: 'status', v: p => <>{TASKS[p.task] ?? p.task} · {FIELD[p.field] ?? p.field}</> },
          { h: 'Before', v: p => p.field === 'merge' ? `${p.ciReference} retired` : p.field === 'relation' ? null : p.before },
          { h: 'After', v: p => p.field === 'merge'
            ? (p.other ? <>merged into <Link to={`/configuration/${p.other.id}`}>{p.other.reference}</Link> {p.other.title}</> : null)
            : p.field === 'relation'
              ? <><b>{relationType(p)}</b> {p.other ? <><Link to={`/configuration/${p.other.id}`}>{p.other.reference}</Link> {p.other.title}</> : '—'}</>
              : <b>{p.after}</b> },
          { h: 'Reason', cell: 'wide', v: p => p.reasons },
          { h: 'Decision', hidden: true, cell: 'actions', v: p => p.stale ? <span className="small">Outdated: the CI has changed, it is being recomputed.</span> : (
            <div className="toolbar">
              {p.field !== 'merge' && (p.field !== 'relation' || p.other) &&
                <button className="btn small" disabled={busy} onClick={() => decide([p], 'apply')}>Apply</button>}
              {p.field === 'merge' && p.other && <>
                <button className="btn small" disabled={busy} onClick={() => decide([p], 'apply', p.other.id)}>Keep {p.other.reference}</button>
                <button className="btn ghost small" disabled={busy} onClick={() => decide([p], 'apply', p.ciId)}>Keep {p.ciReference}</button></>}
              {PAIRS.includes(p.field) && !p.other && <span className="small">The other CI is not visible.</span>}
              <button className="btn ghost small" disabled={busy} onClick={() => decide([p], 'reject')}>Reject</button>
            </div>) },
        ]} />
      )}
      {(chosen.length > 0 || busy) && (
        <div className="bulk-bar" role="region" aria-label="Batch decision">
          <span>{chosen.length} selected{chosen.length > 1 ? 's' : ''}</span>
          <button className="btn small" disabled={busy} onClick={() => decide(chosen, 'apply')}>Apply the selection</button>
          <button className="btn ghost small" disabled={busy} onClick={() => decide(chosen, 'reject')}>Reject the selection</button>
          <span className="bulk-progress" role="status" aria-live="polite">{busy ? `${progress.label}… ${progress.done} / ${progress.total}` : ''}</span>
        </div>)}
    </div>
  )
}

/**
 * Configuration › Assisted CMDB (managers): decide, then run and follow (CMA-01, CMA-03). F15, step 4a:
 * the queue comes first; running opens on demand, the history is collapsed.
 */
export default function AssistedCmdb() {
  const [analyses, setAnalyses] = useState([])
  const [version, setVersion] = useState(0)
  const [error, setError] = useState('')
  const [settings, setSettings] = useState(null)
  const [launching, setLaunching] = useState(false)
  const [measure, setMeasure] = useState(null)
  const reload = () => Promise.resolve().then(() => api.assistedCmdb.analyses()).then(setAnalyses).catch(e => setError(e.message))
  useEffect(() => { reload() }, [version])
  // CMA-12: tasks offered and limit set by the Admin; unreadable, the default ones (the API refuses anyway).
  useEffect(() => {
    Promise.resolve().then(() => api.assistedCmdb.settings()).then(setSettings)
      .catch(() => setSettings({ tasks: OFFERED, maxItems: 500, stagingHelp: true }))
  }, [])
  // CMA-10: the share of proposals accepted over 30 days, in one line (measurement reserved for the Admin).
  useEffect(() => {
    if (getUser()?.role !== 'Admin') return
    Promise.resolve().then(() => api.admin.assistedCmdbMetrics()).then(m => {
      const w = m?.windows?.[0]
      const decided = (w?.tasks ?? []).reduce((n, t) => n + t.decided, 0)
      const accepted = (w?.tasks ?? []).reduce((n, t) => n + t.accepted, 0)
      if (decided > 0) setMeasure(`Over ${w.days} days: ${Math.round(accepted * 100 / decided)} % accepted`)
    }).catch(() => {})
  }, [])
  // An active analysis follows itself: read again every 10 seconds.
  const running = analyses.filter(a => ['Queued', 'In progress'].includes(a.status))
  useEffect(() => {
    if (running.length === 0) return undefined
    const t = setInterval(() => setVersion(v => v + 1), 10000)
    return () => clearInterval(t)
  }, [running.length])
  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">Assisted CMDB</h1>
          <p className="page-sub">Nothing is applied without you: apply, correct from the CI record, or reject.{measure && <> · {measure}</>}</p>
        </div>
        {settings && <button type="button" className="btn ghost" aria-expanded={launching} onClick={() => setLaunching(v => !v)}>
          {launching ? 'Close' : 'Start an analysis…'}</button>}
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      {settings && launching && <Launch settings={settings} onLaunched={() => { setLaunching(false); setVersion(v => v + 1) }} />}
      <Queue version={version} onDecided={() => setVersion(v => v + 1)} />
      <details className="card gap-above">
        <summary className="card-title">Analyses ({analyses.length}{running.length > 0 ? `, of which ${running.length} in progress` : ''})</summary>
        <Analyses list={analyses} />
      </details>
    </>
  )
}

/** Settings › Naming convention (CMA-04): a description and examples per CI type. */
export function NamingConventions() {
  const [list, setList] = useState(null)
  const [edits, setEdits] = useState({})
  const [saved, setSaved] = useState({})
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState(null)
  const types = ciConfig.fields.find(f => f.key === 'ciType')?.options ?? ['Application', 'Server', 'Database', 'Network', 'Storage',
    'Workstation', 'Software', 'Other']
  const load = () => Promise.resolve().then(() => api.assistedCmdb.naming()).then(l => {
    setList(l)
    const values = Object.fromEntries(types.map(t => {
      const n = l.find(x => x.ciType === t)
      return [t, { description: n?.description ?? '', examples: (n?.examples ?? []).join('\n') }]
    }))
    setEdits(values)
    setSaved(values)
  }).catch(e => setMessage({ ok: false, text: e.message }))
  useEffect(() => { load() }, [])
  if (!list) return message ? <div className="error" role="alert">{message.text}</div> : <Loading />
  // Finding 76: a single "Save" for the whole convention; the changed types are flagged.
  const changed = types.filter(t => edits[t] && saved[t]
    && (edits[t].description !== saved[t].description || edits[t].examples !== saved[t].examples))
  const save = async () => {
    setBusy(true)
    try {
      for (const t of changed) await api.assistedCmdb.saveNaming(t, { description: edits[t].description, examples: edits[t].examples.split('\n') })
      setMessage({ ok: true, text: `Convention saved: ${changed.join(', ')}.` })
      await load()
    } catch (e) { setMessage({ ok: false, text: e.message }); load() } finally { setBusy(false) }
  }
  const set = (t, k) => e => setEdits({ ...edits, [t]: { ...edits[t], [k]: e.target.value } })
  // The area grows with its text: two lines at least, all the lines entered at most (an example is no longer cut off).
  const rowsFor = text => Math.min(12, Math.max(2, (text ?? '').split('\n').reduce((n, line) => n + Math.max(1, Math.ceil(line.length / 70)), 0)))
  return (
    <>
      <h1 className="page-title">Naming convention</h1>
      <p className="page-sub">The Rename task of the Assisted CMDB passes it on to the model; without a convention for a type, it does not apply to it. An empty description removes the convention.</p>
      <Notice msg={message} />
      {types.map(t => {
        const n = list.find(x => x.ciType === t)
        return (
          <div className="card naming-card" key={t}>
            <h2 className="card-title">{t}{changed.includes(t) && <> <span className="badge t-wait">Changed, not saved</span></>}</h2>
            <div className="row2">
              <div className="field"><label htmlFor={`naming-${t}`}>Description ({t})</label>
                <textarea id={`naming-${t}`} rows={rowsFor(edits[t]?.description)} maxLength={500} value={edits[t]?.description ?? ''} onChange={set(t, 'description')} /></div>
              <div className="field"><label htmlFor={`naming-ex-${t}`}>Examples ({t}), one per line</label>
                <textarea id={`naming-ex-${t}`} rows={rowsFor(edits[t]?.examples)} value={edits[t]?.examples ?? ''} onChange={set(t, 'examples')} /></div>
            </div>
            {n && <span className="muted small">Saved on {dateTimeFr(n.updatedAt)} by {n.updatedBy}.</span>}
          </div>
        )
      })}
      {/* Design audit, A48: saving stays at hand, at the bottom of the screen, while going through the types. */}
      <div className="toolbar sticky-save">
        <button className="btn" onClick={save} disabled={busy || changed.length === 0}>
          {changed.length ? `Save the changes (${changed.length})` : 'Save'}</button>
        <span className="muted small" role="status">{changed.length ? `Changed: ${changed.join(', ')}.` : 'No change.'}</span>
      </div>
    </>
  )
}
