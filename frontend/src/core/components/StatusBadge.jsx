import React from 'react'

/**
 * Tonalité des statuts communs à plusieurs pratiques, quand la page n'a pas la configuration du
 * module (console, actions correctives) ; celle du module prime.
 */
const COMMON = {
  Nouveau: 'new', 'À faire': 'new', 'En cours': 'progress', 'En analyse': 'progress', 'En attente': 'wait', 'Erreur connue': 'wait',
  Résolu: 'done', Terminée: 'done', Proposé: 'done', Clos: 'closed', Close: 'closed', Annulée: 'closed', Désactivé: 'closed',
}

/**
 * Badge de statut coloré selon la tonalité déclarée dans la configuration du module (constat 87 :
 * le seul affichage d'un statut, jamais une classe tirée du libellé ni un texte nu).
 */
export default function StatusBadge({ statuses = [], status }) {
  const tone = statuses.find(s => s.value === status)?.tone ?? COMMON[status] ?? 'closed'
  return <span className={'badge t-' + tone}>{status}</span>
}
