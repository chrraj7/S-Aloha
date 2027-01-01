// Ce que la page garde d'un compte au-delà d'un composant (listes lues une fois, demandes en cours) s'inscrit ici :
// `clearSession()` (déconnexion, session expirée) l'oublie, car la connexion suivante dans le même onglet ne recharge
// pas la page. Module à part, sans dépendance : les tests qui simulent `api` n'ont pas à le connaître.
const resets = new Set()

/** Inscrit `reset`, appelé à la fin de la session ; rend de quoi le désinscrire. */
export function onSessionEnd(reset) {
  resets.add(reset)
  return () => resets.delete(reset)
}

/** Fin de session : chaque cache inscrit est oublié. */
export function endSession() { resets.forEach(reset => reset()) }
