import React, { useId, useState } from 'react'
import { AssigneeIcon } from './icons'
import DirectoryPicker from './DirectoryPicker'

const ROLES = [
  { code: 'R', label: 'Responsible (does the work)' },
  { code: 'A', label: 'Approver (accountable)' },
  { code: 'C', label: 'Consulted' },
  { code: 'I', label: 'Informed' }
]

/** Sélecteur d'utilisateurs / groupes AD avec rôle RACI. */
export default function RaciEditor({ value, onChange }) {
  const fid = useId() // libellés associés à leurs champs (accessibilité)
  const [role, setRole] = useState('R')

  const add = (entry) => {
    if (!value.some(r => r.role === role && r.assigneeId === entry.id))
      onChange([...value, {
        role, assigneeType: entry.type, assigneeId: entry.id, assigneeDisplayName: entry.displayName
      }])
  }

  const remove = (i) => onChange(value.filter((_, idx) => idx !== i))

  return (
    <div>
      <div className="row2" style={{ alignItems: 'end' }}>
        <div className="field">
          <label htmlFor={fid + '-1'}>RACI role</label>
          <select id={fid + '-1'} value={role} onChange={e => setRole(e.target.value)}>
            {ROLES.map(r => <option key={r.code} value={r.code}>{r.code} — {r.label}</option>)}
          </select>
        </div>
        <div className="field">
          <label htmlFor={fid + '-2'}>AD user or group</label>
          <DirectoryPicker id={fid + '-2'} onPick={add} />
        </div>
      </div>
      <div>
        {value.map((r, i) => (
          <span className="chip" key={i}>
            <span className={'badge ' + r.role}>{r.role}</span>
            <AssigneeIcon type={r.assigneeType} /> {r.assigneeDisplayName}
            <button onClick={() => remove(i)} title="Remove">×</button>
          </span>
        ))}
        {value.length === 0 && <p style={{ color: 'var(--text-secondary)', fontSize: 'var(--fs-sm)' }}>
          Add at least one Responsible (R) and exactly one Approver (A).</p>}
      </div>
    </div>
  )
}
