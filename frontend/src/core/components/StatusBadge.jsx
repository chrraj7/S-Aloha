import React from 'react'

/**
 * Tone of the statuses shared by several practices, when the page does not have the
 * module configuration (console, corrective actions); the module's takes precedence.
 */
const COMMON = {
  New: 'new', 'To do': 'new', 'In progress': 'progress', 'Under analysis': 'progress', 'On hold': 'wait', 'Known error': 'wait',
  Resolved: 'done', Done: 'done', Proposed: 'done', Closed: 'closed', Cancelled: 'closed', 'Switched off': 'closed',
}

/**
 * Status badge coloured according to the tone declared in the module configuration (finding 87:
 * the only display of a status, never a class derived from the label nor a bare text).
 */
export default function StatusBadge({ statuses = [], status }) {
  const tone = statuses.find(s => s.value === status)?.tone ?? COMMON[status] ?? 'closed'
  return <span className={'badge t-' + tone}>{status}</span>
}
