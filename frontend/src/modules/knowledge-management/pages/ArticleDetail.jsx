import React, { useEffect, useId, useState } from 'react'
import { api, getUser } from '../../../api'
import RecordDetail from '../../../core/components/RecordDetail'
import useManagerOn from '../../../core/useManagerOn'
import Markdown from '../../../core/components/Markdown'
import { dateFr, calendarFr, todayIso } from '../../../core/fields'
import { knowledgeConfig } from '../config'
import Notice from '../../../core/components/Notice'

/** KB-13 : « utile / pas utile », un vote par lecteur, modifiable, sur la version publiée. */
export function Feedback({ article }) {
  const [vote, setVote] = useState(null)
  const [counts, setCounts] = useState({ helpful: article.helpfulCount, notHelpful: article.notHelpfulCount })
  const [error, setError] = useState('')
  useEffect(() => { if (article.status === 'Published') api.knowledge.myFeedback(article.id).then(r => setVote(r.myVote)).catch(() => {}) }, [article.id, article.version])
  if (article.status !== 'Published') return null
  const send = helpful => api.knowledge.feedback(article.id, helpful)
    .then(r => { setVote(r.myVote); setCounts({ helpful: r.view.helpfulCount, notHelpful: r.view.notHelpfulCount }); setError('') })
    .catch(e => setError(e.message))
  return (
    <div className="toolbar gap-above" aria-label="Reader feedback">
      <span className="small">Did this article help you?</span>
      <button className={'btn small' + (vote === true ? '' : ' ghost')} aria-pressed={vote === true} onClick={() => send(true)}>Useful ({counts.helpful})</button>
      <button className={'btn small' + (vote === false ? '' : ' ghost')} aria-pressed={vote === false} onClick={() => send(false)}>Not useful ({counts.notHelpful})</button>
      {error && <span className="error small" role="alert">{error}</span>}
    </div>
  )
}

/** Onglet « Reading » : l'article tel que le lecteur le voit, contenu rendu en Markdown (KB-10). */
function Reading({ article }) {
  return (
    <article className="card">
      {article.description && <p className="secondary gap-below">{article.description}</p>}
      <Markdown source={article.content}
        empty={<p className="secondary">No content written yet.</p>} />
      {article.version > 0 && <p className="muted small article-version">Version {article.version}{article.publishedAt && ` published on ${dateFr(article.publishedAt)} by ${article.publishedBy}`}.</p>}
      <Feedback article={article} />
    </article>
  )
}

/** KB-15 : versions publiées, de la plus récente à la plus ancienne ; chacune se relit. */
export function Versions({ article }) {
  const [versions, setVersions] = useState(null)
  const [open, setOpen] = useState(null)
  useEffect(() => { api.knowledge.versions(article.id).then(setVersions).catch(() => setVersions([])) }, [article.id, article.version])
  if (!versions?.length) return null
  return (
    <section className="card gap-above" aria-label="Published versions">
      <h3 className="card-title">Published versions</h3>
      <ul className="small">{versions.map(v => (
        <li key={v.version}>
          <button className="btn ghost small" onClick={() => setOpen(open === v.version ? null : v.version)} aria-expanded={open === v.version}>
            Version {v.version}</button> published on {dateFr(v.publishedAt)} by {v.publishedBy} · writing: {v.authors || '—'}
          {open === v.version && <div className="card version-preview"><b>{v.title}</b><Markdown source={v.content} /></div>}
        </li>))}</ul>
    </section>
  )
}

/**
 * Cycle de l'article : soumission à publication (KB-21), revue par le
 * responsable ou demande d'archivage (KB-17), utilisation (KB-14). L'API
 * reste juge des droits ; les boutons ne s'affichent qu'à qui peut agir.
 */
export function Lifecycle({ article, onSaved }) {
  const fid = useId() // libellés associés à leurs champs (accessibilité)
  const user = getUser()
  // PER-06 : gestionnaire du périmètre de l'article (`OwnsOrManages` de l'API).
  const isManager = useManagerOn(article.perimeterId)
  // Un groupe responsable : l'appartenance est vérifiée par l'API (SOC-10).
  const owns = isManager || article.ownerType === 'Group'
    || (article.ownerId ?? '').toLowerCase() === (user?.username ?? '').toLowerCase()
  const [usage, setUsage] = useState(null)
  const [next, setNext] = useState('')
  const [reason, setReason] = useState('')
  const [msg, setMsg] = useState(null)
  useEffect(() => { api.knowledge.usage(article.id).then(setUsage).catch(() => setUsage(null)) }, [article.id])

  const act = (call, ok) => call.then(() => { setMsg({ ok: true, text: ok }); onSaved() })
    .catch(e => setMsg({ ok: false, text: e.message }))
  const reviewDue = article.reviewDate && article.reviewDate.slice(0, 10) <= todayIso()

  return (
    <div className="card gap-above">
      <h3 className="card-title">Article lifecycle</h3>
      <Notice msg={msg} />
      {usage && <p className="card-hint">
        Utilisation: {usage.incidents} incident(s) and {usage.requests} request(s) linked to this article.</p>}

      {article.status === 'Draft' && (article.submittedAt
        ? <p className="small">Submitted for publication by {article.submittedBy} on {dateFr(article.submittedAt)}: awaiting a manager.</p>
        : !isManager && <button className="btn ghost" onClick={() => act(api.knowledge.submit(article.id),
            'Article submitted: it appears in the managers\' decisions.')}>Submit for publication</button>)}

      {article.status === 'Published' && owns && <>
        <p className="small article-review">
          Next review: {calendarFr(article.reviewDate)}{reviewDue && <b> — overdue</b>}.
          {article.archiveRequestedAt && <> Archiving requested by {article.archiveRequestedBy}: “{article.archiveRequestReason}”.</>}
        </p>
        <div className="article-actions">
          <div className="field"><label htmlFor={fid + '-1'}>Next review (default: in one year)</label>
            <input id={fid + '-1'} type="date" value={next} onChange={e => setNext(e.target.value)} /></div>
          <button className="btn ghost" onClick={() => act(api.knowledge.review(article.id, next ? new Date(next).toISOString() : null),
            'Review saved: the article stays published.')}>Confirm the article</button>
        </div>
        {!article.archiveRequestedAt && <div className="article-actions spaced">
          <div className="field field-grow"><label htmlFor={fid + '-2'}>Archiving reason</label>
            <input id={fid + '-2'} value={reason} onChange={e => setReason(e.target.value)} placeholder="E.g.: procedure replaced, tool retired" /></div>
          <button className="btn ghost" disabled={!reason.trim()} onClick={() => act(api.knowledge.requestArchive(article.id, reason),
            'Archiving requested: a manager will decide.')}>Ask for archiving</button>
        </div>}
      </>}
    </div>
  )
}

export default function ArticleDetail() {
  return (
    // F15, constat 71 : le cycle de l'article et ses versions dans la colonne de contexte de la fiche.
    <RecordDetail config={knowledgeConfig} tab={{ label: 'Reading', render: r => <Reading article={r} /> }}
      aside={(r, reload) => <><Lifecycle article={r} onSaved={reload} /><Versions article={r} /></>} />
  )
}
