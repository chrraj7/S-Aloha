// Noms des rôles à l'écran : ceux que l'utilisateur lit sur sa console. La valeur technique (Admin, Manager, User),
// celle de l'API et des groupes de l'annuaire, ne s'affiche jamais seule.
export const ROLE_LABEL = { Admin: 'Administrateur', Manager: 'Gestionnaire', User: 'Utilisateur' }
export const roleLabel = role => ROLE_LABEL[role] ?? role ?? ''
