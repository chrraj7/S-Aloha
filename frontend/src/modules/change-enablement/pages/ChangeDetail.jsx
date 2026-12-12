import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, getUser } from '../../../api'
import RecordDetail from '../../../core/components/RecordDetail'
import { dateTimeFr } from '../../../core/fields'
import usePerimeters from '../../../core/usePerimeters'
import useChangeConfig from '../useChangeConfig'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'

/** Conflits de calendrier : autres changements sur le même CI, créneaux qui se chevauchent. */
function Conflicts({ change }) {
  const [conflicts, setConflicts] = useState([])
  useEffect(() => { api.changes.conflicts(change.id).then(setConflicts).catch(() => setConflicts([])) }, [change])
  if (conflicts.length === 0)
    return <div className="card"><p className="secondary small">No schedule conflict: no other change on the same CIs during this slot.</p></div>
  return (
    <div className="notice warn" role="status">
      <b>Schedule conflict</b> — this change overlaps:
      <ul className="conflict-list">
        {conflicts.map(c => (
          <li key={c.changeId + '-' + c.ciId}>
            <Link to={'/changes/' + c.changeId}><b>{c.changeReference}</b> {c.changeTitle}</Link>
            {' '}of <Link to={'/configuration/' + c.ciId}>{c.ciReference} {c.ciTitle}</Link>
          </li>
        ))}
      </ul>
    </div>
  )
}

/** CFG-20 : ce que le changement peut toucher — ses CI, ce qui en dépend en aval, les services. */
export function ChangeImpact({ change }) {
  const [impact, setImpact] = useState(null)
  const [error, setError] = useState('')
  useEffect(() => { api.configurationItems.impactOf('change', change.id).then(setImpact).catch(e => setError(e.message)) }, [change])
  if (error) return <Notice tone="error">{error}</Notice>
  if (!impact) return <Loading />
  if (impact.cis.length === 0)
    return <div className="card"><p className="secondary small">No linked CI: link the affected CIs (Links tab) to see the impact of the change.</p></div>
  const ci = n => n.id ? <Link to={'/configuration/' + n.id}><b>{n.reference}</b> {n.title}</Link> : <span className="muted">{n.title}</span>
  return (
    <div className="card">
      <h3 className="card-title">Impact of the change</h3>
      <div className="row2">
        <div>
          <h4 className="subsection-title">Changed CIs ({impact.cis.length})</h4>
          {impact.cis.map(c => <div key={c.id} className="impact-node">{ci(c)} <span className="muted">— {c.ciType}, {c.status}</span></div>)}
        </div>
        <div>
          <h4 className="subsection-title">Affected downstream ({impact.downstream.length})</h4>
          {impact.downstream.length === 0 && <p className="muted">None.</p>}
          {impact.downstream.map((n, i) => (
            <div key={n.id || 'x' + i} className="impact-node" style={{ paddingLeft: (n.depth - 1) * 18 }}>
              {ci(n)} <span className="muted text-xs">— {n.relation.toLowerCase()} {n.via.reference}</span>
            </div>))}
        </div>
      </div>
      <h4 className="subsection-title spaced">Affected services ({impact.services.length})</h4>
      {impact.services.length === 0 && <p className="muted">No catalogue service linked to these CIs.</p>}
      {impact.services.map(s => (
        <div key={s.id} className="impact-node">
          <Link to={'/services/' + s.id}><b>{s.reference}</b> {s.title}</Link>
          <span className="muted text-xs"> — {s.status}{s.ownerDisplayName && ` · ${s.ownerDisplayName}`}</span>
        </div>))}
    </div>
  )
}

/**
 * CHG-20 : CAB d'un changement Normal à risque Élevé — décisions des gestionnaires ; deux
 * approbations distinctes l'autorisent, un rejet motivé le rejette. Le demandeur ne siège pas.
 */
export function CabCard({ change, onDecided }) {
  const [approvals, setApprovals] = useState([])
  const [comment, setComment] = useState('')
  const [error, setError] = useState('')
  const perimeters = usePerimeters()
  useEffect(() => { api.changes.approvals(change.id).then(setApprovals).catch(() => setApprovals([])) }, [change.id, change.updatedAt])
  if (!change.requiresCab && approvals.length === 0) return null
  const user = getUser()
  const here = perimeters.find(p => p.id === change.perimeterId)?.role
  const isManager = ['Admin', 'Manager'].includes(here ?? user?.role)
  const mine = approvals.some(a => a.approver?.toLowerCase() === user?.username?.toLowerCase())
  const canDecide = change.requiresCab && change.status === 'Assessed' && isManager && !mine
    && change.createdBy?.toLowerCase() !== user?.username?.toLowerCase()
  const decide = approve => api.changes.decide(change.id, { approve, comment })
    .then(() => { setComment(''); setError(''); onDecided() }).catch(e => setError(e.message))
  return (
    <div className="card gap-above">
      <h3 className="card-title tight">Change advisory board (CAB)</h3>
      <p className="secondary small gap-below-sm">
        High risk: two different managers approve; a single justified rejection is enough to reject. The requester does not sit.</p>
      {approvals.length === 0 && <p className="muted small">No decision yet.</p>}
      {approvals.map(a => (
        <p key={a.id} className="small cab-decision">
          <span className={'badge ' + (a.approved ? 't-done' : 't-bad')}>{a.approved ? 'Approved' : 'Rejected'}</span>{' '}
          <b>{a.approverDisplayName}</b> on {dateTimeFr(a.at)}{a.comment && <> — {a.comment}</>}</p>))}
      {canDecide && (
        <div className="cab-form">
          {error && <Notice tone="error">{error}</Notice>}
          <div className="field"><label htmlFor="cab-comment">Comment (required to reject)</label>
            <textarea id="cab-comment" rows={2} value={comment} onChange={e => setComment(e.target.value)} /></div>
          <button className="btn" onClick={() => decide(true)}>Approve</button>{' '}
          <button className="btn ghost" onClick={() => decide(false)} disabled={!comment.trim()}>Reject</button>
        </div>)}
    </div>
  )
}

export default function ChangeDetail() {
  const config = useChangeConfig()
  if (!config) return <Loading page />
  return <RecordDetail config={config} tab={[
    { label: 'Conflicts', render: r => <Conflicts change={r} /> },
    { label: 'Impact', render: r => <ChangeImpact change={r} /> },
  ]}>{(r, reload) => <CabCard change={r} onDecided={reload} />}</RecordDetail>
}
