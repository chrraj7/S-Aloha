// Role names on screen: those the user reads on their console. The technical value (Admin, Manager, User),
// the one of the API and of the directory groups, is never displayed alone.
export const ROLE_LABEL = { Admin: 'Administrator', Manager: 'Manager', User: 'User' }
export const roleLabel = role => ROLE_LABEL[role] ?? role ?? ''
