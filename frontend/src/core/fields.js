// Champs communs à tous les processus (socle Record de l'API).
export const titleField = (label = 'Titre', placeholder) =>
  ({ key: 'title', label, required: true, full: true, placeholder })

export const descriptionField = (label = 'Description', placeholder, rows = 4) =>
  ({ key: 'description', label, type: 'textarea', placeholder, rows })

/** Responsable AD (assigné, propriétaire, porteur…) : utilisateur ou groupe. */
export const ownerField = (label) =>
  ({ key: 'ownerId', nameKey: 'ownerDisplayName', typeKey: 'ownerType', label, type: 'person' })

export const dateFr = d => (d ? new Date(d).toLocaleDateString('fr-FR') : '—')
export const dateTimeFr = d => (d ? new Date(d).toLocaleString('fr-FR', { dateStyle: 'short', timeStyle: 'short' }) : '—')

// Constat 93 : toute date affichée passe par l'une de ces fonctions, jamais par toLocaleDateString en ligne.
const fr = (options) => d => (d ? new Date(d).toLocaleDateString('fr-FR', options) : '—')
/** « 05/12 », pour les axes des graphiques. */
export const dayMonthFr = fr({ day: '2-digit', month: '2-digit' })
/** « 5 déc. », pour les listes courtes de la console. */
export const shortDateFr = fr({ day: 'numeric', month: 'short' })
/** « 5 décembre 2026 ». */
export const longDateFr = fr({ day: 'numeric', month: 'long', year: 'numeric' })
/** « vendredi 5 décembre ». */
export const weekdayFr = fr({ weekday: 'long', day: 'numeric', month: 'long' })
/** « décembre 2026 » d'un mois `AAAA-MM`, en UTC. */
export const monthYearFr = p => (p ? new Date(p + '-01T00:00:00Z').toLocaleDateString('fr-FR', { month: 'long', year: 'numeric', timeZone: 'UTC' }) : '—')
/** « 09:12 ». */
export const timeFr = d => (d ? new Date(d).toLocaleTimeString('fr-FR', { hour: '2-digit', minute: '2-digit' }) : '—')
