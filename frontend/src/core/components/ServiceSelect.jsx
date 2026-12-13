import React from 'react'
import { serviceLabel } from '../useServices'

/**
 * SLM-10: choice of the service in the catalogue. An earlier label unknown to the catalogue
 * (`legacy`) stays displayed as long as no service is chosen.
 */
export default function ServiceSelect({ services, value, onChange, disabled, legacy, id }) {
  return (
    <select id={id} value={value ?? ''} onChange={onChange} disabled={disabled} aria-label={id ? undefined : 'Affected service'}>
      <option value="">{legacy ? `${legacy} (off catalogue)` : '—'}</option>
      {services.map(s => <option key={s.id} value={s.id}>{serviceLabel(s)}</option>)}
    </select>
  )
}
