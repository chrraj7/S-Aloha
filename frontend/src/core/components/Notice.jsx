import React from 'react'

/**
 * Shared feedback message (finding 88 of the 2026-11-30 audit). A success in green (`ok`),
 * a warning in amber (`warn`), information in blue (`info`), an error in red
 * (`error`). The error is announced at once (`role="alert"`), the rest without interrupting
 * reading (`role="status"`). Page shorthand: `msg` = { ok, text }. Nothing is rendered without
 * text. `className` is added to the message's class (margins specific to a screen, instead of an inline style).
 */
export default function Notice({ tone = 'info', msg, children, style, className }) {
  let text = children
  let kind = tone
  if (msg !== undefined) {
    if (!msg) return null
    kind = msg.ok ? 'ok' : 'error'
    text = msg.text
  }
  if (text === null || text === undefined || text === false || text === '') return null
  if (kind === 'error') return <div className={className ? `error ${className}` : 'error'} role="alert" style={style}>{text}</div>
  return <div className={`notice ${kind}${className ? ` ${className}` : ''}`} role="status" style={style}>{text}</div>
}
