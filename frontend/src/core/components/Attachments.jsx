import React, { useEffect, useRef, useState } from 'react'
import { api, getUser } from '../../api'
import { dateTimeFr } from '../fields'
import useManagerOn from '../useManagerOn'
import Notice from './Notice'
import Loading from './Loading'

const size = n => n < 1024 ? `${n} o` : n < 1024 * 1024 ? `${(n / 1024).toFixed(0)} Ko` : `${(n / 1024 / 1024).toFixed(1)} Mo`

/**
 * SOC-25: attachments of the record — list, download, upload (office, text and image types, size set by the Admin),
 * removal by the author or a manager of the record's perimeter (`perimeterId`, PER-06; without it, the AD role). The
 * storage is not enabled: the tab says so.
 */
export default function Attachments({ type, id, perimeterId }) {
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const input = useRef(null)
  const user = getUser()
  const isManager = useManagerOn(perimeterId)
  const load = () => api.attachments.list(type, id).then(setData).catch(e => setError(e.message))
  useEffect(() => { load() }, [type, id])
  if (!data) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  const upload = e => {
    const file = e.target.files?.[0]
    if (!file) return
    if (file.size > data.maxFileMb * 1024 * 1024) { setError(`File too large: ${data.maxFileMb} MB at most.`); e.target.value = ''; return }
    setBusy(true); setError('')
    api.attachments.upload(type, id, file).then(load).catch(err => setError(err.message))
      .finally(() => { setBusy(false); if (input.current) input.current.value = '' })
  }
  const remove = a => api.attachments.remove(a.id).then(load).catch(e => setError(e.message))
  const canRemove = a => isManager || a.createdBy.toLowerCase() === (user?.username ?? '').toLowerCase()
  return (
    <div className="card">
      {error && <div className="error" role="alert">{error}</div>}
      {!data.enabled && <div className="notice warn" role="status">Attachments are not switched on: the administrator sets up storage (Administration › Mail and storage).</div>}
      {data.items.length === 0 ? <p className="muted small">No attachment.</p> : (
        <ul className="plain-list">
          {data.items.map(a => (
            <li key={a.id} className="attachment-item">
              <a href={api.attachments.contentUrl(a.id)} download={a.fileName}><b>{a.fileName}</b></a>
              <span className="muted small">{size(a.size)} · {a.createdByDisplayName}, {dateTimeFr(a.createdAt)}</span>
              {canRemove(a) && <button className="btn ghost small" onClick={() => remove(a)} aria-label={`Remove ${a.fileName}`}>Remove</button>}
            </li>))}
        </ul>)}
      {data.enabled && <div className="gap-above-md">
        {/* Finding 44: a button, reachable by keyboard, opens the picker; the file field stays hidden. */}
        <button type="button" className="btn ghost" onClick={() => input.current?.click()} disabled={busy} aria-busy={busy || undefined}>
          {busy ? 'Sending…' : '+ Attach a file'}
        </button>
        <input ref={input} type="file" hidden tabIndex={-1} onChange={upload} disabled={busy} accept={data.extensions.join(',')} aria-label="File to attach" />
        <small className="field-hint">{data.maxFileMb} MB at most · {data.extensions.join(', ')}</small>
      </div>}
    </div>
  )
}
