import React, { useEffect, useState } from 'react'
import { api, getUser } from '../../api'
import { dateTimeFr } from '../fields'
import Notice from './Notice'
import { confirmAction } from './ConfirmDialog'
import Loading from './Loading'

/**
 * Fil de commentaires d'un enregistrement (SOC-24). Une note de travail ne se lit et ne
 * s'écrit que par ceux qui traitent l'enregistrement (l'API en décide : `canWriteNotes`) ;
 * elle est marquée et ne se montre jamais au demandeur.
 */
export default function Comments({ type, id }) {
  const [data, setData] = useState(null)
  const [body, setBody] = useState('')
  const [note, setNote] = useState(false)
  const [error, setError] = useState('')
  const me = (getUser()?.username ?? '').toLowerCase()
  const isAdmin = getUser()?.role === 'Admin'
  const load = () => api.comments.list(type, id).then(setData).catch(e => setError(e.message))
  useEffect(() => { load() }, [type, id])

  const send = () => api.comments.create({ type, id, visibility: note ? 'Note' : 'Public', body })
    .then(() => { setBody(''); setError(''); load() }).catch(e => setError(e.message))
  const remove = (c) => confirmAction({ title: 'Remove this comment?', confirmLabel: 'Remove', danger: true })
    .then(ok => ok && api.comments.remove(c.id).then(load).catch(e => setError(e.message)))

  if (!data) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  return (
    <div className="card">
      <h3 className="card-title">Comments ({data.comments.length})</h3>
      {error && <Notice tone="error">{error}</Notice>}
      {data.comments.length === 0 && <p className="muted tab-intro">No comment yet.</p>}
      <ul className="comments">
        {data.comments.map(c => (
          <li key={c.id} className={c.visibility === 'Note' ? 'is-note' : undefined}>
            <div className="comment-meta">
              <b>{c.authorDisplayName}</b> · {dateTimeFr(c.createdAt)}
              {c.visibility === 'Note' && <span className="badge t-wait">Work note</span>}
              {(isAdmin || c.author.toLowerCase() === me) &&
                <button className="btn ghost small danger push-right" onClick={() => remove(c)} title="Remove the comment" aria-label={`Remove the comment of ${c.authorDisplayName}`}>×</button>}
            </div>
            <p className="comment-body">{c.body}</p>
          </li>))}
      </ul>
      <div className="field">
        <label htmlFor={`comment-${type}-${id}`}>Add a comment</label>
        <textarea id={`comment-${type}-${id}`} rows={3} value={body} maxLength={4000} onChange={e => setBody(e.target.value)}
          placeholder={note ? 'Note for the team: hidden from the requester.' : 'Visible to anyone who sees this record, requester included.'} />
      </div>
      <div className="comment-actions">
        {data.canWriteNotes && (
          <label className="inline-check regular">
            <input type="checkbox" checked={note} onChange={e => setNote(e.target.checked)} />
            Work note (team)
          </label>)}
        <button className="btn" onClick={send} disabled={!body.trim()}>Publish</button>
      </div>
    </div>
  )
}
