import React from 'react'

/**
 * État vide commun (audit de design du 2026-12-11, A16) : un titre qui dit ce qui manque, une explication, et
 * l'action qui en fait sortir. Il remplace la liste vide, jamais en plus d'elle : quand il porte le bouton de
 * création, la page n'en montre pas un second. `plain` : sans cadre de carte, pour un état vide dans une carte
 * ou un onglet déjà encadré.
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
