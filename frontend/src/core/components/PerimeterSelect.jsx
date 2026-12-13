import React, { useId } from 'react'

/**
 * Perimeter choice (PER-04 on creation, PER-07 on move). Hidden when
 * the user has only one perimeter: the API picks it automatically.
 */
export default function PerimeterSelect({ perimeters, value, onChange, disabled, required }) {
  const fid = useId() // labels tied to their fields (accessibility)
  if (perimeters.length < 2) return null
  return (
    <div className="field field-perimeter">
      <label htmlFor={fid + '-1'}>Perimeter{required && ' *'}</label>
      <select id={fid + '-1'} value={value ?? ''} onChange={e => onChange(e.target.value ? Number(e.target.value) : null)} disabled={disabled}>
        {required && <option value="">— Choose —</option>}
        {perimeters.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
      </select>
    </div>
  )
}
