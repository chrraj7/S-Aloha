import React, { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, getUser } from '../../../api'
import RecordDetail from '../../../core/components/RecordDetail'
import { hrefOf } from '../../../core/itemTypes'
import useManagerOn from '../../../core/useManagerOn'
import useRequestConfig from '../useRequestConfig'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import DataTable from '../../../core/components/DataTable'

/**
 * REQ-12 : une demande qui révèle un besoin non standard se requalifie en changement (ou en
 * incident) relié ; la demande est annulée avec ce motif. Demandeur ou gestionnaire, avant
 * le traitement. Gestionnaire du périmètre de la demande, comme l'API (PER-06).
 */
export function Requalify({ request }) {
  const [target, setTarget] = useState('change')
  const [reason, setReason] = useState('')
  const [error, setError] = useState('')
  const nav = useNavigate()
  const user = getUser()
  const manager = useManagerOn(request.perimeterId)
  const allowed = manager || user?.username?.toLowerCase() === request.createdBy?.toLowerCase()
  if (!allowed || !['Submitted', 'Approved'].includes(request.status)) return null
  const go = () => api.requests.requalify(request.id, { target, reason })
    .then(r => nav(hrefOf(r.target.type, r.target.id))).catch(e => setError(e.message))
  return (
    <section className="card gap-above" aria-label="Requalify the request">
      <h3 className="card-title">Non-standard need</h3>
      <p className="muted small gap-below-sm">
        The request is not covered by the catalogue: requalifying it creates a linked change (or incident), and cancels the request with this reason.
      </p>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="toolbar">
        <label className="inline-field requalify-target">Requalify as
          <select value={target} onChange={e => setTarget(e.target.value)}>
            <option value="change">As a change</option>
            <option value="incident">As an incident</option>
          </select></label>
        <label className="inline-field requalify-reason">Requalification reason
          <input value={reason} onChange={e => setReason(e.target.value)} placeholder="E.g.: infrastructure work off catalogue" /></label>
        <button className="btn ghost" onClick={go} disabled={!reason.trim()}>Requalifier</button>
      </div>
    </section>
  )
}

const TASK_STATUSES = ['To do', 'In progress', 'Done', 'Cancelled']

/** REQ-24, REQ-25 : tâches d'exécution de la demande ; elle n'est satisfaite que toutes terminées ou annulées. */
export function RequestTasks({ request, reload }) {
  const [tasks, setTasks] = useState(null)
  const [title, setTitle] = useState('')
  const [error, setError] = useState('')
  const load = () => api.requests.tasks(request.id).then(setTasks).catch(e => setError(e.message))
  useEffect(() => { load() }, [request.id, request.status])
  const editable = ['Approved', 'In progress'].includes(request.status)
  const change = (t, status) => api.requests.updateTask(request.id, t.id, { title: t.title, ownerType: t.ownerType, ownerId: t.ownerId, ownerDisplayName: t.ownerDisplayName, status })
    .then(() => { setError(''); load(); reload?.() }).catch(e => setError(e.message))
  const add = () => api.requests.addTask(request.id, { title }).then(() => { setTitle(''); setError(''); load() }).catch(e => setError(e.message))
  if (!tasks) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  const open = tasks.filter(t => !['Done', 'Cancelled'].includes(t.status)).length
  return (
    <div className="card">
      <h3 className="card-title">Fulfilment tasks</h3>
      {error && <div className="error" role="alert">{error}</div>}
      <p className="muted small gap-below-sm">
        {tasks.length === 0 ? 'No task: the template\'s tasks are created at approval.'
          : open === 0 ? 'All tasks are completed or cancelled: the request can be fulfilled.'
          : `${open} task(s) still open: the request cannot be fulfilled yet.`}
      </p>
      {tasks.length > 0 && (
        <DataTable compact rows={tasks} columns={[
          { h: 'Task', v: t => <>{t.title}{!t.fromCatalog && <span className="muted small"> (added)</span>}</> },
          { h: 'Owner', v: t => t.ownerDisplayName },
          { h: 'Status', v: t => (
            <select value={t.status} onChange={e => change(t, e.target.value)} disabled={!editable} aria-label={`Status of “${t.title}”`}>
              {TASK_STATUSES.map(s => <option key={s}>{s}</option>)}</select>) },
        ]} />)}
      {editable && <div className="toolbar tasks-add">
        <input value={title} onChange={e => setTitle(e.target.value)} placeholder="New task" aria-label="New task" className="field-grow" />
        <button className="btn ghost small" onClick={add} disabled={!title.trim()}>Add</button>
      </div>}
    </div>
  )
}

/** REQ-32 : enquête de satisfaction, facultative, une fois la demande close (demandeur, bénéficiaire). */
export function Satisfaction({ request, reload }) {
  const [score, setScore] = useState(request.satisfactionScore ?? 0)
  const [comment, setComment] = useState(request.satisfactionComment ?? '')
  const [error, setError] = useState('')
  const me = getUser()?.username?.toLowerCase()
  const mine = [request.createdBy, request.requestedFor].some(u => u?.toLowerCase() === me)
  if (request.status !== 'Closed' || !mine) return null
  const send = () => api.requests.rate(request.id, { score, comment }).then(() => { setError(''); reload?.() }).catch(e => setError(e.message))
  return (
    <section className="card gap-above" aria-label="Satisfaction">
      <h3 className="card-title">Your opinion</h3>
      {error && <div className="error" role="alert">{error}</div>}
      <p className="muted small gap-below-sm">Optional: your rating helps the team improve the service.</p>
      <div className="toolbar">
        {[1, 2, 3, 4, 5].map(n => (
          <button key={n} type="button" className={'btn small ' + (n <= score ? '' : 'ghost')} onClick={() => setScore(n)} aria-label={`Rating ${n} out of 5`}>{n}</button>))}
        <input value={comment} onChange={e => setComment(e.target.value)} placeholder="Comment (optional)" aria-label="Comment" className="satisfaction-comment" />
        <button className="btn" onClick={send} disabled={score === 0}>{request.satisfactionAt ? 'Update' : 'Send'}</button>
      </div>
    </section>
  )
}

export default function RequestDetail() {
  const config = useRequestConfig()
  return config
    ? <RecordDetail config={config} tab={{ label: 'Tasks', render: (r, reload) => <RequestTasks request={r} reload={reload} /> }}>
        {(r, reload) => <><Requalify request={r} /><Satisfaction request={r} reload={reload} /></>}
      </RecordDetail>
    : <Loading page />
}
