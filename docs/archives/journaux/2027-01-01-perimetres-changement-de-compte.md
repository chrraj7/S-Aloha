# 2027-01-01 — Interface : périmètres et compteurs oubliés à la déconnexion

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `clearSession()` (`api.js`, déconnexion et session expirée) appelle `core/sessionEnd.js`, où s'inscrivent
  les caches que la page garde d'un compte au-delà d'un composant. `usePerimeters` y oublie sa liste et sa demande en
  cours, `useNavCounters` ses compteurs ; une réponse demandée avant la déconnexion et arrivée après n'est ni gardée ni
  affichée. La connexion suivante dans le même onglet ne recharge pas la page : sans cela, ses formulaires gardaient la
  liste lue pour le compte précédent.
- **Pourquoi** : PER-03, PER-04 (les périmètres et le rôle proposés sont ceux du compte connecté) et NAV-04. La cloche
  oubliait déjà sa lecture au démontage (#962) ; `core/features.js` garde des valeurs communes à tous les comptes et
  reste tel quel.
- **Fichiers** : `api.js`, `core/sessionEnd.js` (nouveau), `usePerimeters.js`, `useNavCounters.js`, leurs tests.
- **Documentation** : `frontend.md` § Session côté navigateur.
- **Vérifié** : `usePerimeters.session.test.jsx` (nouveau) — déconnexion puis autre compte : ses périmètres, nouvelle
  demande ; réponse du compte précédent arrivée après la déconnexion : ni affichée ni gardée.
  `useNavCounters.test.jsx` (nouveau) — déconnexion puis autre compte : ses compteurs. Rouges sur `main` f0e7f35
  (liste et compteurs du compte précédent), verts avec le changement. Suite de l'interface : 790 tests verts ;
  `vite build` sans erreur.
- **Commit** : correction des périmètres gardés d'un compte à l'autre dans le même onglet.
