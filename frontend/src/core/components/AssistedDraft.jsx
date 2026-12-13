import React, { useCallback, useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api } from '../../api'
import { toForm, toPayload } from './RecordForm'
import Markdown from './Markdown'
import Notice from './Notice'
import useManagerOn from '../useManagerOn'

export const DRAFTING = 'assisted-drafting'
const ACTIVE = ['Requested', 'In progress']
const ARTICLE_TYPES = ['Solution', 'Procedure', 'Known error', 'FAQ']
/** RED-09: the heading under which the review is added to a description already filled in (same rule as the API). */
export const REVIEW_HEADING = '## Major incident review'

/** RED-09: the description that "Fill the description" saves. */
export const combine = (current, review) =>
  (current ?? '').trim() === '' ? review : `${current.trimEnd()}\n\n${REVIEW_HEADING}\n\n${review}`

const TASKS = {
  article: { type: 'incident', field: 'article', ask: 'Prepare a draft', title: 'Article draft' },
  review: { type: 'problem', field: 'description', ask: 'Prepare the major incident review', title: 'Major incident review' },
}

const Assisted = () => <span className="c-pill" title="Assisted feature">Assisted</span>

/** An article draft (value of the proposal, JSON) in the shape of the review form. */
const articleForm = after => {
  try {
    const a = JSON.parse(after)
    return { type: a.type ?? 'Solution', title: a.title ?? '', summary: a.summary ?? '', content: a.content ?? '', keywords: (a.keywords ?? []).join(', ') }
  } catch { return { type: 'Solution', title: '', summary: '', content: '', keywords: '' } }
}

/**
 * RED-09: side-by-side review, in a frame of the screen's height: the sources on the left (reading), the draft on the
 * right (editable, Markdown preview); above, the warnings of RED-08 and "The record has changed since this draft". The
 * draft is decided here, by its requester alone: they are the only one to see it.
 */
