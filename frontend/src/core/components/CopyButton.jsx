import React, { useEffect, useState } from 'react'

/**
 * Copie un texte. Le presse-papiers du navigateur n'existe qu'en contexte sécurisé (https,
 * localhost) : ailleurs, repli par une sélection invisible. Rend vrai si la copie a eu lieu.
 */
export async function copyText(text) {
  try {
    if (navigator.clipboard?.writeText) { await navigator.clipboard.writeText(text); return true }
  } catch { /* repli ci-dessous */ }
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
 * Bouton « Copier » qui confirme (constat 73 de l'audit du 2026-11-30) : « Copié » deux
 * secondes, annoncé aux lecteurs d'écran ; si la copie échoue, il le dit et invite à copier
 * à la main.
 */
export default function CopyButton({ text, label = 'Copier', className = 'btn ghost small' }) {
  const [state, setState] = useState(null)   // null | 'ok' | 'ko'
  useEffect(() => {
    if (state !== 'ok') return undefined
    const t = setTimeout(() => setState(null), 2000)
    return () => clearTimeout(t)
  }, [state])
  return (
    <>
      <button type="button" className={className} onClick={() => copyText(text).then(ok => setState(ok ? 'ok' : 'ko'))}>
        {state === 'ok' ? 'Copié ✓' : label}
      </button>
      <span className="sr-only" role="status">{state === 'ok' ? 'Copié dans le presse-papiers.' : ''}</span>
      {state === 'ko' && <span className="copy-failed small" role="alert">Copie impossible ici : sélectionnez le texte et copiez-le (Ctrl C).</span>}
    </>
  )
}
