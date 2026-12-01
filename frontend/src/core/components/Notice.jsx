import React from 'react'

/**
 * Message de retour commun (constat 88 de l'audit du 2026-11-30). Une réussite en vert (`ok`),
 * un avertissement en ambre (`warn`), une information en bleu (`info`), une erreur en rouge
 * (`error`). L'erreur est annoncée tout de suite (`role="alert"`), le reste sans couper la
 * lecture (`role="status"`). Raccourci des pages : `msg` = { ok, text }. Rien n'est rendu sans
 * texte.
 */
export default function Notice({ tone = 'info', msg, children, style }) {
  let text = children
  let kind = tone
  if (msg !== undefined) {
    if (!msg) return null
    kind = msg.ok ? 'ok' : 'error'
    text = msg.text
  }
  if (text === null || text === undefined || text === false || text === '') return null
  if (kind === 'error') return <div className="error" role="alert" style={style}>{text}</div>
  return <div className={`notice ${kind}`} role="status" style={style}>{text}</div>
}
