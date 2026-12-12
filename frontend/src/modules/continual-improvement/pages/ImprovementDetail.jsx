import React, { useState } from 'react'
import { Link } from 'react-router-dom'
import { api, getUser } from '../../../api'
import RecordDetail from '../../../core/components/RecordDetail'
import useManagerOn from '../../../core/useManagerOn'
import { dateFr, calendarFr, todayIso } from '../../../core/fields'
import { improvementConfig } from '../config'

/**
 * CSI-15 : à la date de contrôle, le porteur confirme que le résultat tient, ou décrit ce qui
 * ne tient pas : une nouvelle amélioration, reliée, reprend le sujet.
 */
export function FollowUp({ improvement, onDone }) {
  const [note, setNote] = useState('')
  const [msg, setMsg] = useState(null)
  const i = improvement
  // PER-06 : gestionnaire du périmètre de l'amélioration ; avant tout retour (règle des hooks).
  const isManager = useManagerOn(i.perimeterId)
  if (i.status !== 'Completed' || !i.followUpDate) return null
  if (i.followUpDoneAt) return (
    <div className="card gap-above">
      <h3 className="card-title">Sustainability</h3>
      <p className="small">Checked on {dateFr(i.followUpDoneAt)} by {i.followUpDoneBy}: {i.followUpHolds ? 'the outcome holds.' : `the outcome does not hold — ${i.followUpNote}`}</p>
    </div>)
  const user = getUser()
  const can = isManager || i.ownerType === 'Group' || (i.ownerId ?? '').toLowerCase() === (user?.username ?? '').toLowerCase()
  const due = !!i.followUpDate && i.followUpDate.slice(0, 10) <= todayIso()   // ORG-11 : date du calendrier
  const send = holds => api.improvements.followUp(i.id, { holds, note: note || null })
    .then(r => { setMsg({ ok: true, created: r.created }); onDone() }).catch(e => setMsg({ ok: false, text: e.message }))
  return (
    <div className="card gap-above" aria-label="Sustainability">
      <h3 className="card-title">Sustainability</h3>
      <p className="small">Check planned on {calendarFr(i.followUpDate)} : does the observed outcome hold over time?</p>
      {msg && <div className={msg.ok ? 'notice ok' : 'error'} role={msg.ok ? 'status' : 'alert'}>{msg.ok
        ? (msg.created ? <>New improvement opened: <Link to="/improvements">{msg.created}</Link>.</> : 'Check saved.') : msg.text}</div>}
      {can && due && <>
        <div className="field"><label htmlFor="csi-note">Finding</label>
          <textarea id="csi-note" rows={2} value={note} onChange={e => setNote(e.target.value)} placeholder="Required if the outcome does not hold." /></div>
        <button className="btn" onClick={() => send(true)}>The outcome holds</button>{' '}
        <button className="btn ghost" onClick={() => send(false)} disabled={!note.trim()}>Does not hold: open an improvement</button>
      </>}
    </div>
  )
}

export default function ImprovementDetail() {
  return <RecordDetail config={improvementConfig}>{(r, reload) => <FollowUp improvement={r} onDone={reload} />}</RecordDetail>
}