function Review({ task, draft, record, config, onDone, onRedo }) {
  const [form, setForm] = useState(() => (task === 'article' ? articleForm(draft.after) : { text: draft.after }))
  const [preview, setPreview] = useState(false)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const nav = useNavigate()
  const set = patch => setForm(f => ({ ...f, ...patch }))
  const run = action => { setBusy(true); setError(''); return action().catch(e => setError(e.message)).finally(() => setBusy(false)) }

  const accept = () => run(async () => {
    if (task === 'article') {
      const keywords = form.keywords.split(',').map(k => k.trim()).filter(Boolean)
      const article = await api.assistedDrafting.acceptArticle(draft.id,
        { type: form.type, title: form.title, summary: form.summary, content: form.content, keywords })
      nav('/knowledge/' + article.id)
      return
    }
    const dto = { ...(config.keep?.(record) ?? {}), ...toPayload(config.fields, toForm(config.fields, record)), status: record.status,
      description: combine(record.description, form.text) }
    await config.api.applyProposal(record.id, draft.id, dto)
    onDone()
  })
  const reject = () => run(() => config.api.rejectProposal(record.id, draft.id).then(onDone))
  const redo = () => run(() => config.api.rejectProposal(record.id, draft.id).then(onRedo))

  const warnings = (draft.reasons ?? '').split('\n').filter(Boolean)
  const text = task === 'article' ? form.content : form.text
  return (
    <div className="draft-review">
      {draft.changed && <Notice tone="warn">The record has changed since this draft: it has not been recomputed. Redo it, or accept it as it is.</Notice>}
      {warnings.map(w => <Notice key={w} tone="warn">{w}</Notice>)}
      {error && <Notice tone="error">{error}</Notice>}
      <div className="draft-panes">
        <section className="draft-pane" aria-label="Sources">
          <h4>Sources</h4>
          {task === 'article' ? <>
            <p className="small muted">{record.reference} — {record.title}</p>
            <h5>Description</h5><Markdown source={record.description} empty={<p className="muted">—</p>} />
            <h5>Resolution{record.resolutionCode ? ` (${record.resolutionCode})` : ''}</h5>
            <Markdown source={record.resolution} empty={<p className="muted">—</p>} />
            <p className="small muted">And the latest comments of the incident.</p>
          </> : <>
            <h5>Current description of the problem</h5>
            <Markdown source={record.description} empty={<p className="muted">Empty: the review will fill it.</p>} />
            {(record.description ?? '').trim() !== '' && <p className="small muted">The review will be added below, under the heading “Major incident review”.</p>}
            <p className="small muted">Prepared from the linked major incidents you can see, their timeline and their comments.</p>
          </>}
        </section>
        <section className="draft-pane" aria-label="Draft">
          <div className="toolbar" role="group" aria-label="Draft display">
            <button type="button" className={preview ? 'btn ghost small' : 'btn small'} aria-pressed={!preview} onClick={() => setPreview(false)}>Edit</button>
            <button type="button" className={preview ? 'btn small' : 'btn ghost small'} aria-pressed={preview} onClick={() => setPreview(true)}>Preview</button>
          </div>
          {task === 'article' && !preview && <>
            <div className="field"><label htmlFor={`draft-type-${draft.id}`}>Type</label>
              <select id={`draft-type-${draft.id}`} value={form.type} onChange={e => set({ type: e.target.value })}>
                {ARTICLE_TYPES.map(t => <option key={t}>{t}</option>)}</select></div>
            <div className="field"><label htmlFor={`draft-title-${draft.id}`}>Title</label>
              <input id={`draft-title-${draft.id}`} maxLength={200} value={form.title} onChange={e => set({ title: e.target.value })} /></div>
            <div className="field"><label htmlFor={`draft-summary-${draft.id}`}>Summary</label>
              <textarea id={`draft-summary-${draft.id}`} rows={2} maxLength={500} value={form.summary} onChange={e => set({ summary: e.target.value })} /></div>
          </>}
          {preview
            ? <Markdown source={text} empty={<p className="muted">—</p>} />
            : <div className="field"><label htmlFor={`draft-text-${draft.id}`}>{task === 'article' ? 'Content' : 'Review'}</label>
              <textarea id={`draft-text-${draft.id}`} rows={14} maxLength={8000} value={text}
                onChange={e => set(task === 'article' ? { content: e.target.value } : { text: e.target.value })} /></div>}
          {task === 'article' && !preview && (
            <div className="field"><label htmlFor={`draft-keywords-${draft.id}`}>Keywords</label>
              <input id={`draft-keywords-${draft.id}`} value={form.keywords} onChange={e => set({ keywords: e.target.value })} />
              <small className="field-hint">Separated by commas, 10 at most.</small></div>)}
        </section>
      </div>
      <div className="toolbar">
        <button className="btn" disabled={busy} onClick={accept}>{task === 'article' ? 'Create the article draft' : 'Fill in the description'}</button>
        <button className="btn ghost" disabled={busy} onClick={redo}>Redo</button>
        <button className="btn ghost" disabled={busy} onClick={reject}>Discard</button>
      </div>
      {task === 'article' && <p className="small muted">The article starts in Draft status, linked to the incident; you are its author, and another manager publishes it.</p>}
    </div>
  )
}

/**
 * RED-02 to RED-04, RED-09: assisted drafting on a record. On request only: a draft is born from a click. The request
 * runs its course ("Preparing…"); the page can be left, the draft waits on the record; on failure, the reason and
 * "Retry". The ready draft opens for review. `invite`: the text of the invitation computed without a model (RED-02),
 * shown as long as there is neither a request nor a draft.
 */
