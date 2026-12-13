import React from 'react'

/**
 * Common empty state (design audit of 2026-12-11, A16): a title that says what is missing, an explanation, and the
 * action that gets out of it. It replaces the empty list, never comes in addition to it: when it carries the creation
 * button, the page does not show a second one. `plain`: without a card frame, for an empty state in a card or a tab
 * already framed.
 */
export default function EmptyState({ title, children, action, plain = false }) {
  return (
    <div className={plain ? 'empty-state plain' : 'card empty-state'}>
      <h3>{title}</h3>
      {children && <p className="muted">{children}</p>}
      {action && <div className="empty-state-actions">{action}</div>}
    </div>
  )
}
