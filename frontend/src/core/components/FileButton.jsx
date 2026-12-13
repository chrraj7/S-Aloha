import React, { useRef } from 'react'

/**
 * Choosing a file through a real button, reachable by keyboard, which opens the hidden file field (never the native
 * "Choose a file / No file chosen" field). `onFile(file)` receives the chosen file; the field is emptied at once, so
 * that the same file can be uploaded again. `inputLabel` names the hidden field; `id` links it to a `<label>`.
 */
export default function FileButton({ label, onFile, accept, disabled, busy, inputLabel, id, className = 'btn ghost' }) {
  const input = useRef(null)
  return (
    <>
      <button type="button" className={className} onClick={() => input.current?.click()} disabled={disabled || busy} aria-busy={busy || undefined}>{label}</button>
      <input ref={input} id={id} type="file" hidden tabIndex={-1} accept={accept} disabled={disabled || busy} aria-label={inputLabel ?? label}
        onChange={e => { const file = e.target.files?.[0]; e.target.value = ''; if (file) onFile(file) }} />
    </>
  )
}
