import React, { useEffect, useState } from 'react'

/**
 * Copies a text. The browser's clipboard only exists in a secure context (https, localhost): elsewhere, fallback
 * through an invisible selection. Returns true if the copy happened.
 */
export async function copyText(text) {
  try {
    if (navigator.clipboard?.writeText) { await navigator.clipboard.writeText(text); return true }
  } catch { /* fallback below */ }
  try {
    const area = document.createElement('textarea')
    area.value = text
    area.setAttribute('readonly', '')
    area.style.position = 'fixed'
    area.style.opacity = '0'
    document.body.appendChild(area)
    area.select()
    const ok = typeof document.execCommand === 'function' && document.execCommand('copy')
    area.remove()
    return !!ok
  } catch { return false }
}

/**
 * "Copy" button that confirms (finding 73 of the audit of 2026-11-30): "Copied" for two seconds, announced to screen
 * readers; if the copy fails, it says so and invites to copy by hand.
 */
export default function CopyButton({ text, label = 'Copy', className = 'btn ghost small' }) {
  const [state, setState] = useState(null)   // null | 'ok' | 'ko'
  useEffect(() => {
    if (state !== 'ok') return undefined
    const t = setTimeout(() => setState(null), 2000)
    return () => clearTimeout(t)
  }, [state])
  return (
    <>
      <button type="button" className={className} onClick={() => copyText(text).then(ok => setState(ok ? 'ok' : 'ko'))}>
        {state === 'ok' ? 'Copied ✓' : label}
      </button>
      <span className="sr-only" role="status">{state === 'ok' ? 'Copied to the clipboard.' : ''}</span>
      {state === 'ko' && <span className="copy-failed small" role="alert">Copy impossible here: select the text and copy it (Ctrl C).</span>}
    </>
  )
}
