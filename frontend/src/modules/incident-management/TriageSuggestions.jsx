import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../api'
import { useFeatures } from '../../core/features'

const LABELS = { category: 'Category', serviceId: 'Service', owner: 'Assignment group', impact: 'Impact' }

/**
 * TRI-02: assisted triage suggestions while an incident is being entered, below the similar cases: from 4 characters of
 * title, after a short typing pause (like RAG-11). One line per field, with its reason; "Apply"
 * fills in the form field (TRI-09), nothing is applied on its own. Close open incidents are shown
 * if there are any. With the container stopped or slow, the panel is not shown and entry continues (OPT-16).
 */
export default function TriageSuggestions({ form, merge, delay = 400 }) {
  const enabled = useFeatures().has('assisted-ticket-triage')
  const [answer, setAnswer] = useState({ suggestions: [], related: [] })
  const title = (form.title ?? '').trim()
  const draft = { title, description: form.description, serviceId: form.serviceId ? Number(form.serviceId) : null,
    category: form.category || null, impact: form.impact || null, ownerType: form.ownerType || null, ownerId: form.ownerId || null }
  const key = JSON.stringify(draft)
  useEffect(() => {
    if (!enabled || title.length < 4) { setAnswer({ suggestions: [], related: [] }); return }
    const timer = setTimeout(() => {
      Promise.resolve().then(() => api.triage.suggest(draft))
        .then(a => setAnswer({ suggestions: a?.suggestions ?? [], related: a?.related ?? [] }))
        .catch(() => setAnswer({ suggestions: [], related: [] }))
    }, delay)
    return () => clearTimeout(timer)
  }, [enabled, key, delay])

  // A suggestion already carried by the form is no longer offered.
  const current = s => (s.field === 'owner' ? form.ownerType === 'Group' && form.ownerId === s.value
    : String(form[s.field] ?? '') === String(s.value))
  const suggestions = answer.suggestions.filter(s => !current(s))
  // TRI-09: the applied suggestion is kept (`_triage`, outside the fields), and goes with the creation.
  const apply = s => merge({
    ...(s.field === 'owner' ? { ownerId: s.value, ownerType: 'Group', ownerDisplayName: s.label ?? s.value } : { [s.field]: s.value }),
    _triage: [...(form._triage ?? []).filter(a => a.field !== s.field), { feature: 'assisted-ticket-triage', field: s.field, value: s.value }],
  })

  if (!enabled || (suggestions.length === 0 && answer.related.length === 0)) return null
  return (
    // F15, finding 51: announced to screen readers when it arrives (aria-live).
    <div className="card suggestions triage-card" aria-label="Assisted triage suggestions" aria-live="polite">
      {suggestions.length > 0 && <>
        <p className="small triage-lead"><b>Suggestions</b> from assisted triage, to apply or not:</p>
        <ul className="small">{suggestions.map(s => (
          <li key={s.field} className="triage-item">
            <b>{LABELS[s.field] ?? s.field}: {s.label ?? s.value}</b> — {s.reasons}{' '}
            <button type="button" className="btn ghost small" onClick={() => apply(s)}>Apply</button>
          </li>))}
        </ul>
      </>}
      {answer.related.length > 0 && <>
        <p className="small triage-related"><b>Close open incidents</b>: the same outage, perhaps.</p>
        <ul className="small">{answer.related.map(r => (
          <li key={r.id} className="triage-item"><Link to={`/incidents/${r.id}`}><b>{r.reference}</b></Link> {r.title} <span className="badge">{r.status}</span>{' '}
            {/* F15, finding 51: attach rather than create one more duplicate (INC-16, at creation). */}
            <button type="button" className="btn ghost small" aria-pressed={form._parent === r.reference}
              onClick={() => merge({ _parent: form._parent === r.reference ? null : r.reference })}>
              {form._parent === r.reference ? 'Stop attaching' : `It is the same outage: attach to ${r.reference}`}</button></li>))}
        </ul>
      </>}
    </div>
  )
}