export default function AssistedDraft({ task, record, config, reload, invite }) {
  const { type, field, ask } = TASKS[task]
  const [state, setState] = useState({ draft: undefined, request: null, offered: false, usual: null })
  const [error, setError] = useState('')
  const [open, setOpen] = useState(false)

  const load = useCallback(() => Promise.all([
    Promise.resolve().then(() => config.api.proposals(record.id)).catch(() => []),
    Promise.resolve().then(() => api.assistedDrafting.list(type, record.id)).catch(() => []),
    // RED-13: a task the Admin does not offer cannot be requested; a draft already there stays to be decided.
    Promise.resolve().then(() => api.assistedDrafting.settings()).catch(() => null),
  ]).then(([proposals, requests, settings]) => setState({
    draft: (proposals ?? []).find(p => p.feature === DRAFTING && p.field === field) ?? null,
    request: (requests ?? [])[0] ?? null,
    offered: (settings?.tasks ?? []).includes(task),
    // RED-11: the usual length of a request of this task, over 30 days.
    usual: settings?.usualSeconds?.[task] ?? null,
  })), [config, record.id, type, field, task])

  useEffect(() => { load() }, [load, record.updatedAt])
  // The current request is read again every 3 seconds: the draft arrives whole (RED-04).
  const waiting = ACTIVE.includes(state.request?.status) && !state.draft
  useEffect(() => {
    if (!waiting) return undefined
    const timer = setTimeout(load, 3000)
    return () => clearTimeout(timer)
  }, [waiting, state, load])

  const request = () => {
    setError('')
    return api.assistedDrafting.request(task, type, record.id)
      .then(r => setState(s => ({ ...s, request: r }))).catch(e => setError(e.message))
  }
  const done = () => { setOpen(false); reload?.(); load() }

  if (state.draft === undefined) return null
  const { draft, request: last, offered, usual } = state
  if (!draft && !offered && !ACTIVE.includes(last?.status)) return null
  return (
    <section className="card gap-above" aria-label={TASKS[task].title}>
      <h3 className="card-title tight">{task === 'article' ? 'Knowledge' : TASKS[task].title} <Assisted /></h3>
      {error && <Notice tone="error">{error}</Notice>}
      {draft
        ? (open
          ? <Review task={task} draft={draft} record={record} config={config} onDone={done} onRedo={() => { done(); request() }} />
          : <p className="small">A draft is waiting for you{draft.changed ? ' (the record has changed since)' : ''}.{' '}
            <button className="btn small" onClick={() => setOpen(true)}>Review the draft</button></p>)
        : waiting
          ? <p className="small" role="status">Being prepared…{usual ? ` Usually about ${usual < 60 ? `${usual} s` : `${Math.round(usual / 60)} min`}.` : ''}
            {' '}You can leave the page: the draft will wait for you here.</p>
          : <>
            {last?.status === 'Failed' && <Notice tone="error">The preparation failed: {last.reason}</Notice>}
            {invite && last?.status !== 'Failed' && <p className="small">{invite}</p>}
            <button className="btn ghost" onClick={request}>{last?.status === 'Failed' ? 'Try again' : ask}</button>
          </>}
    </section>
  )
}

/**
 * RED-02: the "Knowledge" box of a Resolved or Closed incident whose resolution is filled in: its linked articles, or
 * the invitation to prepare a draft — computed without a model.
 */
export function IncidentKnowledge({ incident, config, reload }) {
  const [articles, setArticles] = useState(null)
  useEffect(() => {
    Promise.resolve().then(() => api.links.list('incident', incident.id))
      .then(l => setArticles((l ?? []).filter(x => x.type === 'article'))).catch(() => setArticles([]))
  }, [incident.id, incident.updatedAt])
  if (!['Resolved', 'Closed'].includes(incident.status) || !(incident.resolution ?? '').trim() || articles === null) return null
  return <>
    {articles.length > 0 && (
      <ul className="small gap-above" aria-label="Linked articles">
        {articles.map(a => <li key={a.id}><Link to={'/knowledge/' + a.id}><b>{a.reference}</b></Link> — {a.title} ({a.status})</li>)}
      </ul>)}
    <AssistedDraft task="article" record={incident} config={config} reload={reload}
      invite={articles.length === 0 ? 'This resolved incident has no article: prepare a draft?' : null} />
  </>
}

/** RED-01, RED-03: the review of a problem linked to at least one major incident, for whoever can change it (manager). */
export function ProblemReview({ problem, config, reload }) {
  const manager = useManagerOn(problem.perimeterId)
  const [major, setMajor] = useState(false)
  useEffect(() => {
    let alive = true
    Promise.resolve().then(() => api.links.list('problem', problem.id))
      .then(l => Promise.all((l ?? []).filter(x => x.type === 'incident').slice(0, 10)
        .map(x => api.incidents.get(x.id).then(i => i.isMajor).catch(() => false))))
      .then(flags => { if (alive) setMajor(flags.some(Boolean)) }).catch(() => {})
    return () => { alive = false }
  }, [problem.id])
  if (!major || !manager) return null
  return <AssistedDraft task="review" record={problem} config={config} reload={reload} />
}
