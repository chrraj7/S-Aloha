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
/** RED-09 : l'intertitre sous lequel la revue s'ajoute à une description déjà remplie (même règle que l'API). */
export const REVIEW_HEADING = '## Major incident review'

/** RED-09 : la description qu'« Remplir la description » enregistre. */
export const combine = (current, review) =>
  (current ?? '').trim() === '' ? review : `${current.trimEnd()}\n\n${REVIEW_HEADING}\n\n${review}`

const TASKS = {
  article: { type: 'incident', field: 'article', ask: 'Prepare a draft', title: 'Article draft' },
  review: { type: 'problem', field: 'description', ask: 'Prepare the major incident review', title: 'Major incident review' },
}

const Assisted = () => <span className="c-pill" title="Assisted feature">Assisted</span>

/** Un brouillon d'article (valeur de la proposition, JSON) sous la forme du formulaire de relecture. */
const articleForm = after => {
  try {
    const a = JSON.parse(after)
    return { type: a.type ?? 'Solution', title: a.title ?? '', summary: a.summary ?? '', content: a.content ?? '', keywords: (a.keywords ?? []).join(', ') }
  } catch { return { type: 'Solution', title: '', summary: '', content: '', keywords: '' } }
}

/**
 * RED-09 : relecture côte à côte, dans un cadre à la hauteur de l'écran : les sources à gauche (lecture), le brouillon à
 * droite (modifiable, aperçu Markdown) ; au-dessus, les avertissements de RED-08 et « La fiche a changé depuis ce
 * brouillon ». Le brouillon se décide ici, par son seul demandeur : il est seul à le voir.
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
 * RED-02 à RED-04, RED-09 : la rédaction assistée sur une fiche. À la demande seulement : un brouillon naît d'un clic.
 * La demande suit son cours (« En préparation… ») ; on peut quitter la page, le brouillon attend sur la fiche ; en échec,
 * le motif et « Réessayer ». Le brouillon prêt s'ouvre en relecture. `invite` : le texte de l'invite calculée sans modèle
 * (RED-02), affiché tant qu'aucune demande ni aucun brouillon n'existe.
 */
export default function AssistedDraft({ task, record, config, reload, invite }) {
  const { type, field, ask } = TASKS[task]
  const [state, setState] = useState({ draft: undefined, request: null, offered: false, usual: null })
  const [error, setError] = useState('')
  const [open, setOpen] = useState(false)

  const load = useCallback(() => Promise.all([
    Promise.resolve().then(() => config.api.proposals(record.id)).catch(() => []),
    Promise.resolve().then(() => api.assistedDrafting.list(type, record.id)).catch(() => []),
    // RED-13 : une tâche que l'Admin ne propose pas ne se demande pas ; un brouillon déjà là reste à décider.
    Promise.resolve().then(() => api.assistedDrafting.settings()).catch(() => null),
  ]).then(([proposals, requests, settings]) => setState({
    draft: (proposals ?? []).find(p => p.feature === DRAFTING && p.field === field) ?? null,
    request: (requests ?? [])[0] ?? null,
    offered: (settings?.tasks ?? []).includes(task),
    // RED-11 : la durée habituelle d'une demande de cette tâche, sur 30 jours.
    usual: settings?.usualSeconds?.[task] ?? null,
  })), [config, record.id, type, field, task])

  useEffect(() => { load() }, [load, record.updatedAt])
  // La demande en cours se relit toutes les 3 secondes : le brouillon arrive entier (RED-04).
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
    <section className="card" style={{ marginTop: 16 }} aria-label={TASKS[task].title}>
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
 * RED-02 : l'encadré « Connaissance » d'un incident Résolu ou Clos dont la résolution est renseignée : ses articles reliés,
 * ou l'invite à préparer un brouillon — calculée sans modèle.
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
      <ul className="small" aria-label="Linked articles" style={{ marginTop: 16 }}>
        {articles.map(a => <li key={a.id}><Link to={'/knowledge/' + a.id}><b>{a.reference}</b></Link> — {a.title} ({a.status})</li>)}
      </ul>)}
    <AssistedDraft task="article" record={incident} config={config} reload={reload}
      invite={articles.length === 0 ? 'This resolved incident has no article: prepare a draft?' : null} />
  </>
}

/** RED-01, RED-03 : la revue d'un problème relié à au moins un incident majeur, pour qui peut le modifier (gestionnaire). */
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
