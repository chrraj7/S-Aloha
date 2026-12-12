import React, { useRef } from 'react'

/**
 * Choix d'un fichier par un vrai bouton, atteignable au clavier, qui ouvre le champ fichier caché (jamais le champ
 * natif « Choisir un fichier / Aucun fichier choisi »). `onFile(file)` reçoit le fichier choisi ; le champ est vidé
 * aussitôt, pour qu'on puisse redéposer le même. `inputLabel` nomme le champ caché ; `id` le relie à un `<label>`.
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
