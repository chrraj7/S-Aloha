import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { toForm, toPayload } from './RecordForm'
import { hrefOf } from '../itemTypes'

/** Proposal field (API name) → form field: the owner is a "person" field. */
const FORM_KEY = { owner: 'ownerId' }

/** Proposals on two records (Assisted CMDB): their title, followed by the other CI. */
const PAIRS = {
  merge: () => 'Merge with',
  relation: p => `Relationship: ${p.after.split('|').slice(1).join('|')}`,
}

/** Readable value: the label of an option (catalogue service) rather than its identifier. */
const display = (field, value) => {
  const option = (field?.options ?? []).find(o => String(o?.value ?? o) === String(value))
  return option?.label ?? option ?? value
}

/**
 * OPT-15: open proposals of an optional feature on a record, one line per field, with their
 * reason and their visible sources (TRI-08). The user accepts, corrects (another value) or rejects; accepting
 * goes through the practice's update, all its rules included. An accepted owner group is an
 * escalation (INC-17), with a prefilled reason (TRI-09). An outdated proposal can no longer be accepted: it is recomputed.
 */
export default function Proposals({ config, record, reload, title = 'Suggestions', reasonPrefix = '' }) {
  const [proposals, setProposals] = useState([])
  const [editing, setEditing] = useState(null)   // { id, value, reason }
  const [error, setError] = useState('')
  // RED-09: an assisted writing draft has its own review, side by side; it is not applied from here.
  const load = () => Promise.resolve().then(() => config.api.proposals(record.id))
    .then(list => setProposals(list.filter(p => p.feature !== 'assisted-drafting'))).catch(() => setProposals([]))
  useEffect(() => { load() }, [record.id, record.updatedAt])

  const fieldOf = p => config.fields.find(f => f.key === (FORM_KEY[p.field] ?? p.field))
  const done = () => { setEditing(null); setError(''); reload(); load() }

  const apply = (p, value, reason) => {
    const form = { ...toForm(config.fields, record), status: record.status }
    if (p.field === 'owner') {
      Object.assign(form, { ownerId: value, ownerType: 'Group', ownerDisplayName: value })
      if (reason !== undefined) form.escalationReason = reason
    } else form[FORM_KEY[p.field] ?? p.field] = value
    return config.api.applyProposal(record.id, p.id, { ...(config.keep?.(record) ?? {}), ...toPayload(config.fields, form), status: record.status })
      .then(done).catch(e => setError(e.message))
  }
  const reject = p => config.api.rejectProposal(record.id, p.id).then(done).catch(e => setError(e.message))
  // TRI-09: a group is assigned through an escalation, whose reason is prefilled and can be edited.
  const start = (p, value = p.after) => setEditing({ id: p.id, value, reason: p.field === 'owner' ? `${reasonPrefix}${p.reasons}` : undefined })

  if (proposals.length === 0) return null
  return (
    <section className="card suggestions gap-above" aria-label={title}>
      <h3 className="card-title">{title}</h3>
      {error && <div className="error" role="alert">{error}</div>}
      <ul className="proposals">
        {proposals.map(p => {
          const field = fieldOf(p)
          const label = field?.label ?? p.field
          const open = editing?.id === p.id
          return (
            <li key={p.id} className="proposal-item">
              {PAIRS[p.field]
                ? <b>{PAIRS[p.field](p)} {p.cited?.[0] ? <Link to={hrefOf(p.cited[0].type, p.cited[0].id)}>{p.cited[0].reference}</Link> : 'another CI'}</b>
                : <><b>{label}: {display(field, p.after)}</b>{p.before ? <span className="small"> (currently {display(field, p.before)})</span> : null}</>}
              <div className="small">{p.reasons}{p.cited?.length > 0 && <> — {p.cited.map((c, i) => <React.Fragment key={c.type + c.id}>
                {i > 0 && ', '}<Link to={hrefOf(c.type, c.id)}>{c.reference}</Link></React.Fragment>)}</>}</div>
              {p.stale
                ? <div className="small" role="note">Outdated: the record has changed since; it is being recomputed.</div>
                : PAIRS[p.field]
                  // CMA-02, CMA-05: a merge or a relationship is decided in the Assisted CMDB queue (kept CI, type).
                  ? <div className="toolbar"><Link className="btn small" to="/configuration/assisted">Decide in the queue</Link>
                      <button className="btn ghost small" onClick={() => reject(p)}>Reject</button></div>
                  : !open && <div className="toolbar">
                    <button className="btn small" onClick={() => (p.field === 'owner' ? start(p) : apply(p, p.after))}>Apply</button>
                    <button className="btn ghost small" onClick={() => start(p, '')}>Correct</button>
                    <button className="btn ghost small" onClick={() => reject(p)}>Reject</button>
                  </div>}
              {open && (
                <div className="form-grid proposal-form">
                  <div className="field"><label htmlFor={`proposal-${p.id}`}>{label}</label>
                    {field?.options
                      ? <select id={`proposal-${p.id}`} value={editing.value} onChange={e => setEditing({ ...editing, value: e.target.value })}>
                          <option value="">—</option>
                          {field.options.map(o => <option key={String(o?.value ?? o)} value={o?.value ?? o}>{o?.label ?? o}</option>)}
                        </select>
                      : <input id={`proposal-${p.id}`} value={editing.value} onChange={e => setEditing({ ...editing, value: e.target.value })} />}
                  </div>
                  {editing.reason !== undefined && (
                    <div className="field"><label htmlFor={`proposal-reason-${p.id}`}>Escalation reason</label>
                      <textarea id={`proposal-reason-${p.id}`} rows={2} value={editing.reason} onChange={e => setEditing({ ...editing, reason: e.target.value })} /></div>)}
                  <div className="toolbar">
                    <button className="btn small" onClick={() => apply(p, editing.value, editing.reason)} disabled={!String(editing.value).trim()}>Save</button>
                    <button className="btn ghost small" onClick={() => setEditing(null)}>Cancel</button>
                  </div>
                </div>)}
            </li>)
        })}
      </ul>
    </section>
  )
}
